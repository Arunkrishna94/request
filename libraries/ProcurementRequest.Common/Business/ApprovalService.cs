using CommScope.AppHelper;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Asn1.X509;
using ProcurementRequest.Common.Helpers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace ProcurementRequest.Common.Business
{
    /// <summary>
    /// Service for managing approval logic for procurement requests.
    /// </summary>
    public static class ApprovalService
    {
        public static async Task ApproveRequest(int requestId, Guid approverGuid, string approverName, string comment, int currentApprovalTypeID)
        {
            int newStatus = 0;
            bool statusChanged = false;
            using (var context = new ProcurementRequestContext())
            {

                var request = await context.Requests
                .Where(r => r.ID == requestId)
                .Include(r => r.RequestItems.Where(ri => ri.IsActive == true).OrderBy(ri => ri.ID)) 
                .ThenInclude(ri => ri.ItemAccounts)
                 .ThenInclude(ia => ia.CostCenter)
                 .Include(r => r.Approvals.Where(a => a.IsSkipped != true))
                 .Include(r => r.Buyer)
                .FirstOrDefaultAsync();
             
                if (request == null) throw new RequestNotFoundException("Request not found");

                // Find current approval record for this approver and update 
                var approval = request.Approvals.FirstOrDefault(a => a.ApproverGUID == approverGuid &&  a.Action == null && a.ApproverTypeID == currentApprovalTypeID && a.IsSkipped!=true);
                if (approval == null) throw new RequestNotFoundException("No pending approval for this user");

                approval.Action = Constants.ApprovalActionApproved; // 1 = Approved
                approval.Comments = comment;
                approval.ActionDate = DateTime.Now;
              
                context.Approvals.Update(approval);

                //Skip other pending approvals for non-cost center owner
                if(currentApprovalTypeID != Constants.ApprovalTypeCostCenterOwner)
                {
                    // Instead of using a separate method that creates a new context, query within the current context
                    var pendings = request.Approvals
                        .Where(a => a.ApproverTypeID == currentApprovalTypeID && 
                               a.Action == null )
                        .ToList();
                        
                    if (pendings != null && pendings.Count > 0)
                    {
                        foreach (var pending in pendings)
                        {
                            pending.IsSkipped = true;
                           
                        }
                    }
                }
              

                // Log approval action
                context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                {
                    RequestID = requestId,
                    LogText = $"{approverName} approved on {DateTime.Now}. Comments: {comment}",
                    CreatedOn = DateTime.Now
                });

                // Move to next step depending on workflow
                newStatus = GetNextStatus(request, approverGuid,request.StatusID);
                statusChanged = (newStatus != request.StatusID);
                // Check if we need to process the next approval step
                int nextApprovalType = 0;
                List<Guid?> nextApprovers = new List<Guid?>();

               
                //Insert approvals for next step
                if (statusChanged && newStatus != Constants.StatusOfAwaitingPOcreation)
                {
                    var nextApproversBuilder = new StringBuilder();
                    nextApprovalType = GetApprovalTypeByStatusID(newStatus);

                    if (nextApprovalType == Constants.ApprovalTypeCostCenterOwner)
                    {
                        // Get all distinct cost center owner GUIDs from the request's charged cost centers
                        var costCenterOwnerGuids = request.RequestItems
                            .Where(ri => ri.IsActive == true && ri.AccountType == Constants.AccountTypeCostCenter)
                            .SelectMany(x => x.ItemAccounts)
                            .Where(ia => ia.CostCenter != null)
                            .Select(x => x.CostCenter.OwnerGUID)
                            .Where(guid => guid != null && guid != Guid.Empty)
                            .Distinct()
                            .ToList();

                        if (costCenterOwnerGuids.Any())
                        {
                            string nextApprverNames = string.Empty;
                            foreach (var owner in costCenterOwnerGuids)
                            {
                                Approval approval2 = new Approval();
                                approval2.RequestID = requestId;
                                approval2.ApproverTypeID = Constants.ApprovalTypeCostCenterOwner;
                                approval2.CreatedOn = DateTime.Now;
                                approval2.ApproverGUID = owner;

                                string ownerName = Mailer.GetEmployeeFullNamebyGUID((Guid)owner);
                              

                                if (!nextApprovers.Contains(owner))
                                {
                                    nextApprovers.Add(owner);
                                    nextApproversBuilder.Append(ownerName).Append(", ");
                                  
                                }
                                else
                                    approval2.IsSkipped = true;

                                context.Approvals.Add(approval2);
                                
                            }

                            nextApprverNames = nextApproversBuilder.ToString().TrimEnd(',', ' ');
                           
                           
                            context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                            {
                                RequestID = requestId,
                                LogText = $"[APPROVAL-Cost Center Owner] Requisition was sent to {nextApprverNames} for approval on {DateTime.Now}.",
                                CreatedOn = DateTime.Now
                            });
                        }
                        else
                            throw new RequestNotFoundException("No cost center/owners found for next step");


                    }
                    else if(nextApprovalType == Constants.ApprovalTypeBuyer)
                    {
                        if(request.Buyer == null || request.Buyer.BuyerGUID == Guid.Empty) throw new RequestNotFoundException("Buyer not found for next step");
                        else
                        {
                            Approval approval2 = new Approval();
                            approval2.RequestID = requestId;
                            approval2.ApproverTypeID = nextApprovalType;
                            approval2.ApproverGUID = request.Buyer.BuyerGUID;
                            approval2.CreatedOn = DateTime.Now;
                            context.Approvals.Add(approval2);

                            nextApprovers.Add(request.Buyer.BuyerGUID);

                            string buyername = Mailer.GetEmployeeFullNamebyGUID((Guid)request.Buyer.BuyerGUID);
                            context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                            {
                                RequestID = requestId,
                                LogText = $"[APPROVAL-Buyer] Requisition was sent to {buyername} for approval on {DateTime.Now:yyyy-MM-dd HH:mm}.",
                                CreatedOn = DateTime.Now
                            });
                        }
                       
                    }
                    else
                    {
                        nextApprovers = GetApprovers(newStatus, request);
                        if (nextApprovers != null && nextApprovers.Count > 0)
                        {
                            string nextApprverNames = string.Empty;

                            foreach (var approver in nextApprovers)
                            {
                                if(approver.HasValue)
                                {
                                    Approval approval2 = new Approval();
                                    approval2.RequestID = requestId;
                                    approval2.ApproverTypeID = nextApprovalType;
                                    approval2.ApproverGUID = approver.Value;
                                    approval2.CreatedOn = DateTime.Now;
                                    context.Approvals.Add(approval2);
                                    
                                    string name = Mailer.GetEmployeeFullNamebyGUID(approver.Value);
                                    nextApproversBuilder.Append(name).Append(", ");
                                   
                                }
                                
                            }
                            nextApprverNames = nextApproversBuilder.ToString().TrimEnd(',', ' ');

                            string approverRole = ApprovalService.GetApproverRoleByApproverType(nextApprovalType);

                            context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                            {
                                RequestID = requestId,
                                LogText = $"[APPROVAL-{approverRole}] Requisition was sent to {nextApprverNames} for approval on {DateTime.Now:yyyy-MM-dd HH:mm}.",
                                CreatedOn = DateTime.Now
                            });
                        }
                        else
                            throw new RequestNotFoundException("No approvers found for next step");
                    } 
                   
                }

                if(statusChanged && newStatus == Constants.StatusOfAwaitingPOcreation)
                {
                    context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                    {
                        RequestID = requestId,
                        LogText = $"[PO CREATION] Requisition was fully approved and sent to buyer for PO creation on {DateTime.Now}.",
                        CreatedOn = DateTime.Now
                    });
                   
                }

                if (statusChanged)
                {
                   
                    request.StatusID = newStatus;
                    context.Update(request);
                }
              
                await context.SaveChangesAsync();

                //send emails
                if(statusChanged)
                {
                    if (newStatus == Constants.StatusOfAwaitingPOcreation)
                         await Mailer.SendNotificationToBuyerForPO(request.ID);
                    else if(nextApprovers != null && nextApprovers.Any())
                        await Mailer.SendApprovalNotificationEmail(request.ID, nextApprovalType, nextApprovers);
                }
            }
        }

        public static async Task RejectRequest(int requestId, Guid approverGuid, string approverName, string comment)
        {
            using (var context = new ProcurementRequestContext())
            {
                var request = await context.Requests.Include(r => r.Approvals).FirstOrDefaultAsync(r => r.ID == requestId);
                if (request == null) throw new RequestNotFoundException("Request not found");

                var approval = request.Approvals.FirstOrDefault(a => a.ApproverGUID == approverGuid && a.Action == null && a.IsSkipped!=true);
                if (approval == null) throw new RequestNotFoundException("No pending approval for this user");

                approval.Action = Constants.ApprovalActionRejected; // 2 = Rejected
                approval.Comments = comment;
                approval.ActionDate = DateTime.Now;

                var pendings = request.Approvals
                       .Where(a =>a.Action== null &&

                              a.IsSkipped != true )
                       .ToList();

                if (pendings != null && pendings.Count > 0)
                {
                    foreach (var pending in pendings)
                    {
                        pending.IsSkipped = true;
                    }
                }

                // Log rejection action
                context.RequestLogs.Add(new ProcurementRequest.Common.RequestLog
                {
                    RequestID = requestId,
                    LogText = $"[REJECTED] {approverName}  rejected on {DateTime.Now}. Comments: {comment}",
                    CreatedOn = DateTime.Now
                });

                // Set request as rejected
                request.StatusID = Constants.StatusOfRejected;
                await context.SaveChangesAsync();

                //send emails
                await Mailer.SendNotificationToRequestor(request.ID, "reject", approverName, comment);

            }
        }

        public static List<Guid?> GetApprovers( int statusID, Request request)
        {

            ProcurementRequestContext reqCtx = new ProcurementRequestContext();

            if (statusID == Constants.StatusOfAwaitingFinanceReview)
            {
                // Lookup finance accountant by plant
                var accountant = reqCtx.PlantApprovers.AsNoTracking().Where(u => u.PlantID == request.PlantID && u.ApprovalTypeID == Constants.ApprovalTypeFinance)
                  .Select(pa => pa.ApproverGUID).ToList();
                return accountant;
            }
            if (statusID == Constants.StatusOfAwaitingBuyerReview)
            {
                var buyer = reqCtx.Buyers.AsNoTracking().FirstOrDefault(b => b.ID == request.BuyerID);
                return buyer != null && buyer.BuyerGUID.HasValue ? new List<Guid?> { buyer.BuyerGUID.Value } : new List<Guid?>();
            }
           
            if(statusID == Constants.StatusOfAwaitingFirstLevelApproval)
            {
                var approvers = reqCtx.PlantApprovers.AsNoTracking().Where(pa => pa.PlantID == request.PlantID && pa.ApprovalTypeID == Constants.ApprovalTypeFirstLevel)
                    .Select(pa => pa.ApproverGUID).ToList();
                return approvers;
            }

            if (statusID == Constants.StatusOfAwaitingHigherLevelApproval)
            {
                var approvers = reqCtx.PlantApprovers.AsNoTracking().Where(pa => pa.PlantID == request.PlantID && pa.ApprovalTypeID == Constants.ApprovalTypeHigherLevel)
                    .Select(pa => pa.ApproverGUID).ToList();

                return approvers;
            }

            if (statusID == Constants.StatusOfAwaitingTopLevelApproval)
            {
                List<Guid?> approvers;
                bool exists = reqCtx.PlantApprovers.AsNoTracking().Any(pa => pa.PlantID == request.PlantID && pa.ApprovalTypeID == Constants.ApprovalTypeTopLevel);

                if(exists)
                {
                     approvers = reqCtx.PlantApprovers.AsNoTracking().Where(pa => pa.ApprovalTypeID == Constants.ApprovalTypeTopLevel &&  pa.PlantID == request.PlantID )
                    .Select(pa => pa.ApproverGUID).ToList();
                }
                else
                {
                     approvers = reqCtx.PlantApprovers.AsNoTracking().Where(pa => pa.ApprovalTypeID == Constants.ApprovalTypeTopLevel)
                   .Select(pa => pa.ApproverGUID).ToList();
                }
               

                return approvers;
            }
           
            return new List<Guid?>();
        }

        private  static int GetNextStatus(Request request, Guid currentApprover, int currentStatusID)
        {
            int nextStatusID = 0;
          
            if (currentStatusID == Constants.StatusOfAwaitingFinanceReview)
                nextStatusID = Constants.StatusOfAwaitingBuyerReview;
            else if (currentStatusID == Constants.StatusOfAwaitingBuyerReview)
            {
                //CHECK whether there is any cost center being charged
                var costCenters = request.RequestItems.Where<RequestItem>(ri => ri.IsActive == true && ri.AccountType == Constants.AccountTypeCostCenter)
                    .SelectMany(x => x.ItemAccounts).ToList();

                if (costCenters != null && costCenters.Count > 0)
                    nextStatusID = Constants.StatusOfAwaitingCostCenterOwnerApproval;
                else
                    nextStatusID = Constants.StatusOfAwaitingFirstLevelApproval;
            }
            else if (currentStatusID == Constants.StatusOfAwaitingCostCenterOwnerApproval)
            {
                //Check whether all cost center owners have approved
                var pendingApprovals = request.Approvals
                      .Where(a => a.ApproverTypeID == Constants.ApprovalTypeCostCenterOwner &&
                             //a.RequestID == request.ID &&
                             //a.IsSkipped != true &&
                             a.Action == null &&
                             a.ApproverGUID != currentApprover)
                      .ToList();
              

                if (pendingApprovals != null && pendingApprovals.Count > 0)
                    nextStatusID = Constants.StatusOfAwaitingCostCenterOwnerApproval;
                else
                {
                        //check is there any non cost center item

                    if (request.RequestItems != null && request.RequestItems.Any<RequestItem>(ri => ri.AccountType != Constants.AccountTypeCostCenter && ri.IsActive == true))
                        nextStatusID = Constants.StatusOfAwaitingFirstLevelApproval;
                    else
                    {
                        if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("CostCenterValue")))
                            nextStatusID = Constants.StatusOfAwaitingHigherLevelApproval;
                        else
                            nextStatusID = Constants.StatusOfAwaitingPOcreation;
                    }
                } 
            }
   
            else if (currentStatusID == Constants.StatusOfAwaitingFirstLevelApproval)
            {

                if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("FirstLevelValue")))
                    nextStatusID = Constants.StatusOfAwaitingHigherLevelApproval;
                else
                    nextStatusID = Constants.StatusOfAwaitingPOcreation;
            }
               
            else if (currentStatusID == Constants.StatusOfAwaitingHigherLevelApproval)
            {

                if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("SecondLevelValue")))
                    nextStatusID = Constants.StatusOfAwaitingTopLevelApproval;
                else
                    nextStatusID = Constants.StatusOfAwaitingPOcreation;
            }
                
            else if (currentStatusID == Constants.StatusOfAwaitingTopLevelApproval)
                nextStatusID = Constants.StatusOfAwaitingPOcreation;

            return nextStatusID;
        }

        /// <summary>
        /// Gets the next status ID in the approval flow chart based on the current status and request details.
        /// This method is used for determining the next steps in the approval flow visualization.
        /// </summary>
        /// <param name="request">The request object containing all request details</param>
        /// <param name="currentStatusID">The current status ID to determine the next status from</param>
        /// <returns>The next status ID in the approval flow, or 0 if no next status</returns>
        public static int GetNextStatusForFlowChart(int requestId, int currentStatusID)
        {
            var request = new Request();
            using (var context = new ProcurementRequestContext())
            {

                 request = context.Requests.AsNoTracking()
                .Where(r => r.ID == requestId)
                .Include(r => r.RequestItems.Where(ri => ri.IsActive == true).OrderBy(ri => ri.ID))
                .ThenInclude(ri => ri.ItemAccounts)
               
                .FirstOrDefault();
            }

            // Security: Input validation to prevent null reference exceptions
            if (request == null)
            {
                return 0;
            }

            int nextStatusID = 0;

            if (currentStatusID == Constants.StatusOfAwaitingFinanceReview)
                nextStatusID = Constants.StatusOfAwaitingBuyerReview;
            else if (currentStatusID == Constants.StatusOfAwaitingBuyerReview) // Fixed to use parameter instead of request.StatusID
            {
                //CHECK whether there is any cost center being charged
                var costCenters = request.RequestItems?.Where<RequestItem>(ri => ri.IsActive == true && ri.AccountType == Constants.AccountTypeCostCenter)
                    .SelectMany(x => x.ItemAccounts)?.ToList() ?? new List<ItemAccount>();

                if (costCenters.Count > 0)
                    nextStatusID = Constants.StatusOfAwaitingCostCenterOwnerApproval;
                else
                    nextStatusID = Constants.StatusOfAwaitingFirstLevelApproval;
            }
            else if (currentStatusID == Constants.StatusOfAwaitingCostCenterOwnerApproval) // Fixed to use parameter instead of request.StatusID
            {
                //check is there any non cost center item
                if (request.RequestItems != null && request.RequestItems.Any<RequestItem>(ri => ri.AccountType != Constants.AccountTypeCostCenter && ri.IsActive == true))
                    nextStatusID = Constants.StatusOfAwaitingFirstLevelApproval;
                else
                {
                    try
                    {
                        if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("CostCenterValue")))
                            nextStatusID = Constants.StatusOfAwaitingHigherLevelApproval;
                        else
                            nextStatusID = Constants.StatusOfAwaitingPOcreation;
                    }
                    catch (Exception)
                    {
                        // Secure error handling - don't expose exception details
                        nextStatusID = Constants.StatusOfAwaitingPOcreation; // Default to PO creation if there's an error
                    }
                }
            }
            else if (currentStatusID == Constants.StatusOfAwaitingFirstLevelApproval) // Fixed to use parameter instead of request.StatusID
            {
                try
                {
                    if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("FirstLevelValue")))
                        nextStatusID = Constants.StatusOfAwaitingHigherLevelApproval;
                    else
                        nextStatusID = Constants.StatusOfAwaitingPOcreation;
                }
                catch (Exception)
                {
                    // Secure error handling - don't expose exception details
                    nextStatusID = Constants.StatusOfAwaitingPOcreation; // Default to PO creation if there's an error
                }
            }
            else if (currentStatusID == Constants.StatusOfAwaitingHigherLevelApproval) // Fixed to use parameter instead of request.StatusID
            {
                try
                {
                    if (request.TotalValue >= Convert.ToInt32(GlobalConfiguration.GetAppSetting("SecondLevelValue")))
                        nextStatusID = Constants.StatusOfAwaitingTopLevelApproval;
                    else
                        nextStatusID = Constants.StatusOfAwaitingPOcreation;
                }
                catch (Exception)
                {
                    // Secure error handling - don't expose exception details
                    nextStatusID = Constants.StatusOfAwaitingPOcreation; // Default to PO creation if there's an error
                }
            }
            else if (currentStatusID == Constants.StatusOfAwaitingTopLevelApproval) // Fixed to use parameter instead of request.StatusID
                nextStatusID = Constants.StatusOfAwaitingPOcreation;

            return nextStatusID;
        }

        public static int GetApprovalTypeByStatusID(int statusID)
        {
            int approvalTypeId = 0;
            // Implement your workflow status progression logic here

            if (statusID == Constants.StatusOfAwaitingFinanceReview)
                approvalTypeId = Constants.ApprovalTypeFinance;
            else if (statusID == Constants.StatusOfAwaitingBuyerReview)
                approvalTypeId = Constants.ApprovalTypeBuyer;

            else if (statusID == Constants.StatusOfAwaitingCostCenterOwnerApproval)
            {
                approvalTypeId = Constants.ApprovalTypeCostCenterOwner;
            }
            else if (statusID == Constants.StatusOfAwaitingFirstLevelApproval)
            {
                approvalTypeId = Constants.ApprovalTypeFirstLevel;
            }

            else if (statusID == Constants.StatusOfAwaitingHigherLevelApproval)
            {

                approvalTypeId = Constants.ApprovalTypeHigherLevel;
            }

            else if (statusID == Constants.StatusOfAwaitingTopLevelApproval)
            {

                approvalTypeId = Constants.ApprovalTypeTopLevel;
            }


            return approvalTypeId;
        }

        public static string GetApproverRoleByApproverType(int typeId)
        {
            //get approver role from ApprovalType table

            string roleName = "Approver";
            //get status name from Status table
            using (var context = new ProcurementRequestContext())
            {
                var role = context.ApprovalTypes.AsNoTracking().FirstOrDefault(c => c.ID == typeId);
                if (role != null)
                    roleName = role.TypeName;
            }

            return roleName;
        }

        public static async Task<bool> SubmitRequest(List<Guid?> approverguids, int requestId, int approvalTypeID, int nextStatusID,string appuserName)
        {
            bool result = false;
            bool resubmit = false;
            string approverName= string.Empty;
            string approverRole = ApprovalService.GetApproverRoleByApproverType(approvalTypeID);
            using (var context = new ProcurementRequestContext())
            {
                Request objRequest = await context.Requests.Where(r => r.ID == requestId).FirstOrDefaultAsync();
                var approverNameBuilder = new StringBuilder();
                //for resubmission
                if (objRequest != null && objRequest.StatusID == Constants.StatusOfAwaitingForResubmission)
                {
                    resubmit = true;
                    var oldpprovals = await context.Approvals.Where(a => a.RequestID == requestId).ToListAsync();
                    if(oldpprovals != null && oldpprovals.Count > 0)
                    {
                        foreach (var approval in oldpprovals)
                        {
                            approval.IsSkipped = true;
                            context.Approvals.Update(approval);
                        }
                    }
                }

                if (approverguids != null && approverguids.Count > 0)
                    foreach (Guid? approverguid in approverguids)
                    {
                        Approval approval = new Approval();
                        approval.RequestID = requestId;
                        approval.ApproverTypeID = approvalTypeID;
                        approval.CreatedOn = DateTime.Now;
                        approval.ApproverGUID = approverguid;
                        context.Approvals.Add(approval);

                        string name = Mailer.GetEmployeeFullNamebyGUID(approverguid.Value);
                        approverNameBuilder.Append(name).Append(", ");
                    }

                approverName = approverNameBuilder.ToString().TrimEnd(',', ' ');

                objRequest.StatusID = nextStatusID;
                objRequest.LastUpdatedOn = DateTime.Now;
                
                objRequest.SubmittedOn = DateTime.Now;
                context.Update(objRequest);

                RequestLog log = new RequestLog();
                log.RequestID = requestId;
                log.CreatedOn= DateTime.Now;
                log.LogText = $"[SUBMITTED] Requisition was submitted by {appuserName} on {DateTime.Now}";

                if (resubmit)
                    log.LogText = $"[RESUBMITTED] Requisition was submitted by {appuserName} on {DateTime.Now}";

                context.RequestLogs.Add(log);

                RequestLog log2 = new RequestLog();
                log2.RequestID = requestId;
                log2.CreatedOn = DateTime.Now;
             
                log2.LogText = $"[APPROVAL-{approverRole}] Requisition was sent to {approverName} for approval on {DateTime.Now}";
                context.RequestLogs.Add(log2);

                await context.SaveChangesAsync();

                result = true;

            }

            return result;

        }
        /// <summary>
        /// Get status name by status ID
        /// </summary>
        /// <param name="statusID">Status ID</param>
        /// <returns>Status name</returns>
        public static string GetStatusName(int statusID)
        {
            string statusName = string.Empty;
            //get status name from Status table
            using (var context = new ProcurementRequestContext())
            {
                var status = context.Statuses.AsNoTracking().FirstOrDefault(c => c.ID == statusID);
                if (status != null)
                    statusName = status.StatusName;
            }

            return statusName;
        }

        /// <summary>
        /// Get all current pending approver GUIDs for a specific request
        /// </summary>
        /// <param name="requestID">The request ID</param>
        /// <returns>List of approver GUIDs that have not yet taken action</returns>
        public static List<Guid> GetApproverGuidsByRequestID(int requestID)
        {
            List<Guid> approverGuids = new List<Guid>();
            
            using (var context = new ProcurementRequestContext())
            {
                // Get all approvers where Action is null (not yet approved/rejected) and IsSkipped is not true
                approverGuids = context.Approvals.AsNoTracking()
                    .Where(a => a.RequestID == requestID && a.Action == null && a.IsSkipped != true && a.ApproverGUID.HasValue)
                    .Select(a => a.ApproverGUID.Value)
                    .ToList();
            }

            return approverGuids;
        }
    }
}

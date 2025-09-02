using Azure.Storage.Blobs;
using CommScope.AppHelper;
using ProcurementRequest.Common.Business;
using ProcurementRequest.Common.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Common
{
    public class Mailer
    {


        /// <summary>
        /// Gets EmailSettings from GlobalConfiguration with fallback to legacy method
        /// Security Note: Uses secure configuration access to prevent CWE-522
        /// </summary>
        private static EmailSettings GetEmailSettings()
        {
            // Try to get from GlobalConfiguration first
            var emailSettings = GlobalConfiguration.GetEmailSettings();
          
            return emailSettings;
          
         
        }

        private static string GetAppSettingValues(string valueName)
        {
            return GlobalConfiguration.GetAppSetting(valueName) ?? string.Empty;
        }

        public static string GetMailBody(TemplatedMailInfo templateInfo)
        {
            BlobServiceClient blobServiceClient = new BlobServiceClient(GlobalConfiguration.GetAppSetting("BlobStorageUrl"));
            BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(GlobalConfiguration.GetAppSetting("BlobContainerNotifications"));
            BlobClient blobClient = containerClient.GetBlobClient(templateInfo.FilePath);

            if (blobClient.Exists())
            {
                var response = blobClient.Download();
                var streamReader = new StreamReader(response.Value.Content);
                var htmlfile = streamReader.ReadToEnd();

                for (int i = 0; i < templateInfo.PlaceHolderValues.Count; i++)
                {
                    htmlfile= htmlfile.Replace(templateInfo.PlaceHolderValues[i].Name,
                                        templateInfo.PlaceHolderValues[i].Value);
                }
                streamReader.Close();
                return htmlfile;
            }
            return "";
        }


        public static void SendErrorLog(Exception _ex, AppUser appUser)
        {
            List<string> recipients = new List<string>();

            string username = string.Empty;
            if (appUser != null)
                username = appUser.UserName;

            try
            {
                foreach (string address in GetAppSettingValues("ErrorRecipients").Split(";".ToCharArray()))
                {
                    recipients.Add(address);
                }

                string errorMessage =
                "<div>" + _ex.GetType().ToString() + "</div>" +
                "<div>MESSAGE: " + _ex.Message + "<div>" +
                "<div>Inner Message: " + _ex.InnerException + "<div>" +
                "<div>Login UserID:" + username + "<div>" +
                "<div>STACKTRACE: " + _ex.StackTrace + "<div>";

                string emailBody = errorMessage;
                string subject = "Error occurred ANDREW Requisition System";



                if (recipients.Count > 0)
                    EmailHelper.Send(subject, emailBody, recipients, string.Empty, true, GetEmailSettings());

            }
            catch (Exception ex)
            {
                //
            }
        }

    


        /// <summary>
        /// Sends approval notification email to the next approver in the workflow
        /// </summary>
        /// <param name="request">The procurement request</param>
        /// <param name="user">The user to send the notification to</param>
        /// <param name="approverRole">The role of the approver in the workflow (e.g., "Cost Center Owner", "Finance Reviewer")</param>
        public static async Task SendApprovalNotificationEmail(int requestID, int approverTypeId, List<Guid?> approverguids)
        {
            string emailBody = string.Empty;
            string subject = string.Empty;
            string actionLink = string.Empty;
            string businessUnit = string.Empty;
            List<string> recipients = new List<string>();

            Request request = await RequestService.GetRequestByIDReadOnlyAsync(requestID);
            if (request ==null)
                return;

            try
            {
                // Read the email template file
                string templatePath = "ApprovalRequired.html";
                string appUrl = GetAppSettingValues("AppUrl");
                actionLink = appUrl + "/request?id=" + request.ID + "&type=approval" ;
                string approverRole = ApprovalService.GetApproverRoleByApproverType(approverTypeId);
                decimal totalAmount = 0;

                if(request.RequestItems != null && request.RequestItems.Count > 0)
                    totalAmount =(decimal)request.RequestItems.Sum(x => x.TotalValue);

                // Get the Business Unit names from the database based on SelectedBUIds

                using (var context = new ProcurementRequestContext())
                    {
                        // Create a list to store the business unit names
                        List<string> buNames = new List<string>();


                        if(request.SelectedBUIds != null && request.SelectedBUIds.Length > 0)
                        {
                            // Look up each business unit ID and get its name
                            foreach (string buId in request.SelectedBUIds)
                            {
                                if (!string.IsNullOrEmpty(buId) && int.TryParse(buId, out int id))
                                {
                                  
                                    var bu = context.BusinessUnits.FirstOrDefault(b => b.ID == id);
                                    if (bu != null && !string.IsNullOrEmpty(bu.Name))
                                        buNames.Add(bu.Name);
                                   
                                }
                            }
                        }

                        // Join the business unit names with commas
                        if (buNames.Count > 0)
                            businessUnit = string.Join(", ", buNames);
                    }
              

                if (approverguids != null && approverguids.Count > 0)
                {
                    foreach (Guid? approverguid in approverguids)   
                    {
                        if (approverguid.HasValue)
                        {
                            string email = string.Empty;
                            Employee employee = EmployeeHelper.GetForEmployeeGuid((Guid)approverguid, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                            email = employee.EmailAddress;

                            if (!string.IsNullOrEmpty(email))
                                recipients.Add(email);
                        }
                    }
                }

                if(recipients.Count > 0)
                {
                    TemplatedMailInfo templateInfo = FillTemplatePlaceHolders(request, templatePath, approverRole);

                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequestLink}", actionLink));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{LocalAmount}", totalAmount.ToString("N2")));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{BusinessUnitDisplay}", businessUnit ?? "N/A"));

                    emailBody = GetMailBody(templateInfo);

                    // Create subject with Business Unit included in square brackets
                    subject = !string.IsNullOrEmpty(businessUnit)
                        ? $"Approval Required: [{businessUnit}] - {request.RequisitionNumber}"
                        : $"Approval Required: {request.RequisitionNumber}";

                    EmailHelper.Send(subject, emailBody, recipients, string.Empty, true, GetEmailSettings());

                }
                else
                {
                   
                    throw new RequestNotFoundException("No recipients found for approval notification email.");

                }

              
            }
            catch (Exception ex)
            {
               // SendErrorLog(ex,user);
            }
          
        }

        /// <summary>
        /// Sends notification email to the buyer when a procurement request is fully approved and ready for PO creation
        /// </summary>

     
        public static string GetEmployeeFullNamebyGUID(Guid guid)
        {
            string name = string.Empty;
            try
            {
                Employee employee = EmployeeHelper.GetForEmployeeGuid(guid, GlobalConfiguration.GetCorporateDirectoryConnectionString());


                name = EmployeeHelper.GetFriendlyFullName(employee.FirstName, employee.LastName, employee.NickName);
            }
            catch (Exception ex)
            {
                name = string.Empty;
            }
            return name;
        }

        public static async Task SendNotificationToBuyerForPO(int requestID)
        {
            string emailBody = string.Empty;
            string subject = string.Empty;
            string actionLink = string.Empty;

            Request request = await RequestService.GetRequestByIDReadOnlyAsync(requestID);
            List<string> recipients = new List<string>();
            List<string> ccRecipients = new List<string>();
            string templatePath = string.Empty;

            if (request == null)
                return;

          

            try
            {
                // Read the email template file
               
                templatePath = "POCreationRequired.html";
                string appUrl = GetAppSettingValues("AppUrl");
                actionLink = appUrl + "/request?id=" + request.ID;

                decimal totalAmount = 0;

                if (request.RequestItems != null && request.RequestItems.Count > 0)
                    totalAmount = (decimal)request.RequestItems.Sum(x => x.TotalValue);


                if (request.RequestorGUID != null && request.RequestorGUID.HasValue)
                {
                    string email = string.Empty;
                    Employee employee = EmployeeHelper.GetForEmployeeGuid((Guid)request.RequestorGUID, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                    email = employee.EmailAddress;

                    if (!string.IsNullOrEmpty(email))
                        ccRecipients.Add(email);
                }

                if (request.RequisitionerGUID != null && request.RequisitionerGUID.HasValue)
                {
                    string email1 = string.Empty;
                    Employee employee1 = EmployeeHelper.GetForEmployeeGuid((Guid)request.RequisitionerGUID, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                    email1 = employee1.EmailAddress;

                    if (!string.IsNullOrEmpty(email1))
                        ccRecipients.Add(email1);
                }

                if (request.Buyer != null && request.Buyer.BuyerGUID.HasValue)
                {
                    string email2 = string.Empty;
                    Employee employee2 = EmployeeHelper.GetForEmployeeGuid((Guid)request.Buyer.BuyerGUID, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                    email2 = employee2.EmailAddress;

                    if (!string.IsNullOrEmpty(email2))
                        recipients.Add(email2);
                }


                if (recipients.Count > 0)
                {
                    TemplatedMailInfo templateInfo = FillTemplatePlaceHolders(request, templatePath, string.Empty);

                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequestLink}", actionLink));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{LocalAmount}", totalAmount.ToString("N2")));

                    emailBody = GetMailBody(templateInfo);

                    subject = $"PO Creation Required: {request.RequisitionNumber} is approved";

                              
                    EmailHelper.Send(subject, emailBody, recipients, ccRecipients, null,null,string.Empty,true,GetEmailSettings());
                   
                }
                else
                {
                    throw new RequestNotFoundException("No recipients found for approval notification email.");

                }


            }
            catch (Exception ex)
            {
                // Log the error but don't throw it to prevent disrupting the workflow
                // SendErrorLog(ex,user);
            }

        }
        public static async Task SendNotificationToRequestor(int requestID, string action, string approverName,string comments)
        {
            string emailBody = string.Empty;
            string subject = string.Empty;
            string actionLink = string.Empty;
        
            Request request = await RequestService.GetRequestByIDReadOnlyAsync(requestID);
            List<string> recipients = new List<string>();
            List<string> ccRecipients = new List<string>();
            string templatePath = string.Empty;
            if (request == null)
                return;

       
            try
            {
                decimal totalAmount = 0;

                if (request.RequestItems != null && request.RequestItems.Count > 0)
                    totalAmount = (decimal)request.RequestItems.Sum(x => x.TotalValue);


                // Read the email template file
                if (action == "reject")
                    templatePath = "RequestRejected.html";
                else if (action == "complete")
                    templatePath = "RequestCompleted.html";
             
                string appUrl = GetAppSettingValues("AppUrl");
                actionLink = appUrl + "/request?id=" + request.ID;

                if (request.RequestorGUID != null && request.RequestorGUID.HasValue)
                {
                    string email = string.Empty;
                    Employee employee = EmployeeHelper.GetForEmployeeGuid((Guid)request.RequestorGUID, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                    email = employee.EmailAddress;

                    if (!string.IsNullOrEmpty(email))
                        recipients.Add(email);
                }

                if(request.RequisitionerGUID != null && request.RequisitionerGUID.HasValue)
                {
                    string email = string.Empty;
                    Employee employee1 = EmployeeHelper.GetForEmployeeGuid((Guid)request.RequisitionerGUID, GlobalConfiguration.GetCorporateDirectoryConnectionString());
                    email = employee1.EmailAddress;

                    if (!string.IsNullOrEmpty(email))
                        recipients.Add(email);
                }
                
                //cc buyer?

                if (recipients.Count > 0)
                {
                    TemplatedMailInfo templateInfo = FillTemplatePlaceHolders(request, templatePath, string.Empty);

                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequestLink}", actionLink));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{ApproverName}", approverName));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{CompletedOn}", DateTime.Now.ToString()));
                    templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{Comments}", comments));
                      templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{LocalAmount}", totalAmount.ToString("N2")));

                    emailBody = GetMailBody(templateInfo);

                   if(action == "reject")
                    subject = $"Rejected: Requisition {request.RequisitionNumber}";
                   else if (action == "complete")
                    subject = $"Completed: Requisition {request.RequisitionNumber}";

                   

                    EmailHelper.Send(subject, emailBody, recipients, string.Empty, true, GetEmailSettings());
                   
                }
                else
                {
                    throw new RequestNotFoundException("No recipients found for approval notification email.");

                }


            }
            catch (Exception ex)
            {
                // Log the error but don't throw it to prevent disrupting the workflow
                //Console.WriteLine($"Error sending approval notification email: {ex.Message}");
                // SendErrorLog(ex,user);
            }

        }
        private static TemplatedMailInfo FillTemplatePlaceHolders(Request request, string templatePath, string approverRole)
        {
           
            TemplatedMailInfo templateInfo = new TemplatedMailInfo();
            templateInfo.FilePath = templatePath;
            templateInfo.PlaceHolderValues = new List<TemplatePlaceHolder>();

            if(request != null)
            {
                // Add basic request properties with null checks
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequestNumber}", request.RequisitionNumber ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{ApproverRole}", approverRole ?? "Approver"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequestorName}", request.RequestorName ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequisitionerName}", request.RequisitionerName ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequisitionerContact}", request.RequisitionerContact ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{RequisitionerEmail}", request.RequisitionerEmail ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{PONumber}", request.PONumber ?? "N/A"));
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{ActionDate}", DateTime.Now.ToString()));
                
                // Handle nullable DateTime
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{SubmittedOn}", 
                    request.SubmittedOn.HasValue ? request.SubmittedOn.Value.ToString() : "N/A"));
                
                // Handle potentially null navigation properties
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{PlantDisplay}", 
                    request.Plant != null ? request.Plant.Display ?? "N/A" : "N/A"));
                    
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{VendorDisplay}", 
                    request.Vendor != null ? request.Vendor.Display ?? "N/A" : "N/A"));
                    
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{CurrencyCode}", 
                    request.Currency != null ? request.Currency.SAPCode ?? "N/A" : "N/A"));


                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{TotalAmount}", 
                    request.TotalValue.HasValue ? request.TotalValue.Value.ToString("N") : "0.00"));
                    
                templateInfo.PlaceHolderValues.Add(new TemplatePlaceHolder("{BuyerName}", 
                    request.Buyer != null ? request.Buyer.Display ?? "N/A" : "N/A"));
            }

            return templateInfo;
        }
    }
}

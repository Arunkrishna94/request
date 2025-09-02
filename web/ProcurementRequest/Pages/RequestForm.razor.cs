using CommScope.AppHelper;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ProcurementRequest.Common;
using ProcurementRequest.Common.Business;
using ProcurementRequest.Helpers;
using Syncfusion.Blazor.Buttons;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Inputs;
using Syncfusion.Blazor.Navigations;
using Syncfusion.Blazor.RichTextEditor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ProcurementRequest.Pages
{
    public partial class RequestForm
    {
        // Approval workflow UI state
        protected bool ShowApprovalActions => CanCurrentUserApprove();
        protected string ApprovalComment { get; set; } = string.Empty;

        protected bool IsProcessing { get; set; } = false;
        protected string ProcessingMessage { get; set; } = "Processing...";

        [CascadingParameter]
        private AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; } = default!;

        [Inject]
        private ILogger<RequestForm> Logger { get; set; }
        private bool isSuccess = false;
        private bool isFailed = false;
        private bool isLoaded = false;

        private bool isFileSuccess = false;
        private bool isFileFailed = false;
        private string successFileMessage = string.Empty;
        private string failedFileMessage = string.Empty;

        private bool isItemSuccess = false;
        private bool isItemFailed = false;
        private string successItemMessage = string.Empty;
        private string failedItemMessage = string.Empty;
        private bool showCancelConfirmDialog = false;
        private string dialogTitle = "";
        private string dialogContent = "";
        private string dialogConfirmAction = "";

        private bool isWaiting = false;
        private bool isWaiting2 = false;
        private string linkName = "Request";

        private string failedMessage = string.Empty;
        private string saveMessage = string.Empty;
        private string infoMessage = string.Empty;
        private string approvalMessage = string.Empty;
        private string type = string.Empty;

        public int SelectedPage { get; set; } = 0;

        protected RequestAttachment toRemoveAttachment;
        protected RequestItem itemToDeleteFromGrid;
        protected int toRemoveItemID = -1;
        private List<Plant> plantList = new List<Plant>();
        private List<Currency> currencyList = new List<Currency>();
        private List<Vendor> vendorList = new List<Vendor>();
        private List<Country> countryList = new List<Country>();
        private List<Buyer> buyerList = new List<Buyer>();
        private List<BusinessUnit> buList = new List<BusinessUnit>();
        private EditForm theForm;

        protected Request Request = new Request();

        private bool checkedstatus { get; set; } = true;
        private string shipToCountry = string.Empty;

        private string billToCountry = string.Empty;
        private string newFileName;

        private string currencyCode = string.Empty;


        private SfGrid<RequestItem> theGridItem;
        private SfGrid<RequestAttachment> theGridAttachment;
        protected SfTab theTab; 

        private bool isEditMode
        {
            get
            {
                bool isEdit = false;

                if (Request.ID == 0)
                    isEdit = true;
                else if (Request.ID > 0 && Request.RequestorGUID == AppUser.EmployeeGuid)
                {
                    if (Request.StatusID == Constants.StatusOfDraft || Request.StatusID == Constants.StatusOfAwaitingForResubmission)
                        isEdit = true;
                    else
                        isEdit = false;

                }
                return isEdit;
            }
        }

        private bool enablePlant
        {
            get
            {
                bool isEnablePlant = true;
                if (Request.ID > 0 && (Request.RequestItems != null && Request.RequestItems.Any(r => r.IsActive == true && r.ID > 0)))
                    isEnablePlant = false;

                return isEnablePlant;
            }
        }

        private decimal? totalAmount
        {
            get
            {
                decimal? total = 0;
                if (Request != null && Request.RequestItems != null)
                {
                    total = Request.RequestItems.Where(r => r.IsActive == true).Sum(x => x.TotalValue);
                }
                else
                {
                    total = 0;
                }

                return total;
            }
        }
      

        [Inject]
        private NavigationManager navigationManager { get; set; }


        /// <summary>
        /// Checks if the current user has permission to access the specified request
        /// </summary>
        /// <param name="request">The request object to check access for</param>
        /// <returns>True if the user has access, false otherwise</returns>
        private async Task<bool> HasAccessToRequest(Request request)
        {
            // Security: Validate input to prevent null reference exceptions
            if (request == null)
                return false;
            

            // Security: Validate user identity before performing access check
            if (AppUser == null || AppUser.EmployeeGuid == Guid.Empty)
            {
                // Security: Log access attempt with invalid user context
                Logger.LogWarning("Security: Access attempt with invalid user context. User: {UserIdentifier}", 
                    AppUser?.EmployeeGuid.ToString() ?? "null");
                return false;
            }

            // Case 1: User is the requestor or requisitioner
            // Security: Direct ownership check - fundamental access control principle
            if (request.RequestorGUID == AppUser.EmployeeGuid || request.RequisitionerGUID == AppUser.EmployeeGuid)
                return true;

            // Case 2: User is an Admin or Super User
            // Security: Role-based access control (RBAC) implementation
            if (AppUser.IsAdminUser || AppUser.IsSuperUser)
                return true;

            // Case 3: User is a recipient of any request item
            // Security: Relationship-based access control
            if (request.RequestItems != null && 
                request.RequestItems.Any(item => item.IsActive == true && 
                                               item.RecipientGUID == AppUser.EmployeeGuid))
                return true;

            // For remaining checks, use a database context with proper parameter binding
            // to prevent SQL injection (EF Core handles this automatically with parameterized queries)
            using (var context = new ProcurementRequestContext())
            {
                try
                {
                    // Case 4: User is a buyer for this plant
                    // Security: Role-based access control (RBAC) with plant-specific scope
                    var isBuyerForPlant = await context.Buyers
                        .AsNoTracking() 
                        .AnyAsync(b => b.BuyerGUID == AppUser.EmployeeGuid && 
                                      b.PlantID == request.PlantID && 
                                      b.Active == true);

                    if (isBuyerForPlant)
                        return true;

                    // Case 5: User is a plant approver for this plant
                    // Security: Role-based access control (RBAC) with plant-specific scope

                    var isGlobalApprover = await context.PlantApprovers
                     .AsNoTracking()
                     .AnyAsync(pa => pa.ApproverGUID == AppUser.EmployeeGuid && (pa.PlantID == null || pa.PlantID==0));

                    if (isGlobalApprover)
                        return true;

                    var isPlantApprover = await context.PlantApprovers
                        .AsNoTracking() 
                        .AnyAsync(pa => pa.ApproverGUID == AppUser.EmployeeGuid && 
                                       pa.PlantID == request.PlantID);

                    if (isPlantApprover)
                        return true;

                    // Case 6: User is in the approval workflow (appears in the approvals table)
                    // Security: Workflow-based access control
                    var isInApprovalWorkflow = await context.Approvals
                        .AsNoTracking() 
                        .AnyAsync(a => a.RequestID == request.ID &&
                                      a.ApproverGUID == AppUser.EmployeeGuid);

                    if (isInApprovalWorkflow)
                        return true;
                }
                catch (Exception ex)
                {
                    // Security: Catch and handle exceptions to prevent information disclosure
                    // Log the exception but don't expose details to the user
                    Logger.LogError(ex, "Security: Exception during access control check for request {RequestId}", request.ID);

                    // Return false on exception rather than exposing error details
                    return false;
                }

                return false;
            }
        }

        protected List<RequestAttachment> AttachmentList { get; set; } = new List<RequestAttachment>();

        /// <summary>
        /// Gets the list of approval types to show in the approval flow chart, including both current and future approvals
        /// </summary>
        /// <param name="request">The request object containing approval information</param>
        /// <returns>List of approval types with their ID, name, and status (completed, current, pending, or future)</returns>
        protected List<(int TypeID, string TypeName, string Status)> GetApprovalTypesToShow(Request request)
        {
            // Security: Validate input to prevent null reference exceptions
            if (request == null)
                return new List<(int TypeID, string TypeName, string Status)>();

            try
            {
                // Use ApprovalService to get approval type names
                var approvalService = ApprovalService.GetApproverRoleByApproverType;
                
                // Get all approval types in order from existing approvals
                var existingApprovalTypes = request.Approvals
                    .Where(a => a.IsSkipped != true)
                    .Select(a => new { a.ApproverTypeID, TypeName = approvalService((int)a.ApproverTypeID) })
                    .OrderBy(a => a.ApproverTypeID)
                    .Distinct()
                    .ToList();

                // Find the current approval level
                int? currentApprovalLevel = null;
                currentApprovalLevel =  ApprovalService.GetApprovalTypeByStatusID(Request.StatusID);
               

                // Determine which approval levels to show based on the request status
                var approvalTypesToShow = new List<(int TypeID, string TypeName, string Status)>();
                
                // Add existing approval types with their status
                foreach (var approvaltype in existingApprovalTypes)
                {
                    string status = "pending";
                    if (approvaltype.ApproverTypeID == currentApprovalLevel)
                        status = "current";
                     else
                        status = "completed";
                    
                    approvalTypesToShow.Add(((int)approvaltype.ApproverTypeID, approvaltype.TypeName, status));
                }

                // Add future approval types if not at PO creation stage
                if (request.StatusID != Constants.StatusOfAwaitingPOcreation)
                {
                    // Use GetNextStatusForFlowChart to determine next steps in the approval process
                    int currentStatusID = request.StatusID;
                    var processedStatusIDs = new HashSet<int>();
                    
                    // Continue until we reach PO creation or we've processed all statuses
                    while (currentStatusID != Constants.StatusOfAwaitingPOcreation && 
                           currentStatusID != 0 && 
                           !processedStatusIDs.Contains(currentStatusID))
                    {
                        processedStatusIDs.Add(currentStatusID);
                        
                        // Get the next status using ApprovalService
                        int nextStatusID = ApprovalService.GetNextStatusForFlowChart(request.ID, currentStatusID);
                        
                        // Map status to approval type
                        int approvalTypeID = ApprovalService.GetApprovalTypeByStatusID(nextStatusID);
                        
                        // Add to the list if it's a valid approval type and not already in the list
                        if (approvalTypeID > 0 && !approvalTypesToShow.Any(a => a.TypeID == approvalTypeID))
                        {
                            string approverRoleName = approvalService(approvalTypeID);
                            approvalTypesToShow.Add((approvalTypeID, approverRoleName, "future"));
                        }
                        
                        // Update for next iteration
                        currentStatusID = nextStatusID;
                        
                        // Safety check to prevent infinite loops
                        if (processedStatusIDs.Count > 20)
                        {
                            Logger.LogWarning("Security: Potential infinite loop detected in approval flow chart calculation for request {RequestId}", request.ID);
                            break;
                        }
                    }
                }
                
                // Sort by TypeID to ensure correct order
                return approvalTypesToShow.OrderBy(a => a.TypeID).ToList();
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details
                Logger.LogError(ex, "Error calculating approval flow chart for request {RequestId}", request.ID);
                return new List<(int TypeID, string TypeName, string Status)>();
            }
        }

    
        /// <summary>
        /// Validates and sanitizes a request ID from the query string
        /// </summary>
        /// <param name="idValue">The ID value from the query string</param>
        /// <returns>The validated ID as an integer, or null if invalid</returns>
        private int? ValidateAndSanitizeRequestId(string idValue)
        {
            // Security: Validate request ID is a valid integer to prevent injection attacks
            if (string.IsNullOrWhiteSpace(idValue))
                return null;

            // Security: Use regex pattern to ensure the ID contains only digits
            if (!Regex.IsMatch(idValue, @"^\d+$"))
            {
                Logger.LogWarning("Security: Invalid request ID format detected: {RequestId}", idValue);
                return null;
            }

            // Security: Parse the ID and validate it's in a reasonable range
            if (int.TryParse(idValue, out int id) && id > 0)
                return id;

            Logger.LogWarning("Security: Request ID out of valid range: {RequestId}", idValue);
            return null;
        }

        /// <summary>
        /// Validates and sanitizes a string parameter from the query string
        /// </summary>
        /// <param name="value">The value to validate</param>
        /// <param name="maxLength">Maximum allowed length</param>
        /// <returns>The sanitized string or null if invalid</returns>
        private string ValidateAndSanitizeStringParameter(string value, int maxLength = 50)
        {
            if (string.IsNullOrEmpty(value))
                return null;

            // Security: Trim and limit length to prevent overflow attacks
            string sanitized = value.Trim();
            if (sanitized.Length > maxLength)
            {
                Logger.LogWarning("Security: Oversized parameter detected and truncated");
                sanitized = sanitized.Substring(0, maxLength);
            }

            // Security: Basic validation to prevent injection
            if (sanitized.Contains('<') || sanitized.Contains('>') || 
                sanitized.Contains('"') || sanitized.Contains('\''))
            {
                Logger.LogWarning("Security: Potentially malicious characters detected in parameter");
                return null;
            }

            return sanitized;
        }

        protected override async Task OnInitializedAsync()
        {
            isLoaded = false;
            isWaiting = true;

            // Security: Use try-catch for all external service calls
            try
            {
                plantList = await RequestService.GetAllActivePlants();
                currencyList = await RequestService.GetAllCurrenciesAsync();
                countryList = await RequestService.GetAllActiveCountriesAsync();
                buList = await RequestService.GetAllActiveBusinessUnitsAsync();
            }
            catch (Exception ex)
            {
                // Security: Log the exception but don't expose details
                Logger.LogError(ex, "Error loading reference data");
               
                navigationManager.NavigateTo("/", forceLoad: true);
                return;
            }

            try
            {
                // Security: Safely parse and validate the URL
                Uri uri = navigationManager.ToAbsoluteUri(navigationManager.Uri);

                // Security: Validate and sanitize the request ID parameter
                if (QueryHelpers.ParseQuery(uri.Query).TryGetValue("id", out var _Id))
                {
                    // Security: Validate and sanitize the request ID
                    int? requestId = ValidateAndSanitizeRequestId(_Id);
                    if (requestId.HasValue)
                    {
                        linkName = "Request";
                        // Security: Use the validated and sanitized request ID
                        Request = await Task.Run(() => RequestService.GetRequestByIDReadOnlyAsync(requestId.Value));

                        if (Request == null)
                            navigationManager.NavigateTo("/", forceLoad: true);

                        // Re-fetch with tracking for edit operations
                        if (await HasAccessToRequest(Request))
                        {
                            Request = await Task.Run(() => RequestService.GetRequestByIDAsync(requestId.Value));
                        }
                        else
                        {
                            navigationManager.NavigateTo("/accessdenied", forceLoad: true);
                            return;
                        }

                        if (Request.Plant != null && !string.IsNullOrEmpty(Request.Plant.CompanyCode))
                            vendorList = RequestService.GetAllActiveVendorsByPlant(Request.Plant.CompanyCode);
                        if (Request.PlantID > 0)
                            buyerList = RequestService.GetActiveBuyersByPlantID(Convert.ToInt16(Request.PlantID));

                        if (!string.IsNullOrEmpty(Request.ShipToCountry))
                            shipToCountry = RequestService.GetCountryNameByCode(Request.ShipToCountry);

                        if (!string.IsNullOrEmpty(Request.BillToCountry))
                            billToCountry = RequestService.GetCountryNameByCode(Request.BillToCountry);

                        AttachmentList = Request.RequestAttachments.ToList();

                        if(isEditMode)
                            infoMessage =await CheckAllItemsBeforeSubmition();

                        currencyCode = await Task.Run(() => RequestService.GetCurrencyCodeByRequestID(Request.ID));

                    }
                    else
                        navigationManager.NavigateTo("/", forceLoad: true);

                }
                else
                {
                    linkName = "New Request";
                    Request.RequisitionerGUID = AppUser.EmployeeGuid;
                    await SetRequisitioner(AppUser.EmployeeGuid);

                    Request.IsDefaultAddress = true;
                }

                // Security: Validate and sanitize the type parameter
                if (QueryHelpers.ParseQuery(uri.Query).TryGetValue("type", out var _type))
                {
                    type = ValidateAndSanitizeStringParameter(_type, 20);

                    if(type == "approval" && !ShowApprovalActions)
                        approvalMessage = "Your approval is not required for this request. Please check approval chain if needed.";
                    else
                        approvalMessage = string.Empty;
                }

                isWaiting = false;
            }
            catch (Exception ex)
            {
                // Security: Log the exception but don't expose details
                Logger.LogError(ex, "Security: Exception during request initialization");
                navigationManager.NavigateTo("/", forceLoad: true);
            }

            isLoaded = true;

        }

        protected async Task<string> CheckAllItemsBeforeSubmition()
        { 
            string message = string.Empty;
            var messageBuilder = new StringBuilder();

            if (Request.ID>0)
            {
                if (Request.RequestItems == null || Request.RequestItems.Count < 1)
                {
                    string errorMessage = "At least one item must be added.";
                   
                    messageBuilder.AppendLine(errorMessage);
                }
                else
                {
                    foreach (RequestItem item in Request.RequestItems)
                    {
                        var itemAccounts = await ItemService.GetItemAccountsByItemIdAsync(item.ID); 

                        if (itemAccounts == null || itemAccounts.Count < 1)
                        {
                            string errorMessage = "Item - " + item.Description + " must have at least one account.";

                            messageBuilder.AppendLine(errorMessage);
                        }
                        else
                        {
                            if (item.DistributionType == "Percentage")
                            {
                                decimal? totalPercent = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalPercent = totalPercent + account.Quantity;
                                }
                                if (totalPercent != 100)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of 100% distribution.";

                                    messageBuilder.AppendLine(errorMessage);
                                }
                            }
                            else if (item.DistributionType == "Amount")
                            {
                                decimal? totalAmountValue = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalAmountValue = totalAmountValue + account.Quantity;
                                }

                                if (totalAmountValue != item.TotalValue)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of " + item.TotalValue + " distribution.";

                                    //message = errorMessage + Environment.NewLine + message;
                                    messageBuilder.AppendLine(errorMessage);
                                }


                            }
                            else if (item.DistributionType == "Quantity")
                            {
                                decimal? totalQuantity = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalQuantity = totalQuantity + account.Quantity;
                                }
                                if (totalQuantity != item.Quantity)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of " + item.Quantity + " distribution.";
                                    messageBuilder.AppendLine(errorMessage);
                                }
                            }
                        }
                    }
                }
            }

            message = messageBuilder.ToString();
            return message;

        }

        protected async Task<string> CheckLatestAllItemsBeforeSubmition()
        {
            string message = string.Empty;
            var messageBuilder = new StringBuilder();

            if (Request.ID > 0)
            {
                var items = await RequestService.GetLatestItemsByRequestIdAsync(Request.ID);

                if (items == null || items.Count < 1)
                {
                    string errorMessage = "At least one item must be added.";

                    messageBuilder.AppendLine(errorMessage);
                }
                else
                {
                    foreach (RequestItem item in items)
                    {
                        var itemAccounts = await ItemService.GetItemAccountsByItemIdAsync(item.ID);

                        if (itemAccounts == null || itemAccounts.Count < 1)
                        {
                            string errorMessage = "Item - " + item.Description + " must have at least one account.";

                            messageBuilder.AppendLine(errorMessage);
                        }
                        else
                        {
                            if (item.DistributionType == "Percentage")
                            {
                                decimal? totalPercent = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalPercent = totalPercent + account.Quantity;
                                }
                                if (totalPercent != 100)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of 100% distribution.";

                                    messageBuilder.AppendLine(errorMessage);
                                }
                            }
                            else if (item.DistributionType == "Amount")
                            {
                                decimal? totalAmountValue = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalAmountValue = totalAmountValue + account.Quantity;
                                }

                                if (totalAmountValue != item.TotalValue)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of " + item.TotalValue + " distribution.";

                                    //message = errorMessage + Environment.NewLine + message;
                                    messageBuilder.AppendLine(errorMessage);
                                }


                            }
                            else if (item.DistributionType == "Quantity")
                            {
                                decimal? totalQuantity = 0;
                                foreach (ItemAccount account in itemAccounts)
                                {
                                    totalQuantity = totalQuantity + account.Quantity;
                                }
                                if (totalQuantity != item.Quantity)
                                {
                                    string errorMessage = "Item - " + item.Description + " must have a total of " + item.Quantity + " distribution.";
                                    messageBuilder.AppendLine(errorMessage);
                                }
                            }
                        }
                    }
                }
            }

            message = messageBuilder.ToString();
            return message;

        }

        /// <summary>
        /// Adds a new item to the request and activates its tab
        /// Uses multiple approaches to ensure reliable tab activation
        /// </summary>
        protected async Task AddItem()
        {
            // Security: Validate that there are no unsaved items before adding a new one
            if(!Request.RequestItems.Any(item => item.ID == 0))
            {
                try
                {
                    // Create and initialize the new item
                    RequestItem item = new RequestItem();
                    item.RequestID = Request.ID;
                    item.RecipientGUID = AppUser.EmployeeGuid;
                    item.DistributionType = "Percentage";

                    // Security: Ensure the RequestItems collection exists to prevent null reference exceptions
                    if (Request.RequestItems == null)
                        Request.RequestItems = new List<RequestItem>();

                    // Add the new item to the collection
                    Request.RequestItems.Add(item);
                    
                    // Calculate the index of the newly added item's tab
                    // Count how many fixed tabs are before the item tabs (Header, Audit Logs, Approval Chain)
                    int baseTabs = 1; // Header tab is always present
                    if (Request.ID > 0)
                    {
                        baseTabs++; // Audit Logs tab
                        if (Request.StatusID != Constants.StatusOfDraft || Request.StatusID != Constants.StatusOfCancelled)
                        {
                            baseTabs++; // Approval Chain tab
                        }
                    }
                    
                    // The new item is the last one in the RequestItems collection
                    int newItemIndex = baseTabs + Request.RequestItems.Count - 1;

                    await Task.Delay(2000);
                    SelectedPage = newItemIndex;
                    // First update the UI to ensure the new tab is rendered
    
              

                }
                catch (Exception ex)
                {
                    // Security: Log any exceptions but don't expose details to the user
                    Logger.LogError(ex, "Error adding new item");
                    await JSRuntime.InvokeVoidAsync("alert", "An error occurred while adding a new item.");
                }
            }
            else
            {
                await JSRuntime.InvokeVoidAsync("alert", "Please save the current new item before adding another new item.");
            }
        }

        protected async Task SaveRequest()
        {
            ClearMessage();
            bool isValid = theForm.EditContext.Validate();

            if(isValid)
            {
                try
                {
                    if (Request.ID == 0) // New request
                    {

                        Request.CreatedOn = DateTime.Now;
                        Request.RequestorName = AppUser.FullName;
                        Request.RequestorGUID = AppUser.EmployeeGuid;
                       
                        Request.StatusID = Constants.StatusOfDraft;
                        
                        Request.ID = await Task.Run(() => RequestService.CreateRequest(Request));

                        if (Request.ID > 0)
                        {
                            isSuccess = true;
                            saveMessage = "Request saved successfully.";

                            await InsertRequestLog("Create");


                            Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
                            infoMessage = await CheckAllItemsBeforeSubmition();
                            currencyCode = await Task.Run(() => RequestService.GetCurrencyCodeByRequestID(Request.ID));
                            navigationManager.NavigateTo("/request?id=" + Request.ID);
                        }

                    }
                    else // Existing request
                    {
                        if(CheckLatestEditMode(Request.ID))
                        {
                            Request.LastUpdatedBy = AppUser.EmployeeGuid;
                            Request.LastUpdatedOn = DateTime.Now;

                            await Task.Run(() => RequestService.UpdateRequest(Request));
                            currencyCode = await Task.Run(() => RequestService.GetCurrencyCodeByRequestID(Request.ID));
                            isSuccess = true;
                            saveMessage = "Request updated successfully.";
                        }
                        else
                        {
                            isFailed = true;
                            failedMessage = "Failed to save the request, it is not edit mode now";
                        }
                    }
                  
                }
                catch (Exception ex)
                {
                    isFailed = true;
                    failedMessage = "Failed to save the request.";
                    Logger.LogError(ex, "Security: Exception during save request");
                }

                await JSRuntime.InvokeVoidAsync("OnScrollEvent");
            }
        
        }



        protected async Task SubmitRequest()
        {
            
            ClearMessage();
            bool isValid = theForm.EditContext.Validate();

           
            
            if (isValid)
            {
                IsProcessing = true;
                ProcessingMessage = "Processing submission...";

                infoMessage = await CheckLatestAllItemsBeforeSubmition();

                if (!string.IsNullOrEmpty(infoMessage) || !CheckLatestEditMode(Request.ID))
                {
                    isFailed = true;
                    isSuccess = false;

                    failedMessage = "You cannot submit the request, it is not edit mode now or validation failed.";
                    IsProcessing = false;
                    await JSRuntime.InvokeVoidAsync("OnScrollEvent");
                    return;
                }


                List<Guid?> approverguids = new List<Guid?>();
                int approvalTypeId = 0;
                
                try
                {
                    // Update request data
                    Request.LastUpdatedBy = AppUser.EmployeeGuid;
                    Request.LastUpdatedOn = DateTime.Now;
                    Request.TotalValue = GetTotalValueUSD();

                    // Save request to database
                    await Task.Run(() => RequestService.UpdateRequest(Request));
                    Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
                    currencyCode = await Task.Run(() => RequestService.GetCurrencyCodeByRequestID(Request.ID));

                    isSuccess = true;
                
                    if(Request.RequestItems != null && Request.RequestItems.Count > 0)
                    {
                        foreach (RequestItem item in Request.RequestItems.ToList())
                        {
                            item.ItemAccounts = await ItemService.GetItemAccountsByItemIdAsync(item.ID); 

                            if (item.ItemAccounts.Count == 0)
                            {
                                IsProcessing = false;
                                isValid = false;
                                isFailed = true;
                                isSuccess=false;
                                
                                failedMessage = "\"Request saved but failed to submit. Item: " + item.Description + " must have at least one item with an account assignment.";
                                break;

                            }
                        }
                    }
                    
                    if (isValid)
                    {
                        int nextStatusID = GetNextStatus(Request);
                        if (nextStatusID == 0)
                        {
                            IsProcessing = false;
                            isValid = false;
                            isFailed = true;
                            isSuccess = false;
                            failedMessage = "\"Request saved but failed to submit. No next status found. Please contact system administrator or IT web team.";
                            return;
                        }
                        else
                        {
                            approverguids = ApprovalService.GetApprovers(nextStatusID, Request);
                            if (approverguids.Count == 0)
                            {
                                IsProcessing = false;
                                isValid = false;
                                isFailed = true;
                                isSuccess = false;
                                failedMessage = "\"Request saved but failed to submit. No approver found. Please contact system administrator or IT web team.";

                            }
                            
                        }

                        if (isValid)
                        {
                            try
                            {
                                
                                approvalTypeId = ApprovalService.GetApprovalTypeByStatusID(nextStatusID);

                                await ApprovalService.SubmitRequest(approverguids, Request.ID, approvalTypeId, nextStatusID, AppUser.FullName);
                                Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));

                                saveMessage = "Request saved and submitted successfully.";
                                isSuccess = true;

                            }
                            catch (Exception ex)
                            {
                                isFailed = true;
                                isSuccess = false;
                                failedMessage = "Request saved but failed to submit.";

                                Logger.LogError(ex, "Security: Exception during submit request");
                            }

                            if (isSuccess)
                            {
                                Request.StatusID = nextStatusID;
                                Request.SubmittedOn = DateTime.Now;
                                try
                                {
                                    await Mailer.SendApprovalNotificationEmail(Request.ID, approvalTypeId, approverguids);
                                    
                                    // Make sure to stop the spinner at the end of processing
                                   
                                }
                                catch (Exception ex)
                                {
                                    isFailed = true;
                                   
                                    failedMessage = "Failed to send notification" + ex.Message;
                                    Logger.LogError(ex, "Security: Exception during sending notifications after submission");
                                }
                            }
                        }
                    }
                
                    
                }
                catch (Exception ex)
                {
                    isFailed = true;
                    failedMessage = "Failed to save and submit the request.";

                    Logger.LogError(ex, "Security: Exception during request submission");
                }
                finally
                {
                    // Hide floating loading overlay regardless of success or failure
                    IsProcessing = false;

                    await InvokeAsync(StateHasChanged);
                    await JSRuntime.InvokeVoidAsync("OnScrollEvent");
                }
            }
           
        }

        protected async Task ApproveRequest()
        {
            // Show floating loading overlay
            IsProcessing = true;
            ProcessingMessage = "Processing approval...";

            ClearMessage();
            
            if (!CanCurrentUserApprove())
            {
                isFailed = true;
                failedMessage = "Your approval is not required now, please refresh the page to check approval chain if needed.";
                IsProcessing = false;

                ApprovalComment = string.Empty;
                return;
            }
            
            try
            {
                // Get current approval type ID
                int currentApprovalTypeId = ApprovalService.GetApprovalTypeByStatusID(Request.StatusID);
                
                // Call approval service
                await ApprovalService.ApproveRequest(Request.ID, AppUser.EmployeeGuid, AppUser.FullName, ApprovalComment, currentApprovalTypeId);
                
                // Set success message
                saveMessage = "Request approved successfully.";
                isSuccess = true;
                
                // Refresh request data
                Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error approving request {RequestId}: {Message}", Request?.ID, ex.Message);
                isFailed = true;
                failedMessage = "Failed to approve the request." + ex.Message.ToString();
            }
            finally
            {
                // Hide floating loading overlay
                IsProcessing = false;
              
                ApprovalComment = string.Empty;
                
                // Force UI update
                await InvokeAsync(StateHasChanged);
            }
        }

        
        private async Task CompleteRequest()
        {
            ClearMessage();
            IsProcessing = true;
            ProcessingMessage = "Processing ...";
            int currentStatus =  RequestService.GetStatusIDByRequestID(Request.ID);

            if (currentStatus != Constants.StatusOfAwaitingPOcreation)
            {
                IsProcessing = false;
                return;
            }
              

            if (string.IsNullOrEmpty(Request.PONumber))
            {
                failedMessage = "PO Number is required when complete a request.";
                isFailed = true;
                IsProcessing = false;
                return;
            }

            try
            {
                await Task.Run(() => RequestService.UpdateRequestStatus(Request, Constants.StatusOfCompleted));
                Request.StatusID= Constants.StatusOfCompleted;

                await InsertRequestLog("Complete");
                // Set success message
                saveMessage = "Request completed.";
                isSuccess = true;

                await Mailer.SendNotificationToRequestor(Request.ID, "complete", AppUser.FullName,string.Empty);
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error completing request {RequestId}: {Message}", Request?.ID, ex.Message);
                isFailed = true;
                failedMessage = "Failed to complete the request.";
            }
            finally
            {
                // Hide floating loading overlay
                IsProcessing = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task UpdatePONumber()
        {
            ClearMessage();
            // Show floating loading overlay
            IsProcessing = true;
            ProcessingMessage = "Processing...";

            if (string.IsNullOrEmpty(Request.PONumber.Trim()))
            {
                failedMessage = "PO Number is required";
                isFailed = true;
                IsProcessing = false;
                return;
            }

            try
            {
                await Task.Run(() => RequestService.UpdateRequestStatus(Request, 0));

                await InsertRequestLog("CorrectPO");
                // Set success message
                saveMessage = "PO Number updated.";
                isSuccess = true;        
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error updating PO number for request {RequestId}: {Message}", Request?.ID, ex.Message);
                isFailed = true;
                failedMessage = "Failed to update the PO Number.";
            }
            finally
            {
                // Hide floating loading overlay
                IsProcessing = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task RejectRequest()
        {
            if (!CanCurrentUserApprove())
            {
                isFailed = true;
                failedMessage = "Your approval is not required now, please refresh the page to check approval chain if needed.";
                IsProcessing = false;

                ApprovalComment = string.Empty;
                return;
            }

            if (string.IsNullOrWhiteSpace(ApprovalComment.Trim()))
            {
                failedMessage = "Comments are required when reject a request.";
                isFailed = true;
            }
            else
            {

                showCancelConfirmDialog = true;
                dialogTitle = "Confirm Rejection";
                dialogContent = "Are you sure you want to reject this request?";
                dialogConfirmAction = "reject_request";
            }
        }
        private async Task ExecuteRejectRequest()
        {
            showCancelConfirmDialog = false;
            ClearMessage();

            // Show floating loading overlay
            IsProcessing = true;
            ProcessingMessage = "Processing rejection...";
         
            
            try
            {
                // Call rejection service
                await ApprovalService.RejectRequest(Request.ID, AppUser.EmployeeGuid, AppUser.FullName, ApprovalComment);
                
                // Set success message
                saveMessage = "Request rejected.";
                isSuccess = true;
                
                // Refresh request data
                Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error rejecting request {RequestId}: {Message}", Request?.ID, ex.Message);
                isFailed = true;
                failedMessage = "Failed to reject the request.";
            }
            finally
            {
                // Hide floating loading overlay
                IsProcessing = false;
 
                // Force UI update
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task UnlockForResubmission()
        {
            ClearMessage();
            
            // Show floating loading overlay
            IsProcessing = true;
            ProcessingMessage = "Unlocking request for resubmission...";
            
            try
            {
                // Update request status to Unlocked For Resubmission
                await Task.Run(() => RequestService.UpdateRequestStatus(Request, Constants.StatusOfAwaitingForResubmission));
                Request.StatusID = Constants.StatusOfAwaitingForResubmission;
                
                // Log the action
                await InsertRequestLog("Unlocked for resubmission");
                
                // Set success message
                saveMessage = "Request unlocked for resubmission. You can now edit and resubmit it.";
                isSuccess = true;

                // Refresh request data
                Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error unlocking request {RequestId} for resubmission: {Message}", Request?.ID, ex.Message);
                isFailed = true;
                failedMessage = "Failed to unlock the request for resubmission.";
            }
            finally
            {
                // Hide floating loading overlay
                IsProcessing = false;
                
                // Force UI update
                await InvokeAsync(StateHasChanged);
            }
        }

        private bool CanCurrentUserApprove()
        {
            // Determine if the current user is eligible to approve/reject this request at the current status
            // This should check against the workflow logic, e.g. is AppUser.EmployeeGuid in the list of current approvers
            if (Request == null || Request.ID == 0)
                return false;
            //get current approvers from approval table
           
            var currentApprovers = ApprovalService.GetApproverGuidsByRequestID(Request.ID);
            return currentApprovers.Any(x => x == AppUser.EmployeeGuid);
        }
        private int GetNextStatus(Request request)
        {
            int nextStatusID = 0;
     
            if (request.StatusID == Constants.StatusOfDraft || request.StatusID == Constants.StatusOfAwaitingForResubmission)
            {
                nextStatusID = Constants.StatusOfAwaitingFinanceReview;
                ApprovalService.GetApprovers(Constants.StatusOfAwaitingFinanceReview, request);

                List<Guid?> guids = ApprovalService.GetApprovers(nextStatusID, Request);
              
                if (guids != null && guids.Count == 0)
                    nextStatusID = Constants.StatusOfAwaitingBuyerReview;
            }
                

            return nextStatusID;
        }

   
        protected async Task OnTabSelectedAsync(SelectEventArgs args)
        {
            if(args != null)
            {
                isWaiting2 = true;
                int selectedIndex = args.SelectedIndex;
                if (selectedIndex == 0 && isEditMode && Request.ID > 0)
                {
                    ClearMessage();
                    ClearFileAttachedMessage();

                    try
                    {
                        // Show loading overlay

                        RequestItem newItem;

                        if (Request.RequestItems.Any(item => item.ID == 0))
                            newItem = Request.RequestItems.FirstOrDefault(x => x.ID == 0);
                        else
                            newItem = null;

                        if (Request.ID > 0)
                        {
                            // Refresh request data
                            Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));
                            infoMessage = await CheckAllItemsBeforeSubmition();

                            if (newItem != null)
                                Request.RequestItems.Add(newItem);

                            await InvokeAsync(StateHasChanged);
                        }

                    }
                    catch (Exception ex)
                    {
                        // Security: Log exception but don't expose details to the user
                        Logger.LogError(ex, "Error refreshing request data on tab selection for request {RequestId}: {Message}", Request?.ID, ex.Message);
                        isWaiting2 = false;
                    }
                }
                else if(selectedIndex >1 && Request.StatusID == Constants.StatusOfDraft)
                {
                    await Task.Delay(500);
                }
                else if (selectedIndex > 2 && Request.StatusID != Constants.StatusOfDraft)
                {
                    await Task.Delay(500);
                }

                isWaiting2 = false;
            }
            
        }

        private void ClearMessage()
        {
            isFailed = false;
            isSuccess = false;
            failedMessage = string.Empty;
            saveMessage = string.Empty;

            isItemFailed = false;
            isItemSuccess = false;
            successItemMessage = string.Empty;
            failedItemMessage = string.Empty;   
        }

        protected void onValueChange(ChangeArgs<bool?> args)
        {
            checkedstatus =Convert.ToBoolean( args.Value);

            if(checkedstatus && Request.PlantID > 0)
            {
               
                Plant selectedPlant = RequestService.GetPlantByID(Convert.ToInt16(Request.PlantID));

                   
                Request.ShipToStreet = selectedPlant.Street;
                Request.ShipToCity = selectedPlant.City;
                Request.ShipToCompany = selectedPlant.Description;
                Request.ShipToCountry = selectedPlant.CountryCode;
                Request.ShipToRegion = selectedPlant.RegionCode;
                Request.ShipToPostal = selectedPlant.PostalCode;

                Request.BillToCity = selectedPlant.City;
                Request.BillToCompany = selectedPlant.Description;
                Request.BillToCountry = selectedPlant.CountryCode;

                Request.BillToPostal = selectedPlant.PostalCode;
                Request.BillToRegion = selectedPlant.RegionCode;
                Request.BillToStreet = selectedPlant.Street;

                billToCountry = selectedPlant.CountryCodeNavigation.Name;
                shipToCountry = billToCountry;
                    
            }
        }

        public void PlantValueChange(@Syncfusion.Blazor.DropDowns.ChangeEventArgs<int?, Plant> args)
        {
            int plantId = Convert.ToInt16(args.Value);
            if (plantId > 0)
            {
                try
                {
                    Plant selectedPlant = RequestService.GetPlantByID(plantId);

                    if (selectedPlant != null)
                    {

                        if (!string.IsNullOrEmpty(selectedPlant.CompanyCode))
                            vendorList = RequestService.GetAllActiveVendorsByPlant(selectedPlant.CompanyCode);


                        if (selectedPlant.ID > 0)
                            buyerList = RequestService.GetActiveBuyersByPlantID(selectedPlant.ID);

                       
                            Request.ShipToStreet = selectedPlant.Street;
                            Request.ShipToCity = selectedPlant.City;
                            Request.ShipToCompany = selectedPlant.Description;
                            Request.ShipToCountry = selectedPlant.CountryCode;
                            Request.ShipToRegion = selectedPlant.RegionCode;
                            Request.ShipToPostal = selectedPlant.PostalCode;
                           

                            Request.BillToCity = selectedPlant.City;
                            Request.BillToCompany = selectedPlant.Description;
                            Request.BillToCountry = selectedPlant.CountryCode;
                            
                            Request.BillToPostal = selectedPlant.PostalCode;
                            Request.BillToRegion = selectedPlant.RegionCode;
                            Request.BillToStreet = selectedPlant.Street;
                 
                            billToCountry = selectedPlant.CountryCodeNavigation.Name;
                            shipToCountry = billToCountry;


                    }
                }
                catch(Exception ex)
                {
                    Logger.LogError(ex, "Error processing plant selection for plant ID {PlantId}: {Message}", plantId, ex.Message);
                }
                
            }

        }

        private async Task SetRequisitioner(Guid? employeeGuid)
        {
            if (employeeGuid.HasValue)
            {
                Employee employee = EmployeeHelper.GetForEmployeeGuid(employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);
                Request.RequisitionerGUID= employeeGuid.Value;
                Request.RequisitionerName = EmployeeHelper.GetFriendlyFullName(employee.FirstName, employee.LastName, employee.NickName);
                Request.RequisitionerEmail = employee.EmailAddress;
                Request.RequisitionerContact = EmployeeHelper.GetPrimaryPhoneNumber(employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);
                Request.RequisitionerUserID = employee.UserName.ToString();

                if (employee.UserName != null && employee.UserName != string.Empty && employee.UserName.ToString().Contains('\\'))
                    Request.RequisitionerUserID = employee.UserName.Substring(employee.UserName.ToString().IndexOf('\\')+1) ?? string.Empty;
                else
                    Request.RequisitionerUserID = string.Empty;
            }
            await Task.CompletedTask;
        }

  
        protected async Task InsertRequestLog(string action)
        {
            try
            {
                RequestLog log = new RequestLog();
                log.RequestID = Request.ID;
                
                if(action == "Save") log.LogText = "[SAVED] Requisition was saved by " + AppUser.FullName + " on " + DateTime.Now;
                else if (action == "Cancel")
                    log.LogText = "[CANCELLED] Requisition was " + action + " by " + AppUser.FullName + " on " + DateTime.Now;
                else if (action == "Create")
                    log.LogText = "[CREATED] Requisition was created by " + AppUser.FullName + " on " + DateTime.Now;
                else if (action == "Complete")
                    log.LogText = "[COMPLETED] Requisition was completed by " + AppUser.FullName + " on " + DateTime.Now;
                else if (action == "Unlocked for resubmission")
                    log.LogText = "[UNLOCKED] Requisition was unlocked for resubmission by " + AppUser.FullName + " on " + DateTime.Now;
                else if (action == "CorrectPO")
                    log.LogText = "PO Number was updated by " + AppUser.FullName + " on " + DateTime.Now;

                log.CreatedOn = DateTime.Now;

                await Task.Run(() => RequestService.InsertRequestLog(log));

                if (Request.ID > 0)
                    Request.RequestLogs = await Task.Run(() => RequestService.GetLogsByRequestID(Request.ID));
            }
            catch (Exception ex)
            {
                // Security: Log exception but don't expose details to the user
                Logger.LogError(ex, "Error inserting request log for request {RequestId}, action {Action}: {Message}", Request?.ID, action, ex.Message);
            }
        }

        public async Task ItemOnCommandClicked(CommandClickEventArgs<RequestItem> args)
        {
            if (args.CommandColumn.Type == CommandButtonType.Delete && args.RowData != null )
            {
                if(CheckLatestEditMode(Request.ID))
                {

                    itemToDeleteFromGrid = args.RowData;
                    showCancelConfirmDialog = true;
                    dialogTitle = "Confirm Deletion";
                    dialogContent = "Are you sure you want to delete this item?";
                    dialogConfirmAction = "delete_item";
                }
            }

            await Task.CompletedTask;
        }

        private async Task DeleteItemConfirm() // Modified to use itemToDeleteFromGrid
        {
            showCancelConfirmDialog = false;
            if (itemToDeleteFromGrid != null)
            {
                try
                {

                    bool success = await ItemService.SetItemInactiveAsync(itemToDeleteFromGrid.ID);

                    if (success) 
                    {
                        Request.RequestItems.Remove(itemToDeleteFromGrid);

                        infoMessage = await CheckAllItemsBeforeSubmition();
                     
                        StateHasChanged(); // Refresh the grid and tabs
                        isItemSuccess = true;
                        successItemMessage = "Item deleted.";
                    }
                    else
                    {
                        isItemFailed = true;
                        failedItemMessage = "Failed to deactivate item.";
                    }
                }
                catch (Exception ex)
                {
                    // Security: Log exception but don't expose details to the user
                    Logger.LogError(ex, "Error deactivating item {ItemId} for request {RequestId}: {Message}", itemToDeleteFromGrid?.ID, Request?.ID, ex.Message);
                    isItemFailed = true;
                    failedItemMessage = "Error deactivating item.";
                }
                itemToDeleteFromGrid = null; // Reset
            }
        }


        private void AttachmentSelected(SelectedEventArgs args)
        {

            ClearFileAttachedMessage();

            string fileName = args.FilesData[0].Name;
            bool duplicate = false;

            if (AttachmentList.Count > 0 && AttachmentList.Exists(c => c.FileName == fileName))
                duplicate = true;


            newFileName = Helper.GetUniqueDocumentFileName(fileName, duplicate);

            args.CurrentRequest = new List<object> { new { filename = newFileName }, new { system = "request" }, new { trid = Request.ID } };
        }

        private async Task AttachmentUploaded(SuccessEventArgs args)
        {
            ClearFileAttachedMessage();

            if (args.Operation == "upload")
            {
                RequestAttachment attachment = new RequestAttachment();
                attachment.CreatedBy = AppUser.EmployeeGuid;
                attachment.CreatedOn = System.DateTime.Now;
                attachment.FileName = newFileName;
                attachment.RequestID = Request.ID;

                try
                {
                    AttachmentBusiness.AddRequestAttachement(attachment);

                    AttachmentList = await Task.Run(() => AttachmentBusiness.GetRequestAttachmentByRequestID(Request.ID));
                }
                catch (Exception ex)
                {
                    // Security: Log exception but don't expose details to the user
                    Logger.LogError(ex, "Error uploading attachment for request {RequestId}: {Message}", Request?.ID, ex.Message);
                }
            }
        }

        public async Task OnCommandClicked(CommandClickEventArgs<RequestAttachment> args)
        {
            if (args.CommandColumn.Type == CommandButtonType.Delete && (args.RowData != null))
            {
                
                toRemoveAttachment = args.RowData;
                    
                // Use the generic confirmation dialog
                dialogTitle = "Confirm Deletion";
                dialogContent = "Are you sure you want to delete this file?";
                dialogConfirmAction = "delete_attachment";
                showCancelConfirmDialog = true;
            }

            await Task.CompletedTask;
        }
        private void ClearFileAttachedMessage()
        {
            isFileSuccess = false;
            isFileFailed = false;
            successFileMessage = String.Empty;
            failedFileMessage = String.Empty;
        }
        // Generic confirmation dialog handler method
        private async Task HandleConfirmDialogAction(string action)
        {
            switch (action)
            {
                case "delete_attachment":
                    await DeleteAttachmentConfirm();
                    break;
                case "delete_item":
                    await DeleteItemConfirm();
                    break;
                case "cancel_request":
                    await ExecuteCancelRequest();
                    break;
                case "reject_request":
                    await ExecuteRejectRequest();
                    break;
            }
        }
        
        // Request cancellation button click event
        protected void CancelRequest()
        {
            // Set confirmation dialog content and action type

            if (CheckLatestEditMode(Request.ID))
            {
                dialogTitle = "Cancel Request";
                dialogContent = "Are you sure you want to cancel this request?";
                dialogConfirmAction = "cancel_request";

                // Show confirmation dialog
                showCancelConfirmDialog = true;
            }
          
        }
        
        // Execute cancel request operation
        private async Task ExecuteCancelRequest()
        {
            showCancelConfirmDialog = false;
            ClearMessage();
            if (Request.ID > 0)
            {
                try
                {

                    Request.LastUpdatedBy = AppUser.EmployeeGuid;
                    Request.LastUpdatedOn = DateTime.Now;

                    await Task.Run(() => RequestService.UpdateRequestStatus(Request, Constants.StatusOfCancelled));

                    // Refresh the request object to get the updated status
                    Request = await Task.Run(() => RequestService.GetRequestByIDAsync(Request.ID));

                    // Show success message
                    saveMessage = "Request has been cancelled.";
                    isSuccess = true;

                    await InsertRequestLog("Cancel");

                }
                catch (Exception ex)
                {
                    // Security: Log exception but don't expose details to the user
                    Logger.LogError(ex, "Error cancelling request {RequestId}: {Message}", Request?.ID, ex.Message);
                    isFailed = true;
                    failedMessage = "Failed to cancel the request.";
                }
            }
        }
        
  
        private async Task DeleteAttachmentConfirm()
        {
                string message = string.Empty;
                showCancelConfirmDialog = false;
                ClearFileAttachedMessage();

                if (toRemoveAttachment != null && toRemoveAttachment.ID > 0)
                {
                    message = Helper.DeleteFile(toRemoveAttachment.FileName, "request", toRemoveAttachment.RequestID.ToString());

                    try
                    {
                        if (string.IsNullOrEmpty(message))
                        {
                            await Task.Run(() => AttachmentBusiness.DeleteRequestAttachement(toRemoveAttachment));

                            AttachmentList = await Task.Run(() => AttachmentBusiness.GetRequestAttachmentByRequestID(Request.ID));

                            isFileSuccess = true;
                            successFileMessage = CustomMessage.SuccessDeleteFile;
                        }

                    }
                    catch (Exception ex)
                    {
                        // Security: Log exception but don't expose details to the user
                        Logger.LogError(ex, "Error deleting attachment {AttachmentId} for request {RequestId}: {Message}", toRemoveAttachment?.ID, Request?.ID, ex.Message);
                        isFileFailed = true;
                        successFileMessage = CustomMessage.FailedDeleteFile;
                    }

                    toRemoveAttachment = null;
                }
        }

   
        private decimal? GetTotalValueUSD()
        {
            decimal? totalValue = 0;
            Currency cc = RequestService.GetCurrencyByRequestIDAsync(Request.ID); 
            decimal? totalActAmount = RequestService.GetTotalAmountyRequestIdAsync(Request.ID);

            if(cc != null)
                totalValue = totalActAmount * cc.ExchangeRateToUSD;

            return totalValue;
        }

        private async static Task<string> GetCostCenters(int itemId)
        {
            string costCenters = string.Empty;
            var itemAccounts = await ItemService.GetItemAccountsByItemIdAsync(itemId);

            if (itemAccounts != null && itemAccounts.Count > 0)
            {
                costCenters = string.Join(",", itemAccounts.Select(itemAccount => itemAccount.CostCenter?.SAPCode));

                if (!string.IsNullOrEmpty(costCenters))
                    costCenters = costCenters.TrimEnd(',');
            }

           
            return costCenters;
        }



        private bool CheckLatestEditMode(int requestId)
        {
           
                bool isEdit = false;

                if (requestId == 0)
                    isEdit = true;
                else if (requestId > 0 && Request.RequestorGUID == AppUser.EmployeeGuid)
                {
                    int status = RequestService.GetStatusIDByRequestID(requestId);

                    if (status == Constants.StatusOfDraft || status == Constants.StatusOfAwaitingForResubmission)
                        isEdit = true;
                    else
                        isEdit = false;

                }
                return isEdit;
           
        }

    }
}
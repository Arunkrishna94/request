using CommScope.AppHelper;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using ProcurementRequest.Common;
using ProcurementRequest.Common.Business;
using ProcurementRequest.Helpers;
using Syncfusion.Blazor.Grids;
using Syncfusion.Blazor.Inputs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProcurementRequest.Pages
{
    public partial class ItemForm
    {


        [Inject]
        private NavigationManager navigationManager { get; set; }

        [Inject]
        private ILogger<ItemForm> Logger { get; set; }

        [CascadingParameter]
        private AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; }

        protected Request Request { get; set; } = new Request();
        protected List<Unit> UnitList { get; set; } = new List<Unit>();
        protected List<MaterialGroup> MaterialGroupList { get; set; } = new List<MaterialGroup>();
        protected List<AccountType> AccountTypeList { get; set; } = new List<AccountType>();
        protected List<CostCenter> CostCenterList { get; set; } = new List<CostCenter>();
        protected List<ProfitCenter> ProfitCenterList { get; set; } = new List<ProfitCenter>();

        // Account assignments logic
        protected List<ItemAccount> AccountAssignments { get; set; } = new List<ItemAccount>();
        protected List<ItemAttachment> AttachmentList { get; set; } = new List<ItemAttachment>();

        protected ItemAttachment toRemoveAttachment;
        protected SfGrid<ItemAccount> AccountGrid;
        private EditForm theForm;

        private bool isLoaded = true;
        private bool isWaiting = false;

        private bool isSuccess = false;
        private bool isFailed = false;
        private string failedMessage = string.Empty;
        private string saveMessage;

        private bool isAccountSuccess = false;
        private bool isAccountFailed = false;
        private string successAccountMessage = string.Empty;
        private string failedAccountMessage = string.Empty;
        private string validationAccountMessage = string.Empty;

        private bool isFileSuccess = false;
        private bool isFileFailed = false;
        private string successFileMessage = string.Empty;
        private string failedFileMessage = string.Empty;

       
        private bool showDeleteConfirmDialog = false;


        private string newFileName;
        private string currencyCode = string.Empty;

        private SfGrid<ItemAttachment> theGridAttachment;
        private DialogSettings DialogParams = new DialogSettings { MinHeight = "450px", Width = "450px" };

        protected RequestItem _Item;
 
        [Parameter]
        public EventCallback OnItemSaved { get; set; }

        [Parameter]
        public RequestItem Item { get; set; }

        [Parameter]
        public bool isEditMode { get; set; }
        private decimal? totalValue
        {
            get
            {
                decimal? valueTotal = 0;
                if (Item != null && Item.Quantity > 0 && Item.Price > 0 && Item.NetPricePer > 0)
                    valueTotal = Item.Quantity * Item.Price / Item.NetPricePer;

                return valueTotal;
            }
        }

        private string headerName
        {
            get
            {
                string name = "Percentage";

                if (Item != null)
                {
                    if (Item.DistributionType == "Percentage")
                        name = "Percentage";
                    else
                        name = Item.DistributionType;
                }

                return name;
            }
        }

        

        private string numberboxFormat
        {
            get
            {
                string format = "N2";

                if (Item != null && Item.DistributionType == "Percentage")
                {
                        format = "###.## '%'";
                }
                else if (Item != null && Item.DistributionType == "Amount")
                {
                    format = "N2";
                }
                else if (Item != null && Item.DistributionType == "Quantity")
                {
                    format = "N3";
                }

                    return format;
            }
        }

        protected override async Task OnInitializedAsync()
        {
            try
            {
                // Security: Validate user identity before proceeding
                if (AppUser == null || AppUser.EmployeeGuid == Guid.Empty)
                {
                    Logger.LogWarning("Security: Attempted to initialize ItemForm with invalid user context");
                    navigationManager.NavigateTo("/", forceLoad: true);
                    return;
                }

                // Security Note: Using GlobalConfiguration for secure database connection
                UnitList = await RequestService.GetAllUnitsAsync();
                MaterialGroupList = await RequestService.GetAllMaterialGroupsAsync();
                AccountTypeList = await RequestService.GetAllAccountTypesAsync();
                ProfitCenterList = await RequestService.GetAllProfitCentersAsync();
            }
            catch (Exception ex)
            {
                // Security: Log any unhandled exceptions
                Logger.LogError(ex, "Unhandled exception in ItemForm initialization: {Message}", ex.Message);
            }
            await SetRequisitioner(AppUser.EmployeeGuid);
        }

        protected override async Task OnParametersSetAsync()
        {
            try
            {
                // Security: Validate user identity before proceeding
                if (AppUser == null || AppUser.EmployeeGuid == Guid.Empty)
                {
                    Logger.LogWarning("Security: Attempted to initialize ItemForm parameters with invalid user context");
                    navigationManager.NavigateTo("/", forceLoad: true);
                    return;
                }


                // Initialize collections to prevent null reference exceptions
                AttachmentList = new List<ItemAttachment>();
                Request = new Request();
                AccountAssignments = new List<ItemAccount>();
                ClearFileAttachedMessage();
                ClearMessage();

                // Security: Validate input to prevent null reference exceptions
                if (Item == null)
                {
                    navigationManager.NavigateTo("/", forceLoad: true);
                    return;
                }

                // Load item details if ID is provided
                if (Item.ID > 0)
                {
                    try
                    {
                        // Security: Load data with proper exception handling
                        Item = await Task.Run(() => ItemService.GetRequestItemByIdAsync(Convert.ToInt32(Item.ID)));

                        if (Item != null)
                        {
                            AccountAssignments = Item.ItemAccounts?.ToList() ?? new List<ItemAccount>();
                            AttachmentList = Item.ItemAttachments?.ToList() ?? new List<ItemAttachment>();
                        }
                        else
                        {
                            Logger.LogWarning("Item with ID {ItemId} not found", Item.ID);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Security: Log exception but don't expose details to the user
                        Logger.LogError(ex, "Error loading item details for item {ItemId}: {Message}", Item.ID, ex.Message);
                    }
                }

                // Load currency code if request ID is provided
                if (Item.RequestID > 0)
                {
                   
                    currencyCode = await Task.Run(() => RequestService.GetCurrencyCodeByRequestID(Item.RequestID));

                    try
                    {
                        // Security: Load cost centers with proper exception handling using GlobalConfiguration
                        var allCostCenters = await RequestService.GetCentersbyRequestIdAsync(Item.RequestID);
                       
                        if(Item.ID > 0)
                        {
                            var itemAccounts = await ItemService.GetItemAccountsByItemIdAsync(Item.ID);

                            if (itemAccounts != null && itemAccounts.Count > 0)
                            {
                                foreach (var itemAccount in itemAccounts)
                                {
                                    if (itemAccount.CostCenterID != null && itemAccount.CostCenterID > 0 && itemAccount.CostCenter != null && !allCostCenters.Contains(itemAccount.CostCenter))
                                    {
                                         allCostCenters.Add(itemAccount.CostCenter);
                                    }
                                }
                            }
                        }

                        CostCenterList = allCostCenters?.ToList() ?? new List<CostCenter>();
                    }
                    catch (Exception ex)
                    {
                        // Security: Log exception but don't expose details to the user
                        Logger.LogError(ex, "Error loading cost centers for request {RequestId}: {Message}", Item.RequestID, ex.Message);
                        CostCenterList = new List<CostCenter>(); // Provide empty list to prevent null reference exceptions
                    }
                }
            }
            catch (Exception ex)
            {
                // Security: Log any unhandled exceptions
                Logger.LogError(ex, "Unhandled exception in ItemForm parameter initialization: {Message}", ex.Message);
            }
        }

        private void OnGridActionBegin(ActionEventArgs<ItemAccount> args)
        {
         
            if (args.RequestType == Syncfusion.Blazor.Grids.Action.Add && Item.ID <= 0)
            {
                // Generate a unique negative ID for new records
                var rand = new Random();
                int newId;
                do
                {
                    newId = -rand.Next(1, int.MaxValue);
                } while (AccountAssignments.Any(a => a.ID == newId));

                args.Data.ID = newId;
            }

            if (args.RequestType == Syncfusion.Blazor.Grids.Action.Add || args.RequestType == Syncfusion.Blazor.Grids.Action.BeginEdit)
            {
                if (args.Data != null)
                    args.Data.CurrentAccountType = Item.AccountType;

                if (args.RequestType == Syncfusion.Blazor.Grids.Action.Add && Item.DistributionType == "Percentage" && args.Data != null)
                {
                    args.Data.Quantity = (decimal?)100.00;
                }
            }
        }

        protected async Task OnGridActionComplete(ActionEventArgs<ItemAccount> args)
        {
            ClearMessage();

            if (!CheckLatestEditMode(Convert.ToInt32(Item.RequestID)))
            {
                isAccountFailed = true;
                // Security: Don't expose detailed exception messages to the user
                failedAccountMessage = "Action Failed. This request is no longer in edit mode.";
                return;
            }
                

            try
            {
                if (Item.ID > 0)
                {
                    // Existing item: persist changes to DB
                    if (args.RequestType == Syncfusion.Blazor.Grids.Action.Save)
                    {
                    
                        if (args.Action == "Add")
                        {
                            args.Data.ItemID = Item.ID;
                            args.Data.ID = await Task.Run(() => ItemService.AddItemAccountAsync(args.Data));

                            if (AccountAssignments.Count == 1)
                                await Task.Run(() => ItemService.UpdateAssignAndDistributeByID(Item.ID, Item.AccountType, Item.DistributionType));

                            if (args.Data.ID > 0)
                            {
                                isAccountSuccess = true;
                                successAccountMessage = "Assignment saved successfully.";
                            }
                        }
                        else if (args.Action == "Edit")
                        {
                            await Task.Run(() => ItemService.UpdateItemAccountAsync(args.Data));
                            isAccountSuccess = true;
                            successAccountMessage = "Assignment saved successfully.";
                        }
                    }
                    else if (args.RequestType == Syncfusion.Blazor.Grids.Action.Delete)
                    {
                      
                        bool deleted = await Task.Run(() => ItemService.DeleteItemAccountAsync(args.Data.ID));
                        if (deleted)
                        {
                            isAccountSuccess = true;
                            successAccountMessage = "Assignment deleted.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Security: Log exception with appropriate context
                Logger.LogError(ex, "Error processing grid action {RequestType} for item account on item {ItemId}: {Message}",
                    args.RequestType, Item?.ID, ex.Message);

                isAccountSuccess = false;
                isAccountFailed = true;
                // Security: Don't expose detailed exception messages to the user
                failedAccountMessage = "Action Failed. Please contact support if the problem persists.";
            }
        }

        protected async Task HandleValidSubmit()
        {
            ClearMessage();
            if (Item == null || Item.RequestID == 0)
                return;

            if (!CheckLatestEditMode(Convert.ToInt32(Item.RequestID)))
            {
                isFailed = true;
                failedMessage = "Request is not in edit mode.";

                await JSRuntime.InvokeVoidAsync("OnScrollEvent");
                return;
            }
                
            bool isValid = theForm.EditContext.Validate();

            if (!isValid)
                return;

            //Check Edit mode

            if (isEditMode)
            {
                try
                {
                    //caculate total value of the item
                    Item.TotalValue = totalValue;

                    if (Item.ID == 0)
                    {
                        if (AccountAssignments == null || AccountAssignments.Count == 0)
                        {
                            isFailed = true;
                            failedMessage = "A least one account assignment is required.";
                            await JSRuntime.InvokeVoidAsync("OnScrollEvent");
                            return;
                        }
                        if (Item.RequestID > 0)
                        {
                            Item.CreatedOn = DateTime.Now;

                            // Ensure ID is zero before insert to avoid identity insert error
                            Item.ID = 0;
                            Item.IsActive = true;
                            Item.ID = await Task.Run(() => RequestService.AddRequestItemAsync(Item));

                            if (Item.ID > 0 && AccountAssignments != null && AccountAssignments.Count > 0)
                            {
                                foreach (var itemAccount in AccountAssignments)
                                {
                                    itemAccount.ItemID = Item.ID;
                                    itemAccount.ID = 0;

                                    await Task.Run(() => ItemService.AddItemAccountAsync(itemAccount));

                                }

                                isSuccess = true;
                                saveMessage = "Item added successfully.";
                                Item = await Task.Run(() => ItemService.GetRequestItemByIdAsync(Item.ID));
                                AccountAssignments = Item.ItemAccounts.ToList();
                            }
                        }
                    }
                    else
                    {
                        Item.LastUpdatedOn = DateTime.Now;
                        await Task.Run(() => RequestService.UpdateRequestItemAsync(Item));

                        isSuccess = true;
                        saveMessage = "Item saved successfully.";
                    }
                }
                catch (Exception ex)
                {
                    // Security: Log exception with appropriate context
                    Logger.LogError(ex, "Error saving item {ItemId} for request {RequestId}: {Message}",
                        Item?.ID, Item?.RequestID, ex.Message);

                    isFailed = true;
                    // Security: Don't expose detailed exception messages to the user
                    failedMessage = "Failed to save the item. Please contact support if the problem persists.";
                }
            }
            else
            {

                isFailed = true;
                failedMessage = "Request is not in edit mode.";
            }

            await JSRuntime.InvokeVoidAsync("OnScrollEvent");
        }

  
        private async Task SetRequisitioner(Guid? employeeGuid)
        {
          
                // Security: Validate input to prevent null reference exceptions
                if (!employeeGuid.HasValue || employeeGuid.Value == Guid.Empty)
                    return;

                // Security: Validate item to prevent null reference exceptions
                if (Item == null)
                    return;

                try
                {
                    Employee employee = EmployeeHelper.GetForEmployeeGuid(employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);

                    // Security: Validate employee to prevent null reference exceptions
                    if (employee == null)
                    {
                        Logger.LogWarning("Employee with GUID {EmployeeGuid} not found when setting requisitioner", employeeGuid.Value);
                        return;
                    }

                    Item.RecipientGUID = employeeGuid;
                    Item.RecipientName = EmployeeHelper.GetFriendlyFullName(employee.FirstName, employee.LastName, employee.NickName);
                    Item.RecipientEmail = employee.EmailAddress;
                    Item.RecipientPhone = EmployeeHelper.GetPrimaryPhoneNumber(employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);

                    if (employee.UserName != null && employee.UserName != string.Empty && employee.UserName.ToString().Contains('\\'))
                        Item.RecipientUserID = employee.UserName.Substring(employee.UserName.ToString().IndexOf('\\')+1) ?? string.Empty;
                    else
                        Item.RecipientUserID = string.Empty;
            }
                catch (Exception ex)
                {
                    // Security: Log exception but don't expose details to the user
                    Logger.LogError(ex, "Error retrieving employee information for GUID {EmployeeGuid}: {Message}", employeeGuid.Value, ex.Message);
                }

            await Task.CompletedTask;
        }

        private void AttachmentSelected(SelectedEventArgs args)
        {
            try
            {
                // Security: Validate input to prevent null reference exceptions
                if (args == null || args.FilesData == null || args.FilesData.Count == 0)
                    return;

                ClearFileAttachedMessage();

                // Security: Validate file data to prevent null reference exceptions
                string fileName = args.FilesData[0].Name;

                if (string.IsNullOrEmpty(fileName))
                    return;

                // Security: Validate item to prevent null reference exceptions
                if (Item == null || Item.ID <= 0)
                    return;

                bool duplicate = false;

                // Security: Check for duplicate filenames
                if (AttachmentList != null && AttachmentList.Count > 0 && AttachmentList.Exists(c => c.FileName == fileName))
                    duplicate = true;

                // Security: Generate unique filename to prevent overwriting existing files
                newFileName = Helper.GetUniqueDocumentFileName(fileName, duplicate);
                // Success case - no need to log

                args.CurrentRequest = new List<object> { new { filename = newFileName }, new { system = "item" }, new { trid = Item.ID } };
            }
            catch (Exception ex)
            {
                // Security: Log any unhandled exceptions
                Logger.LogError(ex, "Unhandled exception in AttachmentSelected: {Message}", ex.Message);
            }
        }

        private async Task AttachmentUploaded(SuccessEventArgs args)
        {
            try
            {
                // Security: Validate input to prevent null reference exceptions
                if (args == null)
                    return;

                ClearFileAttachedMessage();

                if (args.Operation == "upload")
                {
                    // Security: Validate user identity before proceeding
                    if (AppUser == null || AppUser.EmployeeGuid == Guid.Empty)
                    {
                        Logger.LogWarning("Security: Attempted to upload attachment with invalid user context");
                        isFileFailed = true;
                        failedFileMessage = "Unable to upload file. Authentication error.";
                        return;
                    }

                    // Security: Validate item to prevent null reference exceptions
                    if (Item == null || Item.ID <= 0)
                    {
                        Logger.LogWarning("Security: Attempted to upload attachment for invalid item ID: {ItemId}", Item?.ID);
                        isFileFailed = true;
                        failedFileMessage = "Unable to upload file. Item not found.";
                        return;
                    }

                    ItemAttachment attachment = new ItemAttachment();
                    attachment.CreatedBy = AppUser.EmployeeGuid;
                    attachment.CreatedOn = System.DateTime.Now;
                    attachment.FileName = newFileName;
                    attachment.ItemID = Item.ID;

                 
                    // Security: Add attachment with proper exception handling
                    AttachmentBusiness.AddItemAttachement(attachment);

                    // Security: Get attachments with proper exception handling
                    AttachmentList = await Task.Run(() => AttachmentBusiness.GetitemAttachmentsByItemID(Item.ID));

                    isFileSuccess = true;
                    successFileMessage = "File uploaded successfully.";
                  
                }
            }
            catch (Exception ex)
            {
                // Security: Log any unhandled exceptions
                Logger.LogError(ex, "Unhandled exception in AttachmentUploaded: {Message}", ex.Message);
                isFileFailed = true;
                failedFileMessage = "An unexpected error occurred. Please contact support if the problem persists.";
            }
        }

        public async Task OnCommandClicked(CommandClickEventArgs<ItemAttachment> args)
        {
            try
            {
                // Security: Validate input to prevent null reference exceptions
                if (args == null || args.CommandColumn == null)
                    return;


                if (!CheckLatestEditMode(Convert.ToInt32(Item.RequestID)))
                    return;
           

                if (args.CommandColumn.Type == CommandButtonType.Delete)
                {
                    // Security: Validate row data to prevent null reference exceptions
                    if (args.RowData != null)
                    {
                        toRemoveAttachment = args.RowData;
                        showDeleteConfirmDialog = true;
                    }
                    else
                    {
                        Logger.LogWarning("Delete command clicked with null row data");
                    }
                }
            }
            catch (Exception ex)
            {
                // Security: Log any unhandled exceptions
                Logger.LogError(ex, "Unhandled exception in OnCommandClicked: {Message}", ex.Message);
            }
            await Task.CompletedTask;
        }

        private void ClearFileAttachedMessage()
        {
            
            // Security: Clear all file-related message flags and text
            isFileSuccess = false;
            isFileFailed = false;
            successFileMessage = String.Empty;
            failedFileMessage = String.Empty;
        }

        private async Task DeleteConfirm()
        {
           
                // Security: Initialize variables and clear messages
                string message = string.Empty;
                showDeleteConfirmDialog = false;
                ClearFileAttachedMessage();

                // Security: Validate attachment to prevent null reference exceptions
                if (toRemoveAttachment == null || toRemoveAttachment.ID <= 0)
                {
                    isFileFailed = true;
                    failedFileMessage = "Unable to delete file. Invalid attachment."; 
                    return;
                }

                // Security: Validate item to prevent null reference exceptions
                if (Item == null || Item.ID <= 0)
                {
                    isFileFailed = true;
                    failedFileMessage = "Unable to delete file. Item not found."; 
                    return;
                }

                try
                {
                    // Security: Delete file with proper exception handling
                    message = Helper.DeleteFile(toRemoveAttachment.FileName, "item", toRemoveAttachment.ItemID.ToString());
                    
                    if (!string.IsNullOrEmpty(message))
                    {
                        Logger.LogWarning("Error deleting file {FileName} for item {ItemId}: {Message}", 
                            toRemoveAttachment.FileName, toRemoveAttachment.ItemID, message);
                        isFileFailed = true;
                        failedFileMessage = "Unable to delete file: " + message;
                        return;
                    }

                    // Security: Delete attachment record with proper exception handling
                    await Task.Run(() => AttachmentBusiness.DeleteItemAttachement(toRemoveAttachment));

                    // Security: Get updated attachments list with proper exception handling
                    AttachmentList = await Task.Run(() => AttachmentBusiness.GetitemAttachmentsByItemID(Item.ID));

                    isFileSuccess = true;
                    successFileMessage = CustomMessage.SuccessDeleteFile;
                }
                catch (Exception ex)
                {
                    // Security: Log exception but don't expose details to the user
                    Logger.LogError(ex, "Error deleting attachment {AttachmentId} for item {ItemId}: {Message}", 
                        toRemoveAttachment.ID, Item.ID, ex.Message);
                    isFileFailed = true;
                    failedFileMessage = "Unable to delete file. Please contact support if the problem persists.";
                }
                
                toRemoveAttachment = null;
           
        }

        private void ClearMessage()
        {
           
                // Security: Clear all message flags and text
                isFailed = false;
                isSuccess = false;
                failedMessage = string.Empty;
                saveMessage = string.Empty;
                
                isAccountFailed = false;
                isAccountSuccess = false;
                successAccountMessage = string.Empty;
                failedAccountMessage = string.Empty;
            
        }

        private bool CheckLatestEditMode(int requestId)
        {

            bool isEdit = false;

            if (requestId == 0)
                isEdit = true;
            else if (requestId > 0 )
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

using Microsoft.AspNetCore.Components;
using System;
using System.Threading.Tasks;
using ProcurementRequest.Common.Business;
using ProcurementRequest.Common;
using Microsoft.Extensions.Logging;

namespace ProcurementRequest.Pages
{
    public partial class Home
    {
        [CascadingParameter]
        private AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; }

        [Inject]
        private ILogger<RequestForm> Logger { get; set; }

        private bool isLoaded = false;


        protected override async Task OnInitializedAsync()
        {
            if (AppUser != null)  // this could be null, if AppUserStateProvider is loading
            {
                try
                {
          
                    // Using static RequestService class directly with fully qualified name
                    AppUser.MyTaskCount = ProcurementRequest.Common.Business.RequestService.GetCountPendingUserApprovalAsync(AppUser.EmployeeGuid);
                    
                    // Get count of requests awaiting PO creation for the current user (if they are a buyer)
                    AppUser.AwaitingPOCreationCount = ProcurementRequest.Common.Business.RequestService.GetCountAwaitingPOCreationForBuyerAsync(AppUser.EmployeeGuid);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "Error loading user details: {Message}", ex.Message);
                }

                isLoaded = true;
            }
            
            await Task.CompletedTask;
        }

    }
}

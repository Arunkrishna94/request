using ProcurementRequest.Common;
using Microsoft.AspNetCore.Components;
using System.Threading.Tasks;

namespace ProcurementRequest.Shared
{
    public partial class LoginDisplay
    {
        [CascadingParameter]
        private ProcurementRequest.Common.AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppUserStateProvider AppUserStateProvider { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; }

        [Inject]
        private NavigationManager NavigationManager { get; set; }

        private string displayName;
        private string appStatusMessage;

        protected override void OnInitialized()
        {
            // Use OnParametersSet to ensure CascadingParameters are available
            if (AppUser != null && AppSettings != null)  // Check both AppUser and AppSettings for null
            {
                displayName = AppUser.FullName;
                appStatusMessage = AppSettings.AppStatusMessage;
            }
        }

        private async Task EndImpersonation()
        {
            // Clear the AppUser of the app, which will force it to reset to the authenticated user 
            AppUserStateProvider.AppUser = null;
            await AppUserStateProvider.SaveAppUser();

            NavigationManager.NavigateTo("/", forceLoad: true);
        }
    }
}

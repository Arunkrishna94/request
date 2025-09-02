using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ProcurementRequest.Common;
using System.Threading.Tasks;

namespace ProcurementRequest.Shared
{
    public partial class MainLayout
    {
        [CascadingParameter]
        private ProcurementRequest.Common.AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppUserStateProvider AppUserStateProvider { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; }


       

        private string displayName;
        private string appTitle;
        private string appStatusMessage;

        private string imageUrl;
        private bool showPhoto = false;

        protected override void OnInitialized()
        {
            // Use OnParametersSet to ensure CascadingParameters are available
            if (AppUser != null && AppSettings != null)  // Check both AppUser and AppSettings for null
            {
                appTitle = AppSettings.AppTitle;
                appStatusMessage = AppSettings.AppStatusMessage;
                if (!string.IsNullOrEmpty(AppSettings.o365ProfilePicture))
                {
                    
                    showPhoto = true;
                    imageUrl = AppSettings.o365ProfilePicture + (AppUser.EmployeeGuid) + ".jpg";
                }
 
                displayName = AppUser.FullName;
            }
        }


        private async void OnTopClick()
        {
            await JSRuntime.InvokeVoidAsync("OnScrollEvent");
           
        }
    }
}

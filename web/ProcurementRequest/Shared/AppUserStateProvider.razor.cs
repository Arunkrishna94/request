using CommScope.AppHelper;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Configuration;
using ProcurementRequest.Common;
using ProcurementRequest.Common.Helpers;
using System.Security.Claims;
using System.Threading.Tasks;


namespace ProcurementRequest.Shared
{
    /// <summary>
    /// Custom made "State Providing Parent Component", which will remember certain things during a user's browser session
    /// </summary>
    public partial class AppUserStateProvider
    {
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; }

        [Inject]
        private ProtectedSessionStorage ProtectedSessionStore { get; set; }

        private bool isLoaded;

        [Parameter]
        public RenderFragment ChildContent { get; set; }

        /// <summary>
        /// This property represents the currently logged on user and will be cascaded down to all child components (the pages of the app)
        /// </summary>
        public AppUser AppUser { get; set; }

        public AppSettings AppSettings { get; set; } = null!;

        [Inject]
        private IConfiguration Configuration { get; set; } = default!;

        // This component is also capable of displaying an error message regarding the retrieval of the user's Corporate Directory employee record 
        public string EmployeeRecordExceptionMessage = string.Empty;

        protected override async Task OnInitializedAsync()
        {
            SetAppSettingsFromConfiguration();

            ProtectedBrowserStorageResult<AppUser> appUserResult = await ProtectedSessionStore.GetAsync<AppUser>("AppUser");

            if (!appUserResult.Success || appUserResult.Value == null)
            {
                await SetAppUserFromAuthenticatedUser();
                if(string.IsNullOrEmpty(EmployeeRecordExceptionMessage))
                    await SaveAppUser();
            }
            else
            {
                AppUser = appUserResult.Value;
            }

            isLoaded = true;
        }

        private async Task SetAppUserFromAuthenticatedUser()
        {
            AuthenticationState authState = await AuthenticationStateTask;
            ClaimsPrincipal user = authState.User;
        
            if (user.Identity.IsAuthenticated)
            {
                AppUser = new AppUser();

                try
                {
                   
                    Employee employee = EmployeeHelper.GetForLogin(user.Identity.Name, AppSettings.CorporateDirectoryConnectionString);

                    // This is the only time the actual logged in user properties will be set
                    AppUser.ActualEmployeeGuid = employee.EmployeeGuid;
                    AppUser.ActualUserName = employee.UserName;
                    AppUser.ActualFullName = EmployeeHelper.GetFriendlyFullName(employee);
                    AppUser.ActualEmailAddress = employee.EmailAddress;

                    AppUser.EmployeeGuid = AppUser.ActualEmployeeGuid;
                    AppUser.UserName = AppUser.ActualUserName;
                    AppUser.FullName = AppUser.ActualFullName;
                    AppUser.EmailAddress = AppUser.ActualEmailAddress;

                }
                catch (EmployeeRecordException empEx)
                {
                    EmployeeRecordExceptionMessage = empEx.Message;
                    Mailer.SendErrorLog(empEx, AppUser);
                }
            }
        }

        private void SetAppSettingsFromConfiguration()
        {
            
            AppSettings = new AppSettings();

            AppSettings = GlobalConfiguration.GetAppSettings();
           
        }

        public async Task SaveAppUser()
        {
            await ProtectedSessionStore.SetAsync("AppUser", AppUser);
        }


    }
}

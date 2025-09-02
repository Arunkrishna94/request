using ProcurementRequest.Common;
using ProcurementRequest.Shared;

using CommScope.AppHelper;
using Microsoft.AspNetCore.Components;
using System;
using System.Threading.Tasks;
using ProcurementRequest.Common.Business;
using ProcurementRequest.Common;

namespace ProcurementRequest.Pages
{
    public partial class Impersonate
    {
        [CascadingParameter]
        private AppUserStateProvider AppUserStateProvider { get; set; }

        [CascadingParameter]
        private AppUser AppUser { get; set; }

        [CascadingParameter]
        private AppSettings AppSettings { get; set; }

        [Inject]
        private NavigationManager navigationManager { get; set; }

        protected override async Task OnInitializedAsync()
        {
            if(!AppUser.IsAdminUser || string.IsNullOrEmpty(AppSettings.AppStatusMessage))
            {
                navigationManager.NavigateTo("/accessdenied");
            }
        }

        private async Task SetImpersonatedUser(Guid? employeeGuid)
        {
            if (employeeGuid.HasValue)
            {
                Employee employee = EmployeeHelper.GetForEmployeeGuid(employeeGuid.Value, AppSettings.CorporateDirectoryConnectionString);

                // Update the AppUser of the app 
                AppUser appUser = AppUser;
                appUser.IsImpersonating = true;
                appUser.EmployeeGuid = employee.EmployeeGuid;
                appUser.UserName = employee.UserName;
                appUser.FullName = EmployeeHelper.GetFriendlyFullName(employee);
                appUser.EmailAddress = employee.EmailAddress;

             //   appUser.RoleID = RoleBusiness.GetUserRoleByEmployeeByGUID((Guid)employeeGuid);

                AppUserStateProvider.AppUser = appUser;
                await AppUserStateProvider.SaveAppUser();

                navigationManager.NavigateTo("/", forceLoad: true);
            }
        }

        

    }
}

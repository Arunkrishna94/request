using CommScope.AppHelper;
using System;
using System.Collections.Generic;
using ProcurementRequest.Common.Business;
using System.Threading.Tasks;

namespace ProcurementRequest.Common
{
    /// <summary>
    /// Represents the currently logged in user
    /// </summary>
    public class AppUser
    {
        // The properties below represent the employee the app considers to be the user, perhaps being impersonating
        public Guid EmployeeGuid { get; set; } = Guid.Empty;
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string EmailAddress { get; set; }

        public bool IsImpersonating { get; set; }

        // The properties below represent the actual logged in employee using the app, whether they are impersonating or not. 
        public Guid ActualEmployeeGuid { get; set; } = Guid.Empty;

      
        public string ActualUserName { get; set; }
        public string ActualFullName { get; set; }
        public string ActualEmailAddress { get; set; }

        public string BusinessPhone { get; set; }

     

        public int MyTaskCount { get; set; } = 0;
        
        public int AwaitingPOCreationCount { get; set; } = 0;

        
        public bool IsAdminUser {
            get 
                {

                bool isAdminUser = false;
                
                isAdminUser = UserRoleService.CheckUserRole(EmployeeGuid, 1);

                return isAdminUser;
            }
        }

        public bool IsBuyer {
            get {

                bool isbuyer = false;

                isbuyer =  RequestService.IsUserBuyer(EmployeeGuid);

                return isbuyer;
            }
        }

        public bool IsPlantApprover {
            get {

                bool isapprover = false;

                isapprover = RequestService.IsUserPlantApprover(EmployeeGuid);

                return isapprover;
            }
        }

        public bool IsSuperUser {
            get {

                bool isSuperUser = false;

                isSuperUser = UserRoleService.CheckUserRole(EmployeeGuid, 2);

                return isSuperUser;
            }
        }

    }
}

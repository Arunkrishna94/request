using System;
using System.Threading.Tasks;
using System.Linq;
using ProcurementRequest.Common;

namespace ProcurementRequest.Common.Business
{
    public static class UserRoleService
    {
        /// <summary>
        /// Checks if a user has a specific role by their GUID.
        /// </summary>
        /// <param name="userGuid">The user's GUID.</param>
        /// <param name="roleName">The role name to check.</param>
        /// <returns>True if the user has the role, false otherwise.</returns>
        public static bool CheckUserRole(Guid userGuid, int roleID)
        {
            using (var context = new ProcurementRequestContext())
            {
                // Check if a user with the given GUID has the specified roleID
                return context.UserRoles
                    .Any(r => r.UserGUID == userGuid && r.Role == roleID);
            }
        }
    }
}

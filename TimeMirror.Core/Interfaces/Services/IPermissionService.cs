
using System.Collections.Generic;
using System.Threading.Tasks;
using TimeMirror.Core.Enums;
using TimeMirror.Core.Models;

namespace TimeMirror.Core.Interfaces.Services
{
    public interface IPermissionService
    {
        // Retrieves the permissions granted for a user
        Task<List<UserPermission>> GetPermissionsAsync(int userId);

        // Updates a user's permission
        Task UpdatePermissionAsync(
            int userId, PermissionType type, bool isGranted);

        // Checks if a permission is granted
        Task<bool> IsPermissionGrantedAsync(
            int userId, PermissionType type);
    }
}

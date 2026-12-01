using System;
using TimeMirror.Core.Enums;

namespace TimeMirror.Core.Validators
{
    public class PermissionValidator
    {
        // Validates the user ID and permission type before modification.
        public bool IsValid(int userId, PermissionType type)
        {
            return userId > 0 && Enum.IsDefined(typeof(PermissionType), type);
        }
    }
}
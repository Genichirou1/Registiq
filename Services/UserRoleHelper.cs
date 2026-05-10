using System;
using System.Collections.Generic;
using System.Linq;
using Registiq.Entities;

namespace Registiq.Services
{
    public static class UserRoleHelper
    {
        public const string Owner = "Owner";
        public const string Administrator = "Administrator";
        public const string Operator = "Operator";

        private static readonly string[] OrderedRoles =
        {
            Owner,
            Administrator,
            Operator
        };

        public static IReadOnlyList<string> AllRoles => OrderedRoles;

        public static string NormalizeRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return Operator;
            }

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                return Owner;
            }

            return OrderedRoles.FirstOrDefault(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase))
                ?? Operator;
        }

        public static string GetDisplayName(string? role)
        {
            return NormalizeRole(role) switch
            {
                Owner => "Owner",
                Administrator => "Administrator",
                _ => "Operator"
            };
        }

        public static bool CanManageUsers(User? user)
        {
            if (user == null)
            {
                return false;
            }

            var role = NormalizeRole(user.Role);
            return role == Owner || role == Administrator;
        }

        public static bool CanAssignRole(User? actingUser, string targetRole)
        {
            if (actingUser == null)
            {
                return false;
            }

            var actingRole = NormalizeRole(actingUser.Role);
            var normalizedTargetRole = NormalizeRole(targetRole);

            return actingRole switch
            {
                Owner => true,
                Administrator => normalizedTargetRole != Owner,
                _ => false
            };
        }

        public static bool CanEditUser(User? actingUser, User? targetUser, string newRole)
        {
            if (actingUser == null || targetUser == null)
            {
                return false;
            }

            if (!CanManageUsers(actingUser) || !CanAssignRole(actingUser, newRole))
            {
                return false;
            }

            var actingRole = NormalizeRole(actingUser.Role);
            var targetRole = NormalizeRole(targetUser.Role);

            if (actingRole == Owner)
            {
                return true;
            }

            return targetRole != Owner;
        }

        public static bool CanDeleteUser(User? actingUser, User? targetUser)
        {
            if (actingUser == null || targetUser == null)
            {
                return false;
            }

            if (!CanManageUsers(actingUser) || actingUser.UserId == targetUser.UserId)
            {
                return false;
            }

            var actingRole = NormalizeRole(actingUser.Role);
            var targetRole = NormalizeRole(targetUser.Role);

            if (actingRole == Owner)
            {
                return true;
            }

            return targetRole != Owner;
        }

        public static bool CanModifyAssets(User? user)
        {
            if (user == null)
            {
                return false;
            }

            var role = NormalizeRole(user.Role);
            return role == Owner || role == Administrator;
        }
    }
}

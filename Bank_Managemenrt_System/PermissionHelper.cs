using System;
using System.Collections.Generic;
using System.Linq;

namespace Bank_Managemenrt_System
{
    public class UserPermissionSet
    {
        public bool Finance { get; set; }
        public bool Loans { get; set; }
        public bool Deposits { get; set; }
        public bool Withdrawals { get; set; }
        public bool Transfers { get; set; }
        public bool Reports { get; set; }
        public bool UserManagement { get; set; }

        public static UserPermissionSet AdminAll()
        {
            return new UserPermissionSet
            {
                Finance = true,
                Loans = true,
                Deposits = true,
                Withdrawals = true,
                Transfers = true,
                Reports = true,
                UserManagement = true
            };
        }

        public static UserPermissionSet EmployeeDefaults()
        {
            return new UserPermissionSet
            {
                Deposits = true,
                Withdrawals = true,
                Transfers = true,
                Reports = true
            };
        }

        public static UserPermissionSet ClientDefaults()
        {
            return new UserPermissionSet
            {
                Deposits = true,
                Withdrawals = true,
                Transfers = true
            };
        }

        public bool HasFinance => Finance;
        public bool HasLoans => Loans;
        public bool HasDeposits => Deposits;
        public bool HasWithdrawals => Withdrawals;
        public bool HasTransfers => Transfers;
        public bool HasReports => Reports;
        public bool HasUserManagement => UserManagement;

        public string ToSummary()
        {
            var items = new List<string>();
            if (Finance) items.Add("Finance");
            if (Loans) items.Add("Loans");
            if (Deposits) items.Add("Deposits");
            if (Withdrawals) items.Add("Withdrawals");
            if (Transfers) items.Add("Transfers");
            if (Reports) items.Add("Reports");
            if (UserManagement) items.Add("User Mgmt");
            return items.Count > 0 ? string.Join(", ", items) : "None";
        }

        public static UserPermissionSet FromRow(System.Data.DataRow row)
        {
            if (row == null) return new UserPermissionSet();
            return new UserPermissionSet
            {
                Finance = ToBool(row, "Finance"),
                Loans = ToBool(row, "Loans"),
                Deposits = ToBool(row, "Deposits"),
                Withdrawals = ToBool(row, "Withdrawals"),
                Transfers = ToBool(row, "Transfers"),
                Reports = ToBool(row, "Reports"),
                UserManagement = ToBool(row, "UserManagement")
            };
        }

        private static bool ToBool(System.Data.DataRow row, string column)
        {
            return row.Table.Columns.Contains(column) &&
                   row[column] != DBNull.Value &&
                   Convert.ToBoolean(row[column]);
        }
    }

    public static class PermissionHelper
    {
        public static bool CanAccess(string permissionKey)
        {
            var p = Session.Permissions ?? new UserPermissionSet();
            switch (permissionKey)
            {
                case "Finance": return p.Finance;
                case "Loans": return p.Loans;
                case "Deposits": return p.Deposits;
                case "Withdrawals": return p.Withdrawals;
                case "Transfers": return p.Transfers;
                case "Reports": return p.Reports;
                case "UserManagement": return p.UserManagement;
                default: return false;
            }
        }

        public static bool IsAdminRole()
        {
            var role = Session.Role ?? "";
            return role.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                || role.Equals("Administrator", StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanAccessAdminView(string viewName)
        {
            switch (viewName)
            {
                case "All Users": return CanAccess("UserManagement");
                case "Finance": return IsAdminRole();
                case "Accounts":
                case "Transactions":
                case "Cards":
                case "Dashboard": return CanAccess("Finance") || IsAdminRole() || CanAccess("Deposits") || CanAccess("Reports");
                case "Loans": return CanAccess("Loans");
                case "Reports":
                case "Audit Logs":
                case "Notifications": return CanAccess("Reports");
                case "Settings":
                case "System": return true;
                default: return false;
            }
        }
    }
}

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class AccountTypeHelper
    {
        public const string Savings = "Savings";
        public const string Current = "Current";

        public static readonly string[] Options = { Savings, Current };

        public static string Normalize(string accountType)
        {
            if (string.IsNullOrWhiteSpace(accountType))
                return Savings;

            var value = accountType.Trim();
            if (value.Equals(Current, StringComparison.OrdinalIgnoreCase))
                return Current;
            if (value.Equals(Savings, StringComparison.OrdinalIgnoreCase) ||
                value.Equals("Saving", StringComparison.OrdinalIgnoreCase))
                return Savings;

            return Savings;
        }

        public static string GetSummaryTypeLabel(string accountType)
        {
            return Normalize(accountType) == Current ? "current" : "saving";
        }

        public static string GetBalanceCardLabel(string accountType)
        {
            return Normalize(accountType) == Current ? "Current Balance" : "Available Balance";
        }

        public static Color GetForeColor(string accountType)
        {
            return Normalize(accountType) == Current ? Theme.Primary : Theme.AccentGreen;
        }

        public static Color GetBackColor(string accountType)
        {
            return Normalize(accountType) == Current
                ? Color.FromArgb(230, 240, 255)
                : Color.FromArgb(220, 252, 231);
        }

        public static void StyleCell(DataGridViewCellStyle style, string accountType)
        {
            if (style == null) return;
            style.ForeColor = GetForeColor(accountType);
            style.BackColor = GetBackColor(accountType);
            style.Font = Theme.FontBodyBold;
        }

        public static bool IsAccountTypeColumn(DataGridView grid, DataGridViewColumn column)
        {
            if (column == null) return false;

            var header = column.HeaderText ?? string.Empty;
            if (header.Equals("Account Type", StringComparison.OrdinalIgnoreCase))
                return true;

            if (!header.Equals("Type", StringComparison.OrdinalIgnoreCase))
                return false;

            return grid?.Columns.Cast<DataGridViewColumn>().Any(c =>
                       (c.HeaderText ?? "").Equals("Account Number", StringComparison.OrdinalIgnoreCase) ||
                       (c.HeaderText ?? "").Equals("Balance", StringComparison.OrdinalIgnoreCase)) == true;
        }

        public static void AttachFormatting(DataGridView grid)
        {
            if (grid == null) return;
            grid.CellFormatting -= Grid_CellFormatting;
            grid.CellFormatting += Grid_CellFormatting;
        }

        private static void Grid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var grid = (DataGridView)sender;
            var column = grid.Columns[e.ColumnIndex];
            if (!IsAccountTypeColumn(grid, column)) return;

            var normalized = Normalize(e.Value?.ToString());
            e.Value = normalized;
            e.FormattingApplied = true;
            StyleCell(e.CellStyle, normalized);
        }
    }
}

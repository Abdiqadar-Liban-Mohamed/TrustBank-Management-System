using System;
using System.Drawing;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class ListSearchHelper
    {
        public const string DefaultPlaceholder = "Search here...";

        public static bool IsActiveSearch(string text, string placeholder = DefaultPlaceholder)
        {
            var term = text?.Trim();
            return !string.IsNullOrEmpty(term)
                && !string.Equals(term, placeholder, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetTerm(TextBox textBox, string placeholder = DefaultPlaceholder)
        {
            if (textBox == null) return null;
            var term = textBox.Text?.Trim();
            if (string.IsNullOrEmpty(term) || string.Equals(term, placeholder, StringComparison.OrdinalIgnoreCase))
                return null;
            return term;
        }

        public static string FormatNotFoundMessage(string term)
        {
            term = term?.Trim() ?? "";
            return $"\"{term}\" Not found in the list";
        }

        public static Label CreateEmptyOverlay(Panel gridBody, string defaultMessage = "No records to display.")
        {
            var label = new Label
            {
                Text = defaultMessage,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = UiHelper.BodyFont(10F),
                ForeColor = Theme.TextMuted,
                Visible = false,
                BackColor = Color.White
            };
            gridBody.Controls.Add(label);
            label.BringToFront();
            return label;
        }

        public static void ApplyResult(DataGridView grid, Label emptyLabel, int matchCount, string searchTerm)
        {
            if (grid == null) return;

            var hasSearch = !string.IsNullOrWhiteSpace(searchTerm);
            var showEmpty = matchCount == 0;

            grid.Visible = !showEmpty;
            if (emptyLabel != null)
            {
                emptyLabel.Text = hasSearch
                    ? FormatNotFoundMessage(searchTerm)
                    : "No records to display.";
                emptyLabel.Visible = showEmpty;
                if (showEmpty) emptyLabel.BringToFront();
            }
        }

        public static void WireLiveSearch(TextBox textBox, string placeholder, Action onSearch)
        {
            if (textBox == null || onSearch == null) return;

            textBox.TextChanged += (s, e) =>
            {
                if (textBox.Focused || IsActiveSearch(textBox.Text, placeholder))
                    onSearch();
            };
        }

        public static void WirePlaceholder(TextBox textBox, string placeholder)
        {
            if (textBox == null) return;

            textBox.GotFocus += (s, e) =>
            {
                if (string.Equals(textBox.Text, placeholder, StringComparison.OrdinalIgnoreCase))
                {
                    textBox.Text = "";
                    textBox.ForeColor = Theme.TextDark;
                }
            };
            textBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    textBox.Text = placeholder;
                    textBox.ForeColor = Theme.TextMuted;
                }
            };
        }
    }
}

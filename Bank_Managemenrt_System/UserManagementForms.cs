using System;
using System.Drawing;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class UserManagementForms
    {
        public static bool ShowUserEditor(IWin32Window owner, bool isEdit, string username, string fullName, string role, out string outUsername, out string outFullName, out string outRole, out string outPassword)
        {
            outUsername = username;
            outFullName = fullName;
            outRole = role;
            outPassword = null;

            using (var form = new Form())
            {
                form.Text = isEdit ? "Edit User" : "Create User";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(440, isEdit ? 300 : 340);
                form.MaximizeBox = false;
                form.MinimizeBox = false;

                int y = 12;
                AddLabel(form, "Full Name", 12, y);
                var txtName = new TextBox { Bounds = new Rectangle(12, y + 18, 400, 24), Text = fullName ?? "" };
                form.Controls.Add(txtName);
                y += 52;

                AddLabel(form, "Username", 12, y);
                var txtUser = new TextBox { Bounds = new Rectangle(12, y + 18, 400, 24), Text = username ?? "", ReadOnly = isEdit, BackColor = isEdit ? Color.FromArgb(249, 250, 252) : SystemColors.Window };
                form.Controls.Add(txtUser);
                y += 52;

                AddLabel(form, "Role", 12, y);
                var cmbRole = new ComboBox { Bounds = new Rectangle(12, y + 18, 400, 24), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbRole.Items.AddRange(new object[] { "Admin", "Employee", "Client" });
                var selectedRole = string.IsNullOrWhiteSpace(role) ? "Employee" : role;
                if (selectedRole.Equals("Admin", StringComparison.OrdinalIgnoreCase) || selectedRole.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
                    cmbRole.SelectedItem = "Admin";
                else if (selectedRole.Equals("Client", StringComparison.OrdinalIgnoreCase))
                    cmbRole.SelectedItem = "Client";
                else
                    cmbRole.SelectedItem = "Employee";
                form.Controls.Add(cmbRole);
                y += 52;

                TextBox txtPass = null;
                if (!isEdit)
                {
                    AddLabel(form, "Password", 12, y);
                    var passPanel = PasswordFieldHelper.CreatePasswordContainer(12, y + 18, 400, 24);
                    form.Controls.Add(passPanel);
                    txtPass = PasswordFieldHelper.GetPasswordBox(passPanel);
                    y += 52;
                }

                var btnOk = new Button { Text = "Save", DialogResult = DialogResult.OK, Bounds = new Rectangle(240, y + 8, 80, 30) };
                var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(332, y + 8, 80, 30) };
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;

                if (form.ShowDialog(owner) != DialogResult.OK)
                    return false;

                outUsername = txtUser.Text.Trim();
                outFullName = txtName.Text.Trim();
                outRole = cmbRole.SelectedItem?.ToString();
                outPassword = txtPass?.Text;
                return true;
            }
        }

        public static bool ShowPermissionsEditor(IWin32Window owner, string username, UserPermissionSet permissions, out UserPermissionSet updated)
        {
            updated = permissions ?? new UserPermissionSet();
            using (var form = new Form())
            {
                form.Text = $"Permissions — {username}";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(360, 320);
                form.MaximizeBox = false;
                form.MinimizeBox = false;

                var checks = new[]
                {
                    CreateCheck(form, "Finance", 20, permissions.Finance),
                    CreateCheck(form, "Loans", 50, permissions.Loans),
                    CreateCheck(form, "Deposits", 80, permissions.Deposits),
                    CreateCheck(form, "Withdrawals", 110, permissions.Withdrawals),
                    CreateCheck(form, "Transfers", 140, permissions.Transfers),
                    CreateCheck(form, "Reports", 170, permissions.Reports),
                    CreateCheck(form, "User Management", 200, permissions.UserManagement)
                };

                var btnOk = new Button { Text = "Save", DialogResult = DialogResult.OK, Bounds = new Rectangle(160, 250, 80, 30) };
                var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(252, 250, 80, 30) };
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);

                if (form.ShowDialog(owner) != DialogResult.OK)
                    return false;

                updated = new UserPermissionSet
                {
                    Finance = checks[0].Checked,
                    Loans = checks[1].Checked,
                    Deposits = checks[2].Checked,
                    Withdrawals = checks[3].Checked,
                    Transfers = checks[4].Checked,
                    Reports = checks[5].Checked,
                    UserManagement = checks[6].Checked
                };
                return true;
            }
        }

        public static bool ShowAdminPasswordReset(IWin32Window owner, string username, string role, out string currentPassword, out string newPassword)
        {
            currentPassword = null;
            newPassword = null;
            var roleLabel = string.IsNullOrWhiteSpace(role) ? "" : $" ({role})";

            if (!InputDialog.Show($"Change Password — {username}{roleLabel}", new[]
            {
                "Current Password",
                "New Password",
                "Confirm New Password"
            }, out var values, maskPasswords: true, owner: owner))
                return false;

            currentPassword = values[0]?.Trim();
            newPassword = values[1]?.Trim();
            var confirm = values[2]?.Trim();

            if (string.IsNullOrEmpty(currentPassword))
            {
                MessageBox.Show(owner, "Please enter the user's current password.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!TryValidateNewPassword(owner, newPassword, confirm, out var trimmedNew))
                return false;

            newPassword = trimmedNew;
            return true;
        }

        public static bool ShowAdminChangeStaffPassword(IWin32Window owner, out string username, out string currentPassword, out string newPassword)
        {
            username = null;
            currentPassword = null;
            newPassword = null;

            var options = DataAccess.GetStaffPasswordChangeOptions(Session.Username);
            if (options.Length == 0)
            {
                MessageBox.Show(owner, "No client or employee accounts are available to update.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            using (var form = new Form())
            {
                form.Text = "Change Client / Employee Password";
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(440, 300);
                form.MaximizeBox = false;
                form.MinimizeBox = false;

                AddLabel(form, "Select User (Client or Employee)", 12, 8);
                var cmbUser = new ComboBox
                {
                    Bounds = new Rectangle(12, 28, 400, 24),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cmbUser.Items.AddRange(options);
                cmbUser.SelectedIndex = 0;
                form.Controls.Add(cmbUser);

                AddLabel(form, "Current Password", 12, 60);
                var currentPassPanel = PasswordFieldHelper.CreatePasswordContainer(12, 80, 400, 24);
                form.Controls.Add(currentPassPanel);
                var txtCurrent = PasswordFieldHelper.GetPasswordBox(currentPassPanel);

                AddLabel(form, "New Password", 12, 112);
                var newPassPanel = PasswordFieldHelper.CreatePasswordContainer(12, 132, 400, 24);
                form.Controls.Add(newPassPanel);
                var txtNew = PasswordFieldHelper.GetPasswordBox(newPassPanel);

                AddLabel(form, "Confirm New Password", 12, 164);
                var confirmPassPanel = PasswordFieldHelper.CreatePasswordContainer(12, 184, 400, 24);
                form.Controls.Add(confirmPassPanel);
                var txtConfirm = PasswordFieldHelper.GetPasswordBox(confirmPassPanel);

                string capturedUsername = null;
                string capturedCurrent = null;
                string capturedPassword = null;

                var btnOk = new Button { Text = "Save", Bounds = new Rectangle(240, 228, 80, 30) };
                var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(332, 228, 80, 30) };
                btnOk.Click += (s, e) =>
                {
                    if (!DataAccess.TryParseStaffPasswordOption(cmbUser.SelectedItem?.ToString(), out var parsedUsername, out _, out _))
                    {
                        MessageBox.Show(owner, "Please select a valid user.", "Change Password",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    capturedCurrent = txtCurrent.Text?.Trim();
                    if (string.IsNullOrEmpty(capturedCurrent))
                    {
                        MessageBox.Show(owner, "Please enter the user's current password.", "Change Password",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (!TryValidateNewPassword(owner, txtNew.Text, txtConfirm.Text, out var trimmed))
                        return;

                    capturedUsername = parsedUsername;
                    capturedPassword = trimmed;
                    form.DialogResult = DialogResult.OK;
                };
                form.Controls.Add(btnOk);
                form.Controls.Add(btnCancel);
                form.AcceptButton = btnOk;
                form.CancelButton = btnCancel;

                if (form.ShowDialog(owner) != DialogResult.OK)
                    return false;

                username = capturedUsername;
                currentPassword = capturedCurrent;
                newPassword = capturedPassword;
                return !string.IsNullOrEmpty(username)
                    && !string.IsNullOrEmpty(currentPassword)
                    && !string.IsNullOrEmpty(newPassword);
            }
        }

        public static bool ShowChangeOwnPassword(IWin32Window owner, out string currentPassword, out string newPassword)
        {
            currentPassword = null;
            newPassword = null;
            if (!InputDialog.Show("Change Password", new[]
            {
                "Current Password",
                "New Password",
                "Confirm New Password"
            }, out var values, maskPasswords: true, owner: owner))
                return false;

            currentPassword = values[0]?.Trim();
            newPassword = values[1]?.Trim();
            var confirm = values[2]?.Trim();
            if (newPassword != confirm)
            {
                MessageBox.Show(owner, "New password and confirmation do not match.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        public static void ShowUserDetails(IWin32Window owner, string username)
        {
            var user = DataAccess.GetUserByUsername(username);
            if (user == null)
            {
                MessageBox.Show(owner, "User not found.", "View User", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var perms = DataAccess.GetUserPermissions(username);
            var disabled = DataAccess.IsUserDisabled(username);
            MessageBox.Show(owner,
                $"Username:    {user["UserName"]}\n" +
                $"Full Name:   {user["FullName"]}\n" +
                $"Role:        {user["Role"]}\n" +
                $"Status:      {(disabled ? "Disabled" : "Active")}\n" +
                $"Created:     {Convert.ToDateTime(user["CreatedAt"]):yyyy-MM-dd HH:mm}\n\n" +
                $"Permissions: {perms.ToSummary()}",
                "User Details",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private static void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(x, y), Font = UiHelper.BodyFont(9F, FontStyle.Bold), ForeColor = Theme.TextMuted });
        }

        private static bool TryValidateNewPassword(IWin32Window owner, string password, string confirm, out string trimmedPassword)
        {
            trimmedPassword = password?.Trim();
            var trimmedConfirm = confirm?.Trim();

            if (string.IsNullOrEmpty(trimmedPassword))
            {
                MessageBox.Show(owner, "Please enter a new password.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (trimmedPassword.Length < 6)
            {
                MessageBox.Show(owner, "Password must be at least 6 characters.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (trimmedPassword != trimmedConfirm)
            {
                MessageBox.Show(owner, "Passwords do not match.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private static CheckBox CreateCheck(Form form, string text, int y, bool value)
        {
            var chk = new CheckBox { Text = text, Location = new Point(20, y), AutoSize = true, Checked = value, Font = UiHelper.BodyFont(10F) };
            form.Controls.Add(chk);
            return chk;
        }
    }
}

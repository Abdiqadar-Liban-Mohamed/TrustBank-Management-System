using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class InputDialog
    {
        public static string Show(string prompt, string title = "Input", string defaultValue = "")
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = FormStartPosition.CenterParent;
                form.ClientSize = new Size(420, 130);
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;

                var label = new Label()
                {
                    AutoSize = false,
                    Text = prompt,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(10, 10, 400, 25)
                };

                var textBox = new TextBox()
                {
                    Bounds = new Rectangle(10, 40, 400, 25),
                    Text = defaultValue
                };

                var buttonOk = new Button()
                {
                    Text = "OK",
                    DialogResult = DialogResult.OK,
                    Bounds = new Rectangle(230, 80, 80, 30)
                };

                var buttonCancel = new Button()
                {
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel,
                    Bounds = new Rectangle(320, 80, 80, 30)
                };

                form.Controls.Add(label);
                form.Controls.Add(textBox);
                form.Controls.Add(buttonOk);
                form.Controls.Add(buttonCancel);
                form.AcceptButton = buttonOk;
                form.CancelButton = buttonCancel;

                return form.ShowDialog() == DialogResult.OK ? textBox.Text : null;
            }
        }

        public static bool Show(
            string title,
            string[] fieldLabels,
            out string[] values,
            bool maskPasswords = false,
            string[] defaultValues = null,
            int[] readOnlyIndexes = null,
            int[] comboBoxIndexes = null,
            string[][] comboOptions = null,
            IWin32Window owner = null)
        {
            values = null;
            if (fieldLabels == null || fieldLabels.Length == 0)
                return false;

            using (var form = new Form())
            {
                form.Text = title;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;

                const int rowHeight = 52;
                var valueControls = new Control[fieldLabels.Length];
                for (int index = 0; index < fieldLabels.Length; index++)
                {
                    var labelText = fieldLabels[index];
                    var isReadOnly = readOnlyIndexes != null && readOnlyIndexes.Contains(index);
                    var isCombo = comboBoxIndexes != null && comboBoxIndexes.Contains(index);

                    var label = new Label()
                    {
                        AutoSize = true,
                        Text = labelText,
                        Location = new Point(10, 8 + index * rowHeight),
                        MaximumSize = new Size(400, 0)
                    };
                    form.Controls.Add(label);

                    var defaultValue = defaultValues != null && index < defaultValues.Length
                        ? defaultValues[index] ?? ""
                        : "";

                    var isPassword = maskPasswords
                        || PasswordFieldHelper.IsPasswordLabel(labelText);

                    if (isCombo)
                    {
                        var combo = new ComboBox()
                        {
                            Bounds = new Rectangle(10, 28 + index * rowHeight, 400, 24),
                            DropDownStyle = ComboBoxStyle.DropDownList,
                            IntegralHeight = false,
                            MaxDropDownItems = 12
                        };
                        string[] items = comboOptions != null && index < comboOptions.Length && comboOptions[index]?.Length > 0
                            ? comboOptions[index]
                            : AccountTypeHelper.Options;
                        combo.Items.AddRange(items);

                        var defaultItem = defaultValue;
                        if (!string.IsNullOrWhiteSpace(defaultItem))
                        {
                            foreach (var item in items)
                            {
                                if (item.Equals(defaultItem, StringComparison.OrdinalIgnoreCase))
                                {
                                    combo.SelectedItem = item;
                                    break;
                                }
                            }
                        }
                        if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
                            combo.SelectedIndex = 0;
                        if (combo.Items.Count > 0)
                        {
                            int maxWidth = combo.Width;
                            using (var g = combo.CreateGraphics())
                            {
                                foreach (var item in combo.Items)
                                {
                                    var text = item?.ToString() ?? "";
                                    maxWidth = Math.Max(maxWidth, (int)g.MeasureString(text, combo.Font).Width + 28);
                                }
                            }
                            combo.DropDownWidth = Math.Min(520, maxWidth);
                        }
                        valueControls[index] = combo;
                    }
                    else if (isPassword)
                    {
                        var passPanel = PasswordFieldHelper.CreatePasswordContainer(
                            10, 28 + index * rowHeight, 400, 22, defaultValue, isReadOnly);
                        valueControls[index] = passPanel;
                    }
                    else
                    {
                        var textBox = new TextBox()
                        {
                            Bounds = new Rectangle(10, 28 + index * rowHeight, 400, 22),
                            ReadOnly = isReadOnly,
                            BackColor = isReadOnly ? Color.FromArgb(249, 250, 252) : SystemColors.Window,
                            Text = defaultValue
                        };
                        valueControls[index] = textBox;
                    }

                    form.Controls.Add(valueControls[index]);
                }

                var buttonOk = new Button()
                {
                    Text = "OK",
                    DialogResult = DialogResult.OK,
                    Bounds = new Rectangle(230, 24 + fieldLabels.Length * rowHeight, 80, 30)
                };
                var buttonCancel = new Button()
                {
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel,
                    Bounds = new Rectangle(320, 24 + fieldLabels.Length * rowHeight, 80, 30)
                };

                form.ClientSize = new Size(430, 80 + fieldLabels.Length * rowHeight);
                form.Controls.Add(buttonOk);
                form.Controls.Add(buttonCancel);
                form.AcceptButton = buttonOk;
                form.CancelButton = buttonCancel;

                form.Shown += (s, e) =>
                {
                    for (int i = 0; i < valueControls.Length; i++)
                    {
                        var passwordBox = PasswordFieldHelper.GetPasswordBox(valueControls[i]);
                        if (passwordBox != null && !passwordBox.ReadOnly)
                        {
                            passwordBox.Focus();
                            return;
                        }
                        if (valueControls[i] is TextBox tb && !tb.ReadOnly)
                        {
                            tb.Focus();
                            return;
                        }
                    }
                };

                if (form.ShowDialog(owner) != DialogResult.OK)
                    return false;

                values = valueControls.Select(ctrl =>
                {
                    if (ctrl is ComboBox combo)
                        return combo.SelectedItem?.ToString() ?? string.Empty;
                    var passwordBox = PasswordFieldHelper.GetPasswordBox(ctrl);
                    if (passwordBox != null)
                        return passwordBox.Text;
                    return ((TextBox)ctrl).Text;
                }).ToArray();
                return true;
            }
        }
    }
}

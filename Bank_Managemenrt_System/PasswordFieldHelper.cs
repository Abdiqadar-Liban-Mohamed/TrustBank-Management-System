using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class PasswordFieldHelper
    {
        public const int ToggleWidth = 34;
        private const int IconSize = 18;

        private static readonly Image EyeOpenIcon = CreateEyeIcon(slashed: false);
        private static readonly Image EyeSlashIcon = CreateEyeIcon(slashed: true);

        public static bool IsPasswordLabel(string label)
        {
            return !string.IsNullOrWhiteSpace(label)
                && label.IndexOf("password", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static Image GetToggleIcon(bool passwordMasked)
        {
            return passwordMasked ? EyeOpenIcon : EyeSlashIcon;
        }

        public static void SetToggleIcon(Button button, bool passwordMasked)
        {
            if (button == null) return;
            button.Image = GetToggleIcon(passwordMasked);
        }

        public static Panel CreatePasswordContainer(int x, int y, int width, int height, string text = "", bool readOnly = false)
        {
            var panel = new Panel
            {
                Bounds = new Rectangle(x, y, width, height),
                BackColor = Color.Transparent
            };

            var textBox = new TextBox
            {
                Bounds = new Rectangle(0, 0, width - ToggleWidth, height),
                UseSystemPasswordChar = true,
                ReadOnly = readOnly,
                Text = text ?? "",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            if (readOnly)
                textBox.BackColor = Color.FromArgb(249, 250, 252);

            var toggle = CreateToggleButton(textBox);
            toggle.Bounds = new Rectangle(width - ToggleWidth, 0, ToggleWidth, height);
            toggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            panel.Controls.Add(textBox);
            panel.Controls.Add(toggle);
            panel.Tag = textBox;
            return panel;
        }

        public static void AttachToggle(TextBox passwordBox, Control parent)
        {
            if (passwordBox == null || parent == null) return;

            passwordBox.UseSystemPasswordChar = true;
            if (passwordBox.Width > ToggleWidth + 40)
                passwordBox.Width -= ToggleWidth;

            var toggle = CreateToggleButton(passwordBox);
            parent.Controls.Add(toggle);
            toggle.BringToFront();

            void LayoutToggle()
            {
                toggle.SetBounds(passwordBox.Right + 2, passwordBox.Top, ToggleWidth - 2, passwordBox.Height);
            }

            passwordBox.LocationChanged += (s, e) => LayoutToggle();
            passwordBox.SizeChanged += (s, e) => LayoutToggle();
            LayoutToggle();
        }

        public static TextBox GetPasswordBox(Control control)
        {
            if (control is TextBox tb)
                return tb;
            return control?.Tag as TextBox;
        }

        public static Button CreateToggleButton(TextBox textBox)
        {
            var btn = new Button
            {
                Text = string.Empty,
                Image = GetToggleIcon(textBox.UseSystemPasswordChar),
                ImageAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 244, 255);
            btn.Click += (s, e) =>
            {
                textBox.UseSystemPasswordChar = !textBox.UseSystemPasswordChar;
                SetToggleIcon(btn, textBox.UseSystemPasswordChar);
            };
            return btn;
        }

        private static Bitmap CreateEyeIcon(bool slashed)
        {
            var bmp = new Bitmap(IconSize, IconSize);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                var ink = Color.FromArgb(45, 45, 45);
                using (var pen = new Pen(ink, 1.6f))
                using (var brush = new SolidBrush(ink))
                {
                    g.DrawEllipse(pen, 1, 5, IconSize - 2, IconSize - 10);
                    g.FillEllipse(brush, IconSize / 2 - 2, IconSize / 2 - 1, 4, 4);

                    if (slashed)
                        g.DrawLine(pen, 3, 3, IconSize - 3, IconSize - 3);
                }
            }
            return bmp;
        }
    }
}

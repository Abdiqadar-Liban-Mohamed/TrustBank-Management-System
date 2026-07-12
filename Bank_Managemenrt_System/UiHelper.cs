using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace Bank_Managemenrt_System
{
    public static class UiHelper
    {
        public static Font BodyFont(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static void StyleButton(Button button, Color backColor, Color foreColor)
        {
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
        }

        public static void StylePanel(Panel panel, Color backColor)
        {
            panel.BackColor = backColor;
        }

        public static void StyleDataGrid(DataGridView grid)
        {
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = Color.White;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(7, 27, 77);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowTemplate.Height = 30;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(22, 163, 74);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.RowsDefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
        }

        public static void StyleTextbox(TextBox textBox)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.BackColor = Color.FromArgb(249, 250, 252);
            textBox.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            textBox.Height = 48;
        }

        public static void StyleComboBox(ComboBox comboBox)
        {
            comboBox.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            comboBox.FlatStyle = FlatStyle.Flat;
            comboBox.Height = 48;
            comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        }

        public static void DrawImageCover(Graphics graphics, Image image, Rectangle bounds)
        {
            if (graphics == null || image == null || bounds.Width <= 0 || bounds.Height <= 0)
                return;

            float scale = Math.Max(
                bounds.Width / (float)image.Width,
                bounds.Height / (float)image.Height);

            int drawW = (int)Math.Ceiling(image.Width * scale);
            int drawH = (int)Math.Ceiling(image.Height * scale);
            int x = bounds.X + (bounds.Width - drawW) / 2;
            int y = bounds.Y + (bounds.Height - drawH) / 2;

            var state = graphics.Save();
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.SetClip(bounds);
            graphics.DrawImage(image, x, y, drawW, drawH);
            graphics.Restore(state);
        }

        public static void EnableDoubleBuffer(Control control)
        {
            if (control == null) return;
            typeof(Control).InvokeMember(
                "DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null,
                control,
                new object[] { true });
        }

        // Create rounded region for a control
        public static void ApplyRoundedRegion(Control ctl, int radius)
        {
            try
            {
                // If control has not been sized yet (zero width/height) skip applying region
                if (ctl == null || ctl.Width <= 0 || ctl.Height <= 0) return;

                var r = new Rectangle(0, 0, ctl.Width, ctl.Height);
                using (var gp = RoundedRect(r, radius))
                {
                    ctl.Region = new Region(gp);
                }
            }
            catch { }
        }

        // Draw a rounded rectangle GraphicsPath
        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.StartFigure();
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Simple shadow: create a semi-transparent panel behind the control
        public static void AddDropShadow(Control ctrl, int offsetX = 4, int offsetY = 6, int alpha = 50)
        {
            try
            {
                if (ctrl.Parent == null) return;
                var shadow = new Panel();
                shadow.BackColor = Color.FromArgb(alpha, 0, 0, 0);
                shadow.Bounds = new Rectangle(ctrl.Left + offsetX, ctrl.Top + offsetY, ctrl.Width, ctrl.Height);
                shadow.SendToBack();
                ctrl.Parent.Controls.Add(shadow);
                shadow.BringToFront();
                // keep shadow behind control
                shadow.SendToBack();
                ctrl.BringToFront();
            }
            catch { }
        }

        // Create a softer blurred shadow behind a control using a generated bitmap
        public static void AddSoftShadow(Control ctrl, int blur = 24, int offsetX = 6, int offsetY = 8, int baseAlpha = 80)
        {
            try
            {
                if (ctrl.Parent == null) return;
                // Simple subtle shadow implemented as a semi-transparent panel behind the control
                var shadow = new Panel();
                // ~10% opacity black
                shadow.BackColor = Color.FromArgb(25, 0, 0, 0);
                shadow.Size = new Size(ctrl.Width, ctrl.Height);
                shadow.Location = new Point(ctrl.Left + offsetX, ctrl.Top + offsetY);
                shadow.Enabled = false;
                // apply rounded region similar to control
                try { var gp = RoundedRect(new Rectangle(0, 0, shadow.Width, shadow.Height), Math.Max(4, shadow.Height/10)); shadow.Region = new Region(gp); }
                catch { }
                ctrl.Parent.Controls.Add(shadow);
                shadow.SendToBack();
                ctrl.BringToFront();
            }
            catch { }
        }
    }
}

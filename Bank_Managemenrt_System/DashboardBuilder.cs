using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class DashboardBuilder
    {
        public static Panel CreateSidebar(int width = 260)
        {
            var sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = width,
                BackColor = Theme.Navy,
                Padding = new Padding(12, 0, 12, 8)
            };
            sidebar.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using (var brush = new LinearGradientBrush(sidebar.ClientRectangle, Theme.Navy, Theme.NavyDark, 90f))
                    g.FillRectangle(brush, sidebar.ClientRectangle);
            };
            return sidebar;
        }

        public static Panel CreateBrandHeader(Panel sidebar, string subtitle)
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Theme.Navy, Padding = new Padding(6, 10, 6, 8) };
            var logo = new PictureBox
            {
                Size = new Size(40, 40),
                Location = new Point(6, 10),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Theme.Navy
            };
            AssetManager.SetPicture(logo, "logo.png");
            var title = new Label
            {
                Text = "TrustBank",
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(52, 12),
                BackColor = Theme.Navy
            };
            var sub = new Label
            {
                Text = subtitle.ToUpperInvariant(),
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(160, 180, 210),
                AutoSize = true,
                Location = new Point(54, 50),
                MaximumSize = new Size(200, 32),
                BackColor = Theme.Navy
            };
            header.Controls.Add(logo);
            header.Controls.Add(title);
            header.Controls.Add(sub);
            return header;
        }

        public static Button CreateNavButton(string text, bool active = false, Color? accent = null)
        {
            var btn = new Button
            {
                Text = "  " + text,
                Tag = text,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiHelper.BodyFont(10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = active ? Theme.Primary : Color.FromArgb(28, 58, 115),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 4),
                UseCompatibleTextRendering = true
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = active ? Theme.PrimaryLight : Color.FromArgb(40, 80, 150);
            if (accent.HasValue)
            {
                btn.BackColor = accent.Value;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(accent.Value);
            }
            return btn;
        }

        public static Button CreateLogoutButton()
        {
            var btn = CreateNavButton("Logout", accent: Theme.AccentRed);
            btn.Dock = DockStyle.Bottom;
            btn.Height = 48;
            btn.Tag = "Logout";
            return btn;
        }

        public static Panel CreateMainArea()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.PageBg,
                Padding = new Padding(24, 16, 24, 8)
            };
        }

        public static Panel CreateTopBar(string title, string subtitle, EventHandler onBack = null, EventHandler onForward = null)
        {
            var bar = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.Transparent };

            var navHost = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(0, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                BackColor = Color.Transparent,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            Button btnBack = null;
            Button btnForward = null;

            if (onBack != null)
            {
                btnBack = CreateBackButton(onBack);
                btnBack.Margin = new Padding(0, 0, 8, 0);
                navHost.Controls.Add(btnBack);
            }

            if (onForward != null)
            {
                btnForward = CreateForwardButton(onForward);
                btnForward.Margin = new Padding(0);
                navHost.Controls.Add(btnForward);
            }

            var lblTitle = new Label
            {
                Text = title,
                Font = Theme.FontHeading,
                ForeColor = Theme.TextDark,
                AutoSize = true,
                Location = new Point(0, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            var lblSub = new Label
            {
                Text = subtitle,
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(0, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            bar.Controls.Add(lblTitle);
            bar.Controls.Add(lblSub);
            bar.Controls.Add(navHost);
            navHost.BringToFront();

            void LayoutTopBar()
            {
                int navX = 0;
                if (btnBack != null)
                {
                    SizeNavButton(btnBack);
                    btnBack.Location = new Point(navX, 0);
                    navX = btnBack.Right + 8;
                }
                if (btnForward != null)
                {
                    SizeNavButton(btnForward);
                    btnForward.Location = new Point(navX, 0);
                    navX = btnForward.Right;
                }

                navHost.Width = Math.Max(navX, btnBack?.Width ?? btnForward?.Width ?? 0);
                navHost.Height = 36;

                int titleLeft = navHost.Right + 16;
                lblTitle.Location = new Point(titleLeft, 4);
                lblSub.Location = new Point(titleLeft, 36);
            }

            if (btnBack != null)
                btnBack.TextChanged += (s, e) => LayoutTopBar();
            if (btnForward != null)
                btnForward.TextChanged += (s, e) => LayoutTopBar();

            bar.Resize += (s, e) => LayoutTopBar();
            navHost.Layout += (s, e) => LayoutTopBar();
            LayoutTopBar();

            return bar;
        }

        private static void SizeNavButton(Button btn)
        {
            if (btn == null) return;
            var textSize = TextRenderer.MeasureText(btn.Text, btn.Font, new Size(int.MaxValue, 36),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            btn.Size = new Size(Math.Max(40, textSize.Width + 28), 36);
        }

        public static Button CreateBackButton(EventHandler onClick, bool forDarkBackground = false)
        {
            var btn = new Button
            {
                Text = "← Back",
                Size = new Size(118, 36),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            if (forDarkBackground)
            {
                btn.BackColor = Color.FromArgb(30, 60, 120);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(90, 130, 190);
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Theme.Primary;
                btn.FlatAppearance.BorderColor = Theme.Primary;
            }

            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = forDarkBackground
                ? Color.FromArgb(45, 80, 140)
                : Color.FromArgb(239, 246, 255);
            ApplyRounded(btn, 8);
            btn.Click += onClick;
            return btn;
        }

        public static Button CreateForwardButton(EventHandler onClick, bool forDarkBackground = false)
        {
            var btn = new Button
            {
                Text = "Forward →",
                Size = new Size(118, 36),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            if (forDarkBackground)
            {
                btn.BackColor = Color.FromArgb(30, 60, 120);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = Color.FromArgb(90, 130, 190);
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = Theme.Primary;
                btn.FlatAppearance.BorderColor = Theme.Primary;
            }

            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = forDarkBackground
                ? Color.FromArgb(45, 80, 140)
                : Color.FromArgb(239, 246, 255);
            ApplyRounded(btn, 8);
            btn.Click += onClick;
            return btn;
        }

        public static Panel CreateStatCard(string label, string value, Color valueColor, string icon = "", string subtitle = null)
        {
            var hasSubtitle = !string.IsNullOrEmpty(subtitle);
            var card = new Panel
            {
                BackColor = Theme.CardBg,
                Margin = new Padding(0, 0, 16, 0),
                Padding = new Padding(14, 12, 14, 10),
                MinimumSize = new Size(160, hasSubtitle ? 118 : 100)
            };
            ApplyRounded(card, 12);
            AddCardShadow(card);

            var baseBack = card.BackColor;
            var basePadding = card.Padding;
            card.MouseEnter += (s, e) =>
            {
                card.BackColor = Color.White;
                card.Padding = new Padding(basePadding.Left + 1, basePadding.Top + 1, basePadding.Right + 1, basePadding.Bottom + 1);
                card.Invalidate();
            };
            card.MouseLeave += (s, e) =>
            {
                card.BackColor = baseBack;
                card.Padding = basePadding;
                card.Invalidate();
            };

            var topRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.Transparent
            };
            var lblIcon = new Label
            {
                Text = icon,
                Dock = DockStyle.Left,
                Width = 34,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 15F),
                ForeColor = valueColor,
                BackColor = Color.Transparent
            };
            var lblLabel = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                Padding = new Padding(2, 0, 4, 0),
                BackColor = Color.Transparent,
                AutoEllipsis = false,
                UseMnemonic = false
            };
            topRow.Controls.Add(lblLabel);
            topRow.Controls.Add(lblIcon);

            var body = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(2, 2, 0, 0)
            };

            var lblValue = new Label
            {
                Text = value,
                AutoSize = true,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = hasSubtitle ? new Font("Segoe UI", 18F, FontStyle.Bold) : Theme.FontStat,
                ForeColor = valueColor,
                Padding = new Padding(0),
                BackColor = Color.Transparent,
                MaximumSize = new Size(400, 40)
            };
            if (hasSubtitle)
            {
                var lblSub = new Label
                {
                    Text = subtitle,
                    AutoSize = true,
                    Dock = DockStyle.Top,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = Theme.FontSmall,
                    ForeColor = Theme.TextMuted,
                    Padding = new Padding(0, 2, 0, 0),
                    BackColor = Color.Transparent
                };
                body.Controls.Add(lblSub);
            }

            body.Controls.Add(lblValue);

            card.Controls.Add(body);
            card.Controls.Add(topRow);
            card.Tag = lblValue;

            return card;
        }

        /// <summary>Smaller stat card for dense rows (e.g. Finance) while staying readable.</summary>
        public static Panel CreateCompactStatCard(string label, string value, Color valueColor, string icon = "", string subtitle = null)
        {
            var card = new Panel
            {
                BackColor = Theme.CardBg,
                Margin = new Padding(0, 0, 8, 0),
                Padding = new Padding(10, 6, 10, 6),
                MinimumSize = new Size(120, 72)
            };
            ApplyRounded(card, 10);
            AddCardShadow(card);

            var topRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 22,
                BackColor = Color.Transparent
            };
            var lblIcon = new Label
            {
                Text = icon,
                Dock = DockStyle.Left,
                Width = 24,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F),
                ForeColor = valueColor,
                BackColor = Color.Transparent
            };
            var lblLabel = new Label
            {
                Text = label,
                Dock = DockStyle.Fill,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiHelper.BodyFont(8.5F, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                AutoEllipsis = true
            };
            topRow.Controls.Add(lblLabel);
            topRow.Controls.Add(lblIcon);

            var lblValue = new Label
            {
                Text = value,
                Dock = DockStyle.Top,
                Height = 26,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = valueColor,
                BackColor = Color.Transparent,
                AutoEllipsis = true
            };

            var lblSub = new Label
            {
                Text = subtitle ?? "",
                Dock = DockStyle.Top,
                Height = 16,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiHelper.BodyFont(7.5F),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                Visible = !string.IsNullOrEmpty(subtitle)
            };

            card.Controls.Add(lblSub);
            card.Controls.Add(lblValue);
            card.Controls.Add(topRow);
            card.Tag = lblValue;
            return card;
        }

        public static Button CreateEmployeeNavButton(string text, Color? accent = null, bool filled = false)
        {
            string icon = "";
            switch (text)
            {
                case "New Customer":
                    icon = "👤";
                    break;
                case "Open Account":
                    icon = "🏦";
                    break;
                case "Deposit":
                    icon = "⬇";
                    break;
                case "Withdraw":
                    icon = "⬆";
                    break;
                case "Transfer Money":
                    icon = "⇄";
                    break;
                case "Customer Search":
                    icon = "🔎";
                    break;
                case "Individual Report":
                    icon = "📄";
                    break;
                case "Transaction History":
                    icon = "🧾";
                    break;
                case "Change Password":
                    icon = "🔒";
                    break;
            }

            var accentColor = accent ?? Theme.Primary;
            var useFill = filled || text == "New Customer";

            var btn = new Button
            {
                Text = string.IsNullOrEmpty(icon) ? ("  " + text) : (icon + "  " + text),
                Tag = text,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = UiHelper.BodyFont(9.8F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = useFill ? accentColor : Color.FromArgb(28, 58, 115),
                ForeColor = Color.White,
                UseCompatibleTextRendering = true,
                Margin = new Padding(0),
                Padding = new Padding(12, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = useFill ? 0 : 1;
            btn.FlatAppearance.BorderColor = useFill ? accentColor : Color.FromArgb(40, 80, 140);
            btn.FlatAppearance.MouseOverBackColor = useFill
                ? ControlPaint.Light(accentColor, 0.08f)
                : Color.FromArgb(40, 80, 150);

            ApplyRounded(btn, 10);
            return btn;
        }

        public static Panel CreateLogoutFooter(EventHandler onLogout)
        {
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = Theme.Navy, Padding = new Padding(0, 6, 0, 4) };
            var btn = CreateNavButton("Logout", accent: Theme.AccentRed);
            btn.Dock = DockStyle.Fill;
            btn.Height = 44;
            btn.Tag = "Logout";
            btn.Click += onLogout;
            ApplyRounded(btn, 10);
            footer.Controls.Add(btn);
            return footer;
        }

        public static void UpdateStatCard(Panel card, string value)
        {
            if (card?.Tag is Label lbl)
                lbl.Text = value;
        }

        public static Panel CreateContentCard(string title)
        {
            var card = new Panel
            {
                BackColor = Theme.CardBg,
                Padding = new Padding(20),
                Margin = new Padding(0, 16, 0, 0)
            };
            ApplyRounded(card, 12);
            AddCardShadow(card);
            if (!string.IsNullOrEmpty(title))
            {
                var lbl = new Label
                {
                    Text = title,
                    Font = Theme.FontSubheading,
                    ForeColor = Theme.TextDark,
                    Dock = DockStyle.Top,
                    Height = 32
                };
                card.Controls.Add(lbl);
            }
            return card;
        }

        public static DataGridView CreateGrid(string[] columns)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackgroundColor = Color.White,
                RowHeadersVisible = false,
                ColumnHeadersVisible = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 42,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                RowTemplate = { Height = 38 },
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(235, 238, 245),
                Font = Theme.FontBody
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextDark;
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.FontBodyBold;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextMuted;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(230, 240, 255);
            grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);

            foreach (var col in columns)
                grid.Columns.Add(col, col);

            return grid;
        }

        /// <summary>Standalone column header bar — keep outside the grid so filters/refreshes never hide field names.</summary>
        public static Panel CreateFieldNameHeader(string[] columns)
        {
            var headerPanel = new Panel
            {
                Height = 46,
                BackColor = Theme.Navy,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            var headerTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns.Length,
                RowCount = 1,
                BackColor = Theme.Navy,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            headerTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var fillWeights = new[] { 12f, 15f, 10f, 14f, 8f, 8f, 14f, 8f, 11f };
            for (int i = 0; i < columns.Length; i++)
            {
                var weight = i < fillWeights.Length ? fillWeights[i] : 100f / columns.Length;
                headerTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, weight));

                var lbl = new Label
                {
                    Text = columns[i],
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft,
                    ForeColor = Color.White,
                    Font = Theme.FontBodyBold,
                    Padding = new Padding(10, 0, 4, 0),
                    Margin = new Padding(0)
                };
                headerTable.Controls.Add(lbl, i, 0);
            }

            headerPanel.Controls.Add(headerTable);
            return headerPanel;
        }

        public static void ApplyColumnFillWeights(DataGridView grid)
        {
            var fillWeights = new[] { 12, 15, 10, 14, 8, 8, 14, 8, 11 };
            for (int i = 0; i < grid.Columns.Count; i++)
                grid.Columns[i].FillWeight = i < fillWeights.Length ? fillWeights[i] : 10;
        }

        /// <summary>Grid with a fixed navy header row that always shows column field names.</summary>
        public static Panel CreateGridWithFieldNames(string[] columns, out DataGridView grid)
        {
            var container = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            var headerPanel = CreateFieldNameHeader(columns);
            headerPanel.Dock = DockStyle.Top;

            grid = CreateGrid(columns);
            grid.ColumnHeadersVisible = false;
            grid.Dock = DockStyle.Fill;
            ApplyColumnFillWeights(grid);

            container.Controls.Add(grid);
            container.Controls.Add(headerPanel);

            return container;
        }

        public static Panel CreateGridCard(string title, string[] columns, out DataGridView grid, int? fixedHeight = null)
        {
            var card = new Panel
            {
                BackColor = Theme.CardBg,
                Padding = new Padding(20),
                Margin = new Padding(0, 16, 0, 0)
            };
            ApplyRounded(card, 12);
            AddCardShadow(card);

            var body = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                MinimumSize = new Size(0, 120)
            };
            grid = CreateGrid(columns);
            body.Controls.Add(grid);

            if (!string.IsNullOrEmpty(title))
            {
                var lbl = new Label
                {
                    Text = title,
                    Font = Theme.FontSubheading,
                    ForeColor = Theme.TextDark,
                    Dock = DockStyle.Top,
                    Height = 32
                };
                card.Controls.Add(body);
                card.Controls.Add(lbl);
            }
            else
            {
                card.Controls.Add(body);
            }

            if (fixedHeight.HasValue)
                card.Height = fixedHeight.Value;

            return card;
        }

        public static Panel CreateProfilePhotoSection(out Panel avatarImageHost, out Label initialsLabel, out Button changeButton, out Button removeButton)
        {
            const int avatarSize = 180;

            var section = new Panel
            {
                Dock = DockStyle.Top,
                Height = 260,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 16, 0, 8)
            };

            var avatarWrap = new Panel
            {
                Size = new Size(avatarSize, avatarSize),
                Location = new Point(0, 16),
                BackColor = Color.FromArgb(255, 214, 0)
            };
            ApplyRounded(avatarWrap, avatarSize / 2);

            initialsLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 42F, FontStyle.Bold),
                ForeColor = Theme.TextDark,
                BackColor = Color.FromArgb(255, 214, 0)
            };

            avatarImageHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(255, 214, 0),
                Visible = false
            };
            UiHelper.EnableDoubleBuffer(avatarImageHost);

            avatarWrap.Controls.Add(avatarImageHost);
            avatarWrap.Controls.Add(initialsLabel);
            avatarImageHost.BringToFront();

            changeButton = new Button
            {
                Text = "Change profile image",
                Size = new Size(240, 44),
                Location = new Point(avatarSize + 32, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            changeButton.FlatAppearance.BorderSize = 0;
            changeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 64, 175);
            ApplyRounded(changeButton, 10);

            removeButton = new Button
            {
                Text = "Remove profile image",
                Size = new Size(240, 44),
                Location = new Point(avatarSize + 32, 88),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            removeButton.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165);
            removeButton.FlatAppearance.BorderSize = 1;
            removeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 242, 242);
            ApplyRounded(removeButton, 10);

            var hint1 = new Label
            {
                Text = "At least 800×800 px recommended.",
                Location = new Point(avatarSize + 32, 144),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            var hint2 = new Label
            {
                Text = "JPG or PNG is allowed",
                Location = new Point(avatarSize + 32, 170),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            section.Controls.Add(hint2);
            section.Controls.Add(hint1);
            section.Controls.Add(removeButton);
            section.Controls.Add(changeButton);
            section.Controls.Add(avatarWrap);
            return section;
        }

        public static Panel CreatePersonalInfoCard(out Label fullNameValue, out Label usernameValue, out Label accountValue)
        {
            var card = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.White,
                Padding = new Padding(40, 32, 40, 36),
                Margin = new Padding(0, 24, 0, 0)
            };
            ApplyRounded(card, 16);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiHelper.RoundedRect(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 16))
                using (var pen = new Pen(Color.FromArgb(229, 231, 235)))
                    e.Graphics.DrawPath(pen, path);
            };

            var title = new Label
            {
                Text = "Personal Info",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Theme.Navy,
                AutoSize = true,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 20)
            };

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            AddProfileInfoCell(grid, 0, 0, "Full Name", "—", out fullNameValue);
            AddProfileInfoCell(grid, 1, 0, "Username", "—", out usernameValue);
            AddProfileInfoCell(grid, 2, 0, "Account Number", "—", out accountValue);

            card.Controls.Add(grid);
            card.Controls.Add(title);
            card.MinimumSize = new Size(500, 180);
            return card;
        }

        private static void AddProfileInfoCell(TableLayoutPanel grid, int column, int row, string caption, string value, out Label valueLabel)
        {
            var cell = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 16, 0),
                AutoSize = true,
                MinimumSize = new Size(160, 72)
            };

            var lblCaption = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(280, 0),
                Font = new Font("Segoe UI", 11F),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 0, 6)
            };

            valueLabel = new Label
            {
                Text = value,
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(280, 0),
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Theme.Navy,
                BackColor = Color.Transparent
            };

            cell.Controls.Add(valueLabel);
            cell.Controls.Add(lblCaption);
            grid.Controls.Add(cell, column, row);
        }

        public static Panel CreateProfileDivider()
        {
            return new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(229, 231, 235),
                Margin = new Padding(0, 24, 0, 0)
            };
        }

        public static Panel CreateFooter()
        {
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            var left = new Label
            {
                Text = "TrustBank Management System",
                Font = Theme.FontSmall,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(16, 10)
            };
            var right = new Label
            {
                Text = "© 2026 All rights reserved.",
                Font = Theme.FontSmall,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            footer.Controls.Add(left);
            footer.Controls.Add(right);
            footer.Resize += (s, e) => right.Location = new Point(footer.Width - right.Width - 16, 10);
            return footer;
        }

        public static Panel CreateStatusBar(string leftText)
        {
            var bar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            var lbl = new Label
            {
                Text = leftText,
                Font = Theme.FontSmall,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(8, 8)
            };
            var clock = new Label
            {
                Font = Theme.FontSmall,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            bar.Controls.Add(lbl);
            bar.Controls.Add(clock);
            bar.Resize += (s, e) => clock.Location = new Point(bar.Width - clock.Width - 12, 8);
            var timer = new Timer { Interval = 1000 };
            timer.Tick += (s, e) => clock.Text = DateTime.Now.ToString("yyyy-MM-dd hh:mm tt");
            timer.Start();
            clock.Text = DateTime.Now.ToString("yyyy-MM-dd hh:mm tt");
            bar.Disposed += (s, e) =>
            {
                try { timer.Stop(); } catch { }
                try { timer.Dispose(); } catch { }
            };
            return bar;
        }

        public static void ApplyRounded(Control ctl, int radius)
        {
            if (ctl.Width <= 0 || ctl.Height <= 0) return;
            ctl.Resize += (s, e) => UiHelper.ApplyRoundedRegion(ctl, radius);
            UiHelper.ApplyRoundedRegion(ctl, radius);
        }

        public static void AddCardShadow(Control card)
        {
            UiHelper.AddSoftShadow(card, blur: 20, offsetX: 0, offsetY: 4, baseAlpha: 30);
        }

        public static Panel CreateInputPanel(Control input, int height = 48)
        {
            var panel = new Panel
            {
                Height = height,
                BackColor = Theme.InputBg,
                Padding = new Padding(12, 8, 12, 8)
            };
            ApplyRounded(panel, 10);
            input.Dock = DockStyle.Fill;
            input.BackColor = Theme.InputBg;
            input.Font = new Font("Segoe UI", 11F);
            if (input is TextBox tb) tb.BorderStyle = BorderStyle.None;
            else if (input is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
            panel.Controls.Add(input);
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UiHelper.RoundedRect(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 10))
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawPath(pen, path);
            };
            return panel;
        }

        public static Button CreatePrimaryButton(string text, int height = 50)
        {
            var btn = new Button
            {
                Text = text,
                Height = height,
                Dock = DockStyle.Top,
                FlatStyle = FlatStyle.Flat,
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            ApplyRounded(btn, 10);
            return btn;
        }

        public static Button CreateOutlineButton(string text, int height = 50)
        {
            var btn = new Button
            {
                Text = text,
                Height = height,
                Dock = DockStyle.Top,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Theme.Primary,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 2;
            btn.FlatAppearance.BorderColor = Theme.Primary;
            ApplyRounded(btn, 10);
            return btn;
        }
    }
}

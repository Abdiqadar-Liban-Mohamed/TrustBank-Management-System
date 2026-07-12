using System;
using System.Data;
using System.Drawing;
using Microsoft.Data.Sqlite;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Bank_Managemenrt_System
{
    public partial class Form3 : Form
    {
        private Panel sidebar, mainArea, statsRow, rightCol, viewHost, panelDashboard, panelAccounts, panelProfile, panelHistory, profileContentHost;
        private Panel brandHeader, navScroll, navStack;
        private Panel cardBalance, cardTodayDeposits, cardTodayWithdrawals, cardLoanStatus, loanStatusCard, profileCard;
        private DataGridView gridMain, gridHistory, gridAccounts;
        private Label lblBalance, lblBalanceCaption, lblAccountInfo, lblHeaderTitle, lblLoanSummary;
        private Label lblProfileFullName, lblProfileUsername, lblProfileAccount, lblAvatarInitials;
        private Panel picProfile;
        private Image _profileImage;
        private Button btnChangeProfileImage;
        private Button btnRemoveProfileImage;
        private Button[] navButtons;
        private string currentView = "Dashboard";
        private readonly NavigationHistory _navigation = new NavigationHistory();
        private Button btnLogout;
        private Button btnBack;
        private Panel fadeOverlay;
        private Timer fadeTimer;
        private int fadeAlpha;
        private bool _initialLoadDone;
        private Timer _initialLoadTimer;
        private string _primaryAccountNumber = "";
        private ComboBox cmbHistoryType;
        private TextBox txtHistorySearch;
        private TextBox txtAccountsSearch;
        private Label _historyEmpty;
        private Label _accountsEmpty;
        private List<DataRow> _historyRows = new List<DataRow>();
        private Panel balancePanel, accountHeaderRow, summaryBody;
        private Button btnToggleSensitiveInfo;
        private bool _sensitiveInfoVisible = true;
        private string _rawBalanceText = "$0.00";
        private string _rawBalanceStatText = "$0.00";
        private string _rawTodayDeposits = "$0.00";
        private string _rawTodayWithdrawals = "$0.00";
        private string _rawLoanSummary = "";
        private string _rawLoanStatText = "No Loan";
        private string[] _rawAccountLines = Array.Empty<string>();
        private string _rawAccountInfoEmptyText = "No accounts linked to your profile.";
        private readonly List<DashboardTxnRow> _dashboardTxns = new List<DashboardTxnRow>();

        private sealed class DashboardTxnRow
        {
            public string Id;
            public string AccountNo;
            public string Detail;
            public string Type;
            public string Amount;
            public string Date;
            public string Status;
        }

        public Form3()
        {
            InitializeComponent();
            BuildUi();
            Load += Form3_Load;
            Shown += Form3_Shown;
            WindowState = FormWindowState.Maximized;
            SessionGuard.Attach(this);
        }

        public void EnsureDataLoaded()
        {
            if (_initialLoadDone)
            {
                LoadData(animate: false);
                return;
            }
            ScheduleInitialLoad();
        }

        private void Form3_Load(object sender, EventArgs e)
        {
            BeginInvoke(new Action(ScheduleInitialLoad));
        }

        private void Form3_Shown(object sender, EventArgs e)
        {
            ScheduleInitialLoad();
        }

        private void ScheduleInitialLoad()
        {
            if (_initialLoadDone || IsDisposed) return;

            if (!IsHandleCreated || !Visible || Opacity < 0.99f)
            {
                _initialLoadTimer?.Stop();
                _initialLoadTimer = new Timer { Interval = 50 };
                _initialLoadTimer.Tick += InitialLoadTimer_Tick;
                _initialLoadTimer.Start();
                return;
            }

            RunInitialLoad();
        }

        private void InitialLoadTimer_Tick(object sender, EventArgs e)
        {
            if (!IsHandleCreated || !Visible || Opacity < 0.99f) return;
            _initialLoadTimer?.Stop();
            _initialLoadTimer?.Dispose();
            _initialLoadTimer = null;
            RunInitialLoad();
        }

        private void RunInitialLoad()
        {
            if (_initialLoadDone || IsDisposed) return;
            _initialLoadDone = true;
            // Default landing: clean client dashboard overview.
            ShowView("Dashboard");
        }

        private void BuildUi()
        {
            BackColor = Theme.PageBg;
            Text = "TrustBank Customer Dashboard";

            sidebar = DashboardBuilder.CreateSidebar(260);
            brandHeader = DashboardBuilder.CreateBrandHeader(sidebar, "Management System");
            brandHeader.Dock = DockStyle.None;

            navScroll = new Panel { AutoScroll = true, Padding = new Padding(0, 8, 4, 8), BackColor = Color.Transparent };
            navStack = new Panel { Location = new Point(0, 0), BackColor = Color.Transparent };

            string[] items = { "Dashboard", "My Accounts", "Deposit", "Withdraw", "Transfer Money", "Transaction History", "Profile", "Change Password" };
            navButtons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var btn = DashboardBuilder.CreateNavButton(items[i], i == 0);
                btn.Tag = items[i];
                btn.Dock = DockStyle.None;
                btn.Click += Nav_Click;
                navStack.Controls.Add(btn);
                navButtons[i] = btn;
            }
            navScroll.Controls.Add(navStack);

            btnLogout = DashboardBuilder.CreateLogoutButton();
            btnLogout.Dock = DockStyle.None;
            btnLogout.Click += BtnLogout_Click;

            sidebar.Controls.Add(navScroll);
            sidebar.Controls.Add(brandHeader);
            sidebar.Controls.Add(btnLogout);
            brandHeader.BringToFront();
            sidebar.Resize += (s, e) => LayoutClientSidebar();
            Load += (s, e) => LayoutClientSidebar();

            mainArea = DashboardBuilder.CreateMainArea();

            var headerBar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Theme.Navy };
            var btnBack = DashboardBuilder.CreateBackButton(BtnBack_Click, forDarkBackground: true);
            this.btnBack = btnBack;
            btnBack.Location = new Point(16, 10);
            btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            headerBar.Controls.Add(btnBack);

            lblHeaderTitle = new Label
            {
                Text = "CUSTOMER DASHBOARD",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(148, 16)
            };
            headerBar.Controls.Add(lblHeaderTitle);
            var userBadge = new Label
            {
                Text = $"  {Session.Username ?? "Customer001"}  v",
                Font = Theme.FontBodyBold,
                ForeColor = Color.White,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(30, 60, 120),
                Padding = new Padding(12, 6, 12, 6)
            };
            headerBar.Controls.Add(userBadge);
            headerBar.Resize += (s, e) => userBadge.Location = new Point(headerBar.Width - userBadge.Width - 24, 12);

            statsRow = new Panel { Dock = DockStyle.Top, Height = 120, Padding = new Padding(0, 8, 0, 0) };
            cardBalance = DashboardBuilder.CreateStatCard("Current Balance", "$0", Theme.AccentOrange, "");
            cardTodayDeposits = DashboardBuilder.CreateStatCard("Today's Deposits", "$0", Theme.AccentGreen, "v", "Deposited today");
            cardTodayWithdrawals = DashboardBuilder.CreateStatCard("Today's Withdrawals", "$0", Theme.AccentOrange, "^", "Withdrawn today");
            cardLoanStatus = DashboardBuilder.CreateStatCard("Loan Status", "No Loan", Theme.Primary, "", "Your loan overview");
            foreach (var c in new[] { cardLoanStatus, cardTodayWithdrawals, cardTodayDeposits, cardBalance })
            {
                c.Dock = DockStyle.None;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                statsRow.Controls.Add(c);
            }
            statsRow.Resize += (s, e) => LayoutStatCards();
            LayoutStatCards();

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
            panelDashboard = content;
            var leftCol = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
            rightCol = new Panel { Dock = DockStyle.Right, Width = 360 };

            var mainCard = DashboardBuilder.CreateGridCard("Recent Transactions",
                new[] { "ID", "Account No.", "Sent/Received", "Type", "Amount", "Date", "Status" }, out gridMain);
            mainCard.Dock = DockStyle.Fill;
            leftCol.Controls.Add(mainCard);

            profileCard = DashboardBuilder.CreateContentCard("Account Summary");
            profileCard.Dock = DockStyle.Top;
            profileCard.MinimumSize = new Size(280, 0);

            summaryBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

            accountHeaderRow = new Panel { Dock = DockStyle.Top, Height = 52 };
            lblAccountInfo = new Label
            {
                Text = "Loading accounts...",
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 2, 36, 0)
            };
            btnToggleSensitiveInfo = new Button
            {
                Width = 32,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false,
                Dock = DockStyle.Right
            };
            btnToggleSensitiveInfo.FlatAppearance.BorderSize = 0;
            btnToggleSensitiveInfo.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 244, 255);
            btnToggleSensitiveInfo.Click += (s, e) =>
            {
                _sensitiveInfoVisible = !_sensitiveInfoVisible;
                ApplySensitiveInfoDisplay();
            };
            PasswordFieldHelper.SetToggleIcon(btnToggleSensitiveInfo, !_sensitiveInfoVisible);
            accountHeaderRow.Controls.Add(lblAccountInfo);
            accountHeaderRow.Controls.Add(btnToggleSensitiveInfo);

            balancePanel = new Panel { Height = 72, Dock = DockStyle.Top, BackColor = Theme.Primary, Padding = new Padding(0, 10, 0, 0) };
            DashboardBuilder.ApplyRounded(balancePanel, 12);
            lblBalanceCaption = new Label { Text = "Available Balance", ForeColor = Color.White, Font = Theme.FontBody, AutoSize = true, Location = new Point(16, 12) };
            balancePanel.Controls.Add(lblBalanceCaption);
            lblBalance = new Label { Text = "$0.00", ForeColor = Color.White, Font = new Font("Segoe UI", 20F, FontStyle.Bold), AutoSize = true, Location = new Point(16, 34) };
            balancePanel.Controls.Add(lblBalance);

            summaryBody.Controls.Add(accountHeaderRow);
            summaryBody.Controls.Add(balancePanel);
            profileCard.Controls.Add(summaryBody);
            profileCard.Resize += (s, e) => LayoutAccountSummaryCard(profileCard);
            LayoutAccountSummaryCard(profileCard);

            loanStatusCard = DashboardBuilder.CreateContentCard("Loan Status");
            loanStatusCard.Dock = DockStyle.Fill;
            lblLoanSummary = new Label
            {
                Text = "Loading loan information...",
                Font = Theme.FontBody,
                ForeColor = Theme.TextMuted,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 16, 12, 12)
            };
            loanStatusCard.Controls.Add(lblLoanSummary);

            rightCol.Controls.Add(loanStatusCard);
            rightCol.Controls.Add(profileCard);
            content.Controls.Add(leftCol);
            content.Controls.Add(rightCol);

            viewHost = new Panel { Dock = DockStyle.Fill };
            BuildAccountsView();
            BuildProfileView();
            BuildHistoryView();
            viewHost.Controls.Add(panelDashboard);
            viewHost.Controls.Add(panelAccounts);
            viewHost.Controls.Add(panelProfile);
            viewHost.Controls.Add(panelHistory);

            mainArea.Controls.Add(viewHost);
            mainArea.Controls.Add(statsRow);
            mainArea.Controls.Add(headerBar);

            var footer = DashboardBuilder.CreateFooter();
            Controls.Add(mainArea);
            Controls.Add(sidebar);
            Controls.Add(footer);
        }

        private void LayoutClientSidebar()
        {
            if (sidebar == null || navScroll == null || navStack == null || brandHeader == null || btnLogout == null)
                return;

            int w = sidebar.ClientSize.Width;
            int pad = 10;
            int headerH = brandHeader.Height;
            int footerH = btnLogout.Height;
            int topGap = 10;

            brandHeader.SetBounds(0, 0, w, headerH);

            int navTop = headerH + topGap;
            int navBottom = sidebar.ClientSize.Height - footerH - 8;
            int navH = Math.Max(120, navBottom - navTop);

            navScroll.SetBounds(pad, navTop, w - pad * 2, navH);
            btnLogout.SetBounds(pad, navBottom, w - pad * 2, footerH);

            LayoutClientSidebarNav();
        }

        private void LayoutClientSidebarNav()
        {
            if (navScroll == null || navStack == null || navButtons == null) return;

            int width = Math.Max(200, navScroll.ClientSize.Width - 4);
            navStack.Width = width;
            const int gap = 6;
            const int btnH = 44;
            int y = 4;

            for (int i = 0; i < navButtons.Length; i++)
            {
                navButtons[i].SetBounds(0, y, width, btnH);
                y += btnH + gap;
            }

            navStack.Height = y + 4;
            navScroll.AutoScrollMinSize = new Size(0, navStack.Height);
            navScroll.AutoScrollPosition = new Point(0, 0);
            brandHeader?.BringToFront();
        }

        private void BuildAccountsView()
        {
            panelAccounts = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false,
                BackColor = Theme.PageBg,
                Padding = new Padding(0, 8, 0, 0)
            };

            var accountsCard = DashboardBuilder.CreateGridCard(
                "My Accounts",
                new[] { "Account Number", "Type", "Balance", "Status" },
                out gridAccounts);
            accountsCard.Dock = DockStyle.Fill;

            var accountsToolbar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 8, 0, 4) };
            var accountsSearchWrap = new Panel { Width = 220, Height = 32, BackColor = Color.White, Padding = new Padding(10, 6, 10, 6), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            txtAccountsSearch = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Text = "Search..."
            };
            ListSearchHelper.WirePlaceholder(txtAccountsSearch, "Search...");
            ListSearchHelper.WireLiveSearch(txtAccountsSearch, "Search...", () => LoadAccountsData());
            accountsSearchWrap.Controls.Add(txtAccountsSearch);
            DashboardBuilder.ApplyRounded(accountsSearchWrap, 6);
            accountsToolbar.Controls.Add(accountsSearchWrap);
            accountsToolbar.Resize += (s, e) => accountsSearchWrap.Location = new Point(accountsToolbar.Width - accountsSearchWrap.Width, 4);
            accountsSearchWrap.Location = new Point(400, 4);

            var accountsGridBody = gridAccounts.Parent as Panel;
            if (accountsGridBody != null)
                _accountsEmpty = ListSearchHelper.CreateEmptyOverlay(accountsGridBody);

            accountsCard.Controls.Add(accountsToolbar);
            accountsToolbar.BringToFront();
            panelAccounts.Controls.Add(accountsCard);
        }

        private void BuildProfileView()
        {
            panelProfile = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false,
                AutoScroll = true,
                BackColor = Theme.PageBg,
                Padding = new Padding(48, 32, 48, 32)
            };

            profileContentHost = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.Transparent,
                MinimumSize = new Size(600, 520)
            };

            var photoSection = DashboardBuilder.CreateProfilePhotoSection(
                out picProfile, out lblAvatarInitials, out btnChangeProfileImage, out btnRemoveProfileImage);
            photoSection.Dock = DockStyle.Top;
            btnChangeProfileImage.Click += BtnChangeProfileImage_Click;
            btnRemoveProfileImage.Click += BtnRemoveProfileImage_Click;
            picProfile.Paint += PicProfile_Paint;
            lblAvatarInitials.Text = GetInitials(Session.FullName ?? Session.Username ?? "Customer");

            var divider = DashboardBuilder.CreateProfileDivider();

            var infoCard = DashboardBuilder.CreatePersonalInfoCard(out lblProfileFullName, out lblProfileUsername, out lblProfileAccount);

            profileContentHost.Controls.Add(infoCard);
            profileContentHost.Controls.Add(divider);
            profileContentHost.Controls.Add(photoSection);

            panelProfile.Controls.Add(profileContentHost);
        }

        private void BuildHistoryView()
        {
            panelHistory = new Panel
            {
                Dock = DockStyle.Fill,
                Visible = false,
                BackColor = Theme.PageBg,
                Padding = new Padding(0, 8, 0, 0)
            };

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 8, 0, 4) };

            cmbHistoryType = new ComboBox
            {
                Width = 190,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiHelper.BodyFont(9F)
            };
            cmbHistoryType.Items.AddRange(new object[]
            {
                "All Transactions",
                "Deposit",
                "Withdraw",
                "Transfer (Sent)",
                "Transfer (Received)"
            });
            cmbHistoryType.SelectedIndex = 0;

            var searchWrap = new Panel { Width = 220, Height = 32, BackColor = Color.White, Padding = new Padding(10, 6, 10, 6) };
            txtHistorySearch = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Text = "Search..."
            };
            txtHistorySearch.GotFocus += (s, e) =>
            {
                if (txtHistorySearch.Text == "Search...")
                {
                    txtHistorySearch.Text = "";
                    txtHistorySearch.ForeColor = Theme.TextDark;
                }
            };
            txtHistorySearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtHistorySearch.Text))
                {
                    txtHistorySearch.Text = "Search...";
                    txtHistorySearch.ForeColor = Theme.TextMuted;
                }
            };
            txtHistorySearch.TextChanged += (s, e) => { if (txtHistorySearch.Focused || txtHistorySearch.Text != "Search...") ApplyHistoryFilters(); };
            searchWrap.Controls.Add(txtHistorySearch);
            DashboardBuilder.ApplyRounded(searchWrap, 6);

            cmbHistoryType.SelectedIndexChanged += (s, e) => ApplyHistoryFilters();

            toolbar.Controls.Add(searchWrap);
            toolbar.Controls.Add(cmbHistoryType);
            toolbar.Resize += (s, e) =>
            {
                cmbHistoryType.Location = new Point(0, 6);
                searchWrap.Location = new Point(toolbar.Width - searchWrap.Width, 4);
            };
            cmbHistoryType.Location = new Point(0, 6);
            searchWrap.Location = new Point(400, 4);

            var historyCard = DashboardBuilder.CreateGridCard(
                "Transaction History",
                new[] { "ID", "Account No.", "Sent/Received", "Type", "Amount", "Date", "Status" },
                out gridHistory);
            historyCard.Dock = DockStyle.Fill;
            historyCard.Controls.Add(toolbar);
            toolbar.BringToFront();

            var historyGridBody = gridHistory.Parent as Panel;
            if (historyGridBody != null)
                _historyEmpty = ListSearchHelper.CreateEmptyOverlay(historyGridBody);

            panelHistory.Controls.Add(historyCard);
        }

        private void BtnChangeProfileImage_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Change Profile Image";
                dlg.Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
                dlg.FilterIndex = 1;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                ReleaseProfileImage();

                if (!ProfilePhotoManager.SavePhoto(Session.Username, dlg.FileName, out var error))
                {
                    LoadProfilePhoto();
                    MessageBox.Show(error, "Change Profile Image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                LoadProfilePhoto();
                MessageBox.Show("Profile image updated successfully.", "Change Profile Image",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnRemoveProfileImage_Click(object sender, EventArgs e)
        {
            if (ProfilePhotoManager.GetPhotoPath(Session.Username) == null)
            {
                MessageBox.Show("No profile image to remove.", "Remove Profile Image",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(
                "Remove your profile image and show initials instead?",
                "Remove Profile Image",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            ReleaseProfileImage();

            if (!ProfilePhotoManager.RemovePhoto(Session.Username, out var error))
            {
                LoadProfilePhoto();
                MessageBox.Show(error, "Remove Profile Image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoadProfilePhoto();
        }

        private void ReleaseProfileImage()
        {
            _profileImage?.Dispose();
            _profileImage = null;
            picProfile?.Invalidate();
            Application.DoEvents();
        }

        private void PicProfile_Paint(object sender, PaintEventArgs e)
        {
            if (_profileImage == null) return;
            var bounds = picProfile.ClientRectangle;
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            using (var clip = new System.Drawing.Drawing2D.GraphicsPath())
            {
                clip.AddEllipse(bounds);
                e.Graphics.SetClip(clip);
                UiHelper.DrawImageCover(e.Graphics, _profileImage, bounds);
            }
        }

        private void LoadProfilePhoto()
        {
            var fullName = Session.FullName ?? Session.Username ?? "Customer";
            lblAvatarInitials.Text = GetInitials(fullName);

            _profileImage?.Dispose();
            _profileImage = ProfilePhotoManager.LoadPhoto(Session.Username ?? "");

            if (_profileImage != null)
            {
                picProfile.Visible = true;
                lblAvatarInitials.Visible = false;
                picProfile.Invalidate();
            }
            else
            {
                picProfile.Visible = false;
                lblAvatarInitials.Visible = true;
            }
        }

        private static string GetInitials(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            var parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return (char.ToUpper(parts[0][0]).ToString() + char.ToUpper(parts[parts.Length - 1][0])).ToUpperInvariant();
            return parts[0].Length >= 2
                ? parts[0].Substring(0, 2).ToUpperInvariant()
                : parts[0].ToUpperInvariant();
        }

        private void ShowView(string view)
        {
            FadeTransition(() =>
            {
                currentView = view;
                panelDashboard.Visible = view == "Dashboard";
                panelAccounts.Visible = view == "Accounts";
                panelProfile.Visible = view == "Profile";
                panelHistory.Visible = view == "History";
                statsRow.Visible = view == "Dashboard";

                if (view == "Profile")
                    panelProfile.BringToFront();
                else if (view == "Accounts")
                    panelAccounts.BringToFront();
                else if (view == "History")
                    panelHistory.BringToFront();
                else
                    panelDashboard.BringToFront();

                if (lblHeaderTitle != null)
                    lblHeaderTitle.Text = view == "Profile" ? "MY PROFILE"
                        : view == "Accounts" ? "MY ACCOUNTS"
                        : view == "History" ? "TRANSACTION HISTORY"
                        : "CUSTOMER DASHBOARD";

                if (view == "Dashboard")
                    LoadData(animate: false);
                else if (view == "Accounts")
                    LoadAccountsData();
                else if (view == "Profile")
                    LoadProfileData();
                else if (view == "History")
                    LoadHistoryData();

                SetActiveNav(view);
                UpdateBackButtonState();
                LayoutClientSidebarNav();
            });
        }

        private void UpdateBackButtonState()
        {
            if (btnBack == null) return;
            var previous = _navigation.PeekBackTarget();
            var canGoBack = _navigation.CanGoBack
                || !string.Equals(currentView, "Dashboard", StringComparison.OrdinalIgnoreCase);
            btnBack.Enabled = canGoBack;
            btnBack.Text = !string.IsNullOrEmpty(previous) ? "<- " + previous : "<- Back";
        }

        private static string ResolveClientView(string navText)
        {
            if (navText.Contains("History")) return "History";
            if (navText.Contains("Profile")) return "Profile";
            if (navText.Contains("Accounts")) return "Accounts";
            if (navText.Contains("Dashboard")) return "Dashboard";
            return "Dashboard";
        }

        private void NavigateToView(string view)
        {
            _navigation.Record(currentView, view);
            ShowView(view);
        }

        private void LoadHistoryData()
        {
            try
            {
                if (gridHistory == null) return;
                var txs = DataAccess.GetClientTransactions(Session.Username ?? "");
                _historyRows = txs.AsEnumerable().ToList();
                ApplyHistoryFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load transaction history.\n\n" + ex.Message,
                    "Transaction History", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyHistoryFilters()
        {
            if (gridHistory == null) return;

            var rows = _historyRows.AsEnumerable();

            var selected = cmbHistoryType?.SelectedItem?.ToString() ?? "All Transactions";
            if (selected == "Deposit")
                rows = rows.Where(r => (r["Type"]?.ToString() ?? "").Equals("Deposit", StringComparison.OrdinalIgnoreCase));
            else if (selected == "Withdraw")
                rows = rows.Where(r => (r["Type"]?.ToString() ?? "").Equals("Withdraw", StringComparison.OrdinalIgnoreCase));
            else if (selected == "Transfer (Sent)")
                rows = rows.Where(r => (r["Type"]?.ToString() ?? "").Equals("Transfer", StringComparison.OrdinalIgnoreCase)
                    && (r.Table.Columns.Contains("TransferDirection") ? (r["TransferDirection"]?.ToString() ?? "") : "").Equals("Out", StringComparison.OrdinalIgnoreCase));
            else if (selected == "Transfer (Received)")
                rows = rows.Where(r => (r["Type"]?.ToString() ?? "").Equals("Transfer", StringComparison.OrdinalIgnoreCase)
                    && (r.Table.Columns.Contains("TransferDirection") ? (r["TransferDirection"]?.ToString() ?? "") : "").Equals("In", StringComparison.OrdinalIgnoreCase));

            var term = ListSearchHelper.GetTerm(txtHistorySearch, "Search...");
            if (!string.IsNullOrWhiteSpace(term))
            {
                rows = rows.Where(r =>
                    (r["AccountNumber"]?.ToString() ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (r.Table.Columns.Contains("RelatedAccountNumber") ? (r["RelatedAccountNumber"]?.ToString() ?? "") : "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (r["Type"]?.ToString() ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (r["Status"]?.ToString() ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (r["TransactionId"]?.ToString() ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            gridHistory.Rows.Clear();
            foreach (var row in rows)
            {
                var type = row["Type"]?.ToString() ?? "";
                var related = row.Table.Columns.Contains("RelatedAccountNumber") ? row["RelatedAccountNumber"]?.ToString() : null;
                var dir = row.Table.Columns.Contains("TransferDirection") ? row["TransferDirection"]?.ToString() : null;

                string detail = "-";
                if (string.Equals(type, "Transfer", StringComparison.OrdinalIgnoreCase))
                {
                    var other = string.IsNullOrWhiteSpace(related) ? "-" : related.Trim();
                    if (string.Equals(dir, "Out", StringComparison.OrdinalIgnoreCase))
                        detail = "Sent to " + other;
                    else if (string.Equals(dir, "In", StringComparison.OrdinalIgnoreCase))
                        detail = "Received from " + other;
                    else
                        detail = other;
                }

                gridHistory.Rows.Add(
                    row["TransactionId"],
                    row["AccountNumber"],
                    detail,
                    type,
                    "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"),
                    Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd"),
                    row["Status"]);
            }

            gridHistory.ClearSelection();
            gridHistory.Refresh();
            ListSearchHelper.ApplyResult(gridHistory, _historyEmpty, gridHistory.Rows.Count, term);
        }

        private void SetActiveNav(string view)
        {
            if (navButtons == null) return;
            for (int i = 0; i < navButtons.Length; i++)
            {
                var btn = navButtons[i];
                var tag = btn.Tag?.ToString() ?? "";
                bool active = view == "Dashboard" && tag == "Dashboard"
                    || view == "Accounts" && tag == "My Accounts"
                    || view == "Profile" && tag == "Profile"
                    || view == "History" && tag == "Transaction History";
                btn.BackColor = active ? Theme.Primary : Color.FromArgb(28, 58, 115);
                btn.FlatAppearance.MouseOverBackColor = active ? Theme.PrimaryLight : Color.FromArgb(40, 80, 150);
            }
        }

        private void LoadAccountsData()
        {
            try
            {
                if (gridAccounts == null) return;
                gridAccounts.Rows.Clear();
                var accounts = DataAccess.GetClientAccounts(Session.Username ?? "");

                var term = ListSearchHelper.GetTerm(txtAccountsSearch, "Search...");
                foreach (DataRow row in accounts.Rows)
                {
                    if (!string.IsNullOrWhiteSpace(term))
                    {
                        var haystack = string.Join(" ",
                            row["AccountNumber"]?.ToString(),
                            row["AccountType"]?.ToString(),
                            row["Status"]?.ToString(),
                            Convert.ToDecimal(row["Balance"]).ToString("N2"));
                        if (haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0)
                            continue;
                    }

                    gridAccounts.Rows.Add(
                        row["AccountNumber"],
                        AccountTypeHelper.Normalize(row["AccountType"]?.ToString()),
                        "$" + Convert.ToDecimal(row["Balance"]).ToString("N2"),
                        row["Status"]);
                }
                gridAccounts.ClearSelection();
                ListSearchHelper.ApplyResult(gridAccounts, _accountsEmpty, gridAccounts.Rows.Count, term);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load accounts.\n\n" + ex.Message, "My Accounts",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProfileData()
        {
            try
            {
                if (lblProfileFullName == null) return;

                var user = DataAccess.GetUserByUsername(Session.Username ?? "");
                var fullName = user?["FullName"]?.ToString() ?? Session.FullName ?? Session.Username ?? "Customer";
                var username = user?["UserName"]?.ToString() ?? Session.Username ?? "-";

                var accounts = DataAccess.GetClientAccounts(Session.Username ?? "");
                string accountNo = "No account linked";
                if (accounts.Rows.Count > 0)
                    accountNo = accounts.Rows[0]["AccountNumber"]?.ToString() ?? "-";

                lblProfileFullName.Text = fullName;
                lblProfileUsername.Text = username;
                lblProfileAccount.Text = accountNo;
                LoadProfilePhoto();

                profileContentHost?.PerformLayout();
                panelProfile?.PerformLayout();
                panelProfile?.Invalidate(true);
                panelProfile?.Update();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load profile.\n\n" + ex.Message, "Profile",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LayoutStatCards()
        {
            if (statsRow == null) return;
            var cards = new[] { cardBalance, cardTodayDeposits, cardTodayWithdrawals, cardLoanStatus };
            int gap = 12;
            int count = cards.Length;
            int available = Math.Max(200, statsRow.ClientSize.Width - gap * (count - 1));
            int cardW = Math.Max(180, available / count);
            int x = 0;
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.SetBounds(x, 8, cardW, statsRow.ClientSize.Height - 16);
                x += cardW + gap;
            }
        }

        private void LayoutAccountSummaryCard(Panel card)
        {
            if (card == null || summaryBody == null) return;

            int contentWidth = Math.Max(200, summaryBody.ClientSize.Width);

            if (lblAccountInfo != null && accountHeaderRow != null)
            {
                int accountHeight = TextRenderer.MeasureText(
                    lblAccountInfo.Text ?? string.Empty,
                    lblAccountInfo.Font,
                    new Size(Math.Max(120, contentWidth - 40), int.MaxValue),
                    TextFormatFlags.WordBreak).Height;
                accountHeaderRow.Height = Math.Max(32, accountHeight + 8);
            }

            if (balancePanel != null)
                balancePanel.Width = contentWidth;

            int bodyHeight = summaryBody.Controls.Cast<Control>().Sum(c => c.Height + c.Margin.Vertical) + summaryBody.Padding.Vertical;
            int titleHeight = 32;
            int cardPad = card.Padding.Vertical;
            card.Height = Math.Max(200, titleHeight + cardPad + bodyHeight + 8);
        }

        private void ApplySensitiveInfoDisplay()
        {
            if (btnToggleSensitiveInfo != null)
                PasswordFieldHelper.SetToggleIcon(btnToggleSensitiveInfo, !_sensitiveInfoVisible);

            if (_rawAccountLines.Length == 0)
                lblAccountInfo.Text = _rawAccountInfoEmptyText ?? "No accounts linked to your profile.";
            else if (_sensitiveInfoVisible)
                lblAccountInfo.Text = string.Join("\r\n", _rawAccountLines);
            else
                lblAccountInfo.Text = string.Join("\r\n", _rawAccountLines.Select(MaskAccountLine));

            lblBalance.Text = _sensitiveInfoVisible ? _rawBalanceText : MaskCurrencyDisplay(_rawBalanceText);
            DashboardBuilder.UpdateStatCard(cardBalance, _sensitiveInfoVisible ? _rawBalanceStatText : MaskCurrencyDisplay(_rawBalanceStatText));
            DashboardBuilder.UpdateStatCard(cardTodayDeposits, _sensitiveInfoVisible ? _rawTodayDeposits : MaskCurrencyDisplay(_rawTodayDeposits));
            DashboardBuilder.UpdateStatCard(cardTodayWithdrawals, _sensitiveInfoVisible ? _rawTodayWithdrawals : MaskCurrencyDisplay(_rawTodayWithdrawals));
            DashboardBuilder.UpdateStatCard(cardLoanStatus, _sensitiveInfoVisible ? _rawLoanStatText : MaskLoanStatText(_rawLoanStatText));

            if (lblLoanSummary != null)
                lblLoanSummary.Text = _sensitiveInfoVisible ? _rawLoanSummary : MaskLoanSummary(_rawLoanSummary);

            PopulateDashboardTransactionsGrid();
            LayoutAccountSummaryCard(profileCard);
        }

        private void PopulateDashboardTransactionsGrid()
        {
            if (gridMain == null) return;

            gridMain.Rows.Clear();
            foreach (var row in _dashboardTxns)
            {
                var accountNo = _sensitiveInfoVisible ? row.AccountNo : MaskAccountNumber(row.AccountNo);
                var amount = _sensitiveInfoVisible ? row.Amount : MaskCurrencyDisplay(row.Amount);
                var detail = _sensitiveInfoVisible ? row.Detail : MaskTransferDetail(row.Detail);

                int idx = gridMain.Rows.Add(row.Id, accountNo, detail, row.Type, amount, row.Date, row.Status);
                var color = row.Type == "Deposit" ? Theme.AccentGreen : row.Type == "Withdraw" ? Theme.AccentOrange : Theme.Primary;
                gridMain.Rows[idx].Cells[3].Style.ForeColor = color;
                gridMain.Rows[idx].Cells[4].Style.ForeColor = color;
            }
            gridMain.Refresh();
        }

        private static string MaskAccountNumber(string accountNumber)
        {
            accountNumber = accountNumber?.Trim();
            if (string.IsNullOrEmpty(accountNumber))
                return "........";

            // Keep length; hide all digits (account numbers are sensitive end-to-end when fully masked in grids).
            return MaskDigitsPreservingFormat(accountNumber);
        }

        private static string MaskTransferDetail(string detail)
        {
            if (string.IsNullOrWhiteSpace(detail) || detail == "-")
                return detail ?? "-";

            if (detail.StartsWith("Sent to ", StringComparison.OrdinalIgnoreCase))
                return "Sent to " + MaskAccountNumber(detail.Substring(8));
            if (detail.StartsWith("Received from ", StringComparison.OrdinalIgnoreCase))
                return "Received from " + MaskAccountNumber(detail.Substring(14));

            return MaskAccountNumber(detail);
        }

        private static string MaskLoanStatText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            // e.g. "$1,500 left" -> "$*,*** left"
            return MaskDigitsPreservingFormat(value);
        }

        private static string MaskLoanSummary(string summary)
        {
            if (string.IsNullOrWhiteSpace(summary))
                return summary;

            var lines = summary.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line.StartsWith("Account:", StringComparison.OrdinalIgnoreCase))
                {
                    var prefix = "Account:";
                    var rest = line.Length > prefix.Length ? line.Substring(prefix.Length) : "";
                    var trimmed = rest.TrimStart();
                    var spaces = rest.Length - trimmed.Length;
                    lines[i] = prefix + new string(' ', Math.Max(spaces, 1)) + MaskAccountNumber(trimmed);
                }
                else if (line.Contains("$") || line.Any(char.IsDigit))
                {
                    lines[i] = MaskDigitsPreservingFormat(line);
                }
            }
            return string.Join(Environment.NewLine, lines);
        }

        private static string MaskAccountLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return line;

            var parts = line.Split(new[] { "  *  " }, 3, StringSplitOptions.None);
            if (parts.Length < 3)
                return MaskDigitsPreservingFormat(line);

            var accountNumber = parts[0].Trim();
            var accountType = parts[1].Trim();
            var balance = parts[2].Trim();

            return $"{MaskDigitsPreservingFormat(accountNumber)}  *  {accountType}  *  {MaskCurrencyDisplay(balance)}";
        }

        private static string MaskCurrencyDisplay(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "$..";

            // "$10,000.00" -> "$..,... .." shape  |  "10,000" -> "..,..."
            return MaskDigitsPreservingFormat(value);
        }

        /// <summary>
        /// Replaces each digit with '.' but keeps $, commas, decimal points, spaces, signs, and letters.
        /// Example: $10,000.00 -> $..,... ..
        /// </summary>
        private static string MaskDigitsPreservingFormat(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (char.IsDigit(chars[i]))
                    chars[i] = '.';
            }
            return new string(chars);
        }

        private void LoadData(bool animate = true)
        {
            FadeRefresh(() =>
            {
                try
                {
                    var username = Session.Username ?? "";
                    var accounts = DataAccess.GetClientAccounts(username);
                    _primaryAccountNumber = accounts.Rows.Count > 0
                        ? accounts.Rows[0]["AccountNumber"]?.ToString()?.Trim() ?? ""
                        : "";
                    var balance = accounts.AsEnumerable().Sum(r => Convert.ToDecimal(r["Balance"]));
                    var todayDeposits = DataAccess.GetClientTodayDeposits(username);
                    var todayWithdrawals = DataAccess.GetClientTodayWithdrawals(username);

                    _rawTodayDeposits = "$" + todayDeposits.ToString("N2");
                    _rawTodayWithdrawals = "$" + todayWithdrawals.ToString("N2");
                    LayoutAccountSummaryCard(profileCard);

                    if (accounts.Rows.Count == 0)
                    {
                        _rawAccountLines = Array.Empty<string>();
                        _rawAccountInfoEmptyText = "No accounts linked to your profile.";
                    }
                    else
                    {
                        _rawAccountLines = accounts.AsEnumerable()
                            .Select(r => $"{r["AccountNumber"]}  *  {AccountTypeHelper.GetSummaryTypeLabel(r["AccountType"]?.ToString())}  *  ${Convert.ToDecimal(r["Balance"]):N2}")
                            .ToArray();
                        _rawAccountInfoEmptyText = null;
                    }

                    _rawBalanceText = "$" + balance.ToString("N2");
                    _rawBalanceStatText = _rawBalanceText;
                    if (lblBalanceCaption != null)
                    {
                        var primaryType = accounts.Rows.Count > 0
                            ? accounts.Rows[0]["AccountType"]?.ToString()
                            : null;
                        lblBalanceCaption.Text = AccountTypeHelper.GetBalanceCardLabel(primaryType);
                    }
                    LoadLoanStatus(username);

                    _dashboardTxns.Clear();
                    var txs = DataAccess.GetClientRecentTransactions(username, 10);
                    foreach (DataRow row in txs.Rows)
                    {
                        var type = row["Type"].ToString();
                        var related = row.Table.Columns.Contains("RelatedAccountNumber") ? row["RelatedAccountNumber"]?.ToString() : null;
                        var dir = row.Table.Columns.Contains("TransferDirection") ? row["TransferDirection"]?.ToString() : null;

                        string detail = "-";
                        if (string.Equals(type, "Transfer", StringComparison.OrdinalIgnoreCase))
                        {
                            var other = string.IsNullOrWhiteSpace(related) ? "-" : related.Trim();
                            if (string.Equals(dir, "Out", StringComparison.OrdinalIgnoreCase))
                                detail = "Sent to " + other;
                            else if (string.Equals(dir, "In", StringComparison.OrdinalIgnoreCase))
                                detail = "Received from " + other;
                            else
                                detail = other;
                        }

                        _dashboardTxns.Add(new DashboardTxnRow
                        {
                            Id = DataAccess.FormatTransactionId(row["TransactionId"]?.ToString()),
                            AccountNo = row["AccountNumber"]?.ToString(),
                            Detail = detail,
                            Type = type,
                            Amount = "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"),
                            Date = Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm"),
                            Status = row["Status"]?.ToString()
                        });
                    }

                    ApplySensitiveInfoDisplay();
                    RefreshDashboardGrids();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load customer dashboard.\nSee db_error.log for details.\n\n" + ex.Message,
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }, animate);
        }

        private void LoadLoanStatus(string username)
        {
            var loans = DataAccess.GetClientLoans(username);
            if (loans.Rows.Count == 0)
            {
                _rawLoanStatText = "No Loan";
                _rawLoanSummary =
                    "You do not have any loans on record.\r\n\r\n" +
                    "When a loan is approved, its status, balance, and due date will appear here.";
                loanStatusCard.Visible = true;
                return;
            }

            var activeLoans = loans.AsEnumerable()
                .Where(r => !string.Equals(r["Status"]?.ToString(), "Paid", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var primary = activeLoans.Count > 0 ? activeLoans[0] : loans.Rows[0];
            var status = primary["Status"]?.ToString() ?? "-";
            var remaining = Convert.ToDecimal(primary["RemainingBalance"]);

            _rawLoanStatText = status;

            var summary = new System.Text.StringBuilder();
            foreach (DataRow loan in loans.Rows)
            {
                summary.AppendLine($"Loan ID:      {loan["LoanId"]}");
                summary.AppendLine($"Account:      {loan["AccountNumber"]}");
                summary.AppendLine($"Loan Amount:  ${Convert.ToDecimal(loan["LoanAmount"]):N2}");
                summary.AppendLine($"Paid:         ${Convert.ToDecimal(loan["PaidAmount"]):N2}");
                summary.AppendLine($"Remaining:    ${Convert.ToDecimal(loan["RemainingBalance"]):N2}");
                summary.AppendLine($"Status:       {loan["Status"]}");
                summary.AppendLine($"Due Date:     {Convert.ToDateTime(loan["DueDate"]):yyyy-MM-dd}");
                var extra = DataAccess.FormatGuarantorCollateral(loan["Guarantor"], loan["Collateral"]);
                if (extra != "-") summary.AppendLine(extra);
                summary.AppendLine();
            }

            _rawLoanSummary = summary.ToString().TrimEnd();
            loanStatusCard.Visible = true;

            if (string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase))
                _rawLoanStatText = "Overdue";
            else if (remaining > 0)
                _rawLoanStatText = $"${remaining:N0} left";
        }

        private void RefreshDashboardGrids()
        {
            if (gridMain != null)
            {
                gridMain.ClearSelection();
                gridMain.PerformLayout();
                gridMain.Invalidate(true);
                gridMain.Update();
            }

            mainArea?.PerformLayout();
            PerformLayout();
            Invalidate(true);
            Update();
        }

        private void FadeRefresh(Action refreshAction, bool animate = true)
        {
            FadeTransition(refreshAction, animate);
        }

        private void FadeTransition(Action work, bool animate = true, int maxAlpha = 80)
        {
            if (work == null) return;

            if (!animate || viewHost == null || viewHost.IsDisposed || !IsHandleCreated || Opacity < 0.99f)
            {
                work();
                return;
            }

            if (fadeOverlay == null || fadeOverlay.Parent != viewHost)
            {
                fadeOverlay?.Dispose();
                fadeOverlay = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(0, Theme.Navy),
                    Visible = false,
                    Enabled = false
                };
                viewHost.Controls.Add(fadeOverlay);
            }

            fadeAlpha = maxAlpha;
            fadeOverlay.BackColor = Color.FromArgb(fadeAlpha, Theme.Navy);
            fadeOverlay.Visible = true;
            fadeOverlay.BringToFront();

            work();

            if (fadeTimer == null)
            {
                fadeTimer = new Timer { Interval = 20 };
                fadeTimer.Tick += (s, e) =>
                {
                    fadeAlpha -= 10;
                    if (fadeAlpha <= 0)
                    {
                        fadeTimer.Stop();
                        if (fadeOverlay != null)
                            fadeOverlay.Visible = false;
                        return;
                    }

                    if (fadeOverlay != null)
                        fadeOverlay.BackColor = Color.FromArgb(Math.Max(0, fadeAlpha), Theme.Navy);
                };
            }

            fadeTimer.Stop();
            fadeTimer.Start();
        }

        private bool TryGetClientAccountOptions(string actionTitle, out string[] accountOptions, out string defaultAccount)
        {
            accountOptions = Array.Empty<string>();
            defaultAccount = "";

            var myAccounts = DataAccess.GetClientAccounts(Session.Username ?? "");
            if (myAccounts.Rows.Count == 0)
            {
                MessageBox.Show("No client accounts found.", actionTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            accountOptions = myAccounts.AsEnumerable()
                .Select(r =>
                {
                    var number = r["AccountNumber"]?.ToString()?.Trim() ?? "";
                    var type = AccountTypeHelper.GetSummaryTypeLabel(r["AccountType"]?.ToString());
                    var balance = Convert.ToDecimal(r["Balance"]);
                    return $"{number} - {type} - ${balance:N2}";
                })
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();

            if (accountOptions.Length == 0)
            {
                MessageBox.Show("Could not determine your account number.", actionTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            defaultAccount = !string.IsNullOrWhiteSpace(_primaryAccountNumber)
                ? accountOptions.FirstOrDefault(o => o.StartsWith(_primaryAccountNumber + " ", StringComparison.Ordinal))
                  ?? accountOptions[0]
                : accountOptions[0];
            return true;
        }

        private static string ParseAccountNumberFromOption(string option)
        {
            if (string.IsNullOrWhiteSpace(option))
                return "";
            var parts = option.Split(new[] { " - " }, 2, StringSplitOptions.None);
            return parts[0].Trim();
        }

        private void DepositMoney()
        {
            try
            {
                if (!TryGetClientAccountOptions("Deposit", out var accountOptions, out var defaultAccount))
                    return;

                if (!InputDialog.Show(
                    "Deposit",
                    new[] { "Your Account", "Amount" },
                    out var values,
                    defaultValues: new[] { defaultAccount, "" },
                    comboBoxIndexes: new[] { 0 },
                    comboOptions: new[] { accountOptions, null },
                    owner: this))
                    return;

                var accountNumber = ParseAccountNumberFromOption(values[0]);
                if (string.IsNullOrWhiteSpace(accountNumber))
                {
                    MessageBox.Show("Please select one of your accounts.", "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(values[1]?.Trim(), out var amt) || amt <= 0)
                {
                    MessageBox.Show("Amount must be greater than zero.", "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!DataAccess.ProcessDeposit(accountNumber, amt, DataAccess.GetTransactionActor(), out var error))
                {
                    MessageBox.Show(error, "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show($"Deposit completed successfully.\nAmount: ${amt:N2}", "Deposit",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Deposit failed.\nSee db_error.log for details.\n\n" + ex.Message,
                    "Deposit Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void WithdrawMoney()
        {
            try
            {
                if (!TryGetClientAccountOptions("Withdraw", out var accountOptions, out var defaultAccount))
                    return;

                if (!InputDialog.Show(
                    "Withdraw",
                    new[] { "Your Account", "Amount" },
                    out var values,
                    defaultValues: new[] { defaultAccount, "" },
                    comboBoxIndexes: new[] { 0 },
                    comboOptions: new[] { accountOptions, null },
                    owner: this))
                    return;

                var accountNumber = ParseAccountNumberFromOption(values[0]);
                if (string.IsNullOrWhiteSpace(accountNumber))
                {
                    MessageBox.Show("Please select one of your accounts.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(values[1]?.Trim(), out var amt) || amt <= 0)
                {
                    MessageBox.Show("Amount must be greater than zero.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!DataAccess.ProcessWithdraw(accountNumber, amt, DataAccess.GetTransactionActor(), out var error))
                {
                    MessageBox.Show(error, "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show($"Withdrawal completed successfully.\nAmount: ${amt:N2}", "Withdraw",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Withdrawal failed.\nSee db_error.log for details.\n\n" + ex.Message,
                    "Withdraw Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TransferMoney()
        {
            try
            {
                var myAccounts = DataAccess.GetClientAccounts(Session.Username ?? "");
                if (myAccounts.Rows.Count == 0)
                {
                    MessageBox.Show("No client accounts found.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var defaultSource = !string.IsNullOrWhiteSpace(_primaryAccountNumber)
                    ? _primaryAccountNumber
                    : myAccounts.Rows[0]["AccountNumber"]?.ToString()?.Trim() ?? "";

                if (string.IsNullOrWhiteSpace(defaultSource))
                {
                    MessageBox.Show("Could not determine your account number.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!InputDialog.Show(
                    "Customer Transfer",
                    new[]
                    {
                        "Source Account Number (your account)",
                        "Destination Account Number",
                        "Amount"
                    },
                    out var v,
                    defaultValues: new[] { defaultSource, "", "" },
                    readOnlyIndexes: new[] { 0 },
                    owner: this))
                    return;

                var srcAcct = v[0]?.Trim();
                var dstAcct = v[1]?.Trim();
                var amountText = v[2]?.Trim();

                if (string.IsNullOrWhiteSpace(srcAcct) || string.IsNullOrWhiteSpace(dstAcct) || string.IsNullOrWhiteSpace(amountText))
                {
                    MessageBox.Show("Please fill all fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(amountText, out var amt) || amt <= 0)
                {
                    MessageBox.Show("Invalid amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var srcRow = myAccounts.AsEnumerable().FirstOrDefault(r => (r["AccountNumber"]?.ToString() ?? "") == srcAcct);
                if (srcRow == null)
                {
                    MessageBox.Show("Source account must be one of your accounts.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!DataAccess.ProcessTransfer(srcAcct, dstAcct, amt, DataAccess.GetTransactionActor(), out var error))
                {
                    MessageBox.Show(error, "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show($"Transfer completed successfully.\nAmount: ${amt:N2}", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Transfer failed.\nSee db_error.log for details.\n\n" + ex.Message,
                    "Transfer Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Nav_Click(object sender, EventArgs e)
        {
            var text = ((Button)sender).Tag?.ToString() ?? ((Button)sender).Text.Trim();
            if (text.Equals("Deposit", StringComparison.OrdinalIgnoreCase))
                DepositMoney();
            else if (text.Equals("Withdraw", StringComparison.OrdinalIgnoreCase))
                WithdrawMoney();
            else if (text.Contains("Transfer"))
                TransferMoney();
            else if (text.Contains("Password"))
                ChangePassword();
            else
                NavigateToView(ResolveClientView(text));
        }

        private void ChangePassword()
        {
            var username = Session.Username;
            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("You must be logged in to change your password.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!InputDialog.Show("Change Password", new[]
            {
                "Current Password",
                "New Password",
                "Confirm New Password"
            }, out var values, maskPasswords: true))
                return;

            var current = values[0]?.Trim();
            var newPass = values[1]?.Trim();
            var confirm = values[2]?.Trim();

            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(newPass) || string.IsNullOrEmpty(confirm))
            {
                MessageBox.Show("Please fill in all fields.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (newPass != confirm)
            {
                MessageBox.Show("New password and confirmation do not match.", "Change Password",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!DataAccess.ChangePassword(username, current, newPass, out var error))
            {
                MessageBox.Show(error, "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("Your password has been changed successfully.", "Change Password",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnBack_Click(object sender, EventArgs e)
        {
            var target = _navigation.GoBack(currentView);
            if (string.IsNullOrEmpty(target))
            {
                if (string.Equals(currentView, "Dashboard", StringComparison.OrdinalIgnoreCase))
                {
                    _navigation.EndNavigation();
                    return;
                }
                target = "Dashboard";
            }

            ShowView(target);
            _navigation.EndNavigation();
            UpdateBackButtonState();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            LoginForm.ReturnFromDashboard(this, logout: true);
        }
    }
}


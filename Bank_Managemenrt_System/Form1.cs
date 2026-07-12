using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.Sqlite;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public partial class Form1 : Form
    {
        private Panel sidebar, mainArea, statsRow, navScroll, navStack, brandHeader, viewHost, profileCard, navDivider;
        private Panel panelDashboard, panelAccounts, panelTransactions, panelLoans, panelCards, panelUsers, panelFinance;
        private Panel panelReports, panelAudit, panelSettings, panelSystem, panelNotifications, adminFieldHeaderBar;
        private Panel cardUsers, cardEmployees, cardAccounts, cardTransactions, cardBalance, searchPanel, usersToolbar, usersToolbarRow;
        private Label lblUsersTotal;
        private Panel financeStatsRow;
        private Panel cardFinDeposits, cardFinWithdrawals, cardFinTransfers, cardFinLoans, cardFinTodayTx, cardFinBalance;
        private Panel moneyDistributionCard;
        private Label lblDistClientTotal, lblDistSavings, lblDistCurrent, lblDistLoans, lblDistNetFlow, lblDistBankPosition, lblDistAccounts;
        private DataGridView gridTransactions, gridAccounts, gridAllTransactions, gridLoans, gridCards, gridAudit, gridNotifications, gridUsers;
        private DataTable _loanDataCache;
        private Button[] navButtons;
        private TextBox txtSearch;
        private Label lblTopTitle, lblTopSub, lblReportSummary, lblSettingsInfo;
        private Label lblSysDb, lblSysServer, lblSysActivity, lblSysSecurity, lblSysUptime;
        private string currentView = "Dashboard";
        private readonly NavigationHistory _navigation = new NavigationHistory();
        private Button btnLogout, btnBack, btnForward;
        private Panel fadeOverlay;
        private Timer fadeTimer;
        private int fadeAlpha;
        private const int TransactionsLimit = 2;
        private const int AdminPageSize = 15;

        private DataTable _allTransactionsCache;
        private DataTable _accountsCache;
        private DataTable _usersCache;
        private DataTable _cardsCache;

        private GridPager _transactionsPager;
        private GridPager _accountsPager;
        private Label _dashboardTxEmpty;
        private Label _usersEmpty;
        private Label _auditEmpty;
        private Label _notificationsEmpty;
        private Label _cardsEmpty;
        private Label _loansEmpty;

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            ApplyPermissionGates();
            SetActiveNav(0);
            ShowView("Dashboard");
            WindowState = FormWindowState.Maximized;
            SessionGuard.Attach(this);
        }

        private void BuildUi()
        {
            BackColor = Theme.PageBg;
            Text = "TrustBank Admin Dashboard";

            sidebar = DashboardBuilder.CreateSidebar(280);
            brandHeader = DashboardBuilder.CreateBrandHeader(sidebar, "Management System");
            brandHeader.Dock = DockStyle.None;

            navScroll = new Panel { AutoScroll = true, Padding = new Padding(0, 8, 4, 8), BackColor = Color.Transparent };
            navStack = new Panel { Location = new Point(0, 0), BackColor = Color.Transparent };

            string[] items = { "Dashboard", "Finance", "All Users", "Accounts", "Transactions", "Loans", "Cards", "Reports", "Audit Logs", "Settings", "System", "Notifications" };
            navButtons = new Button[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var btn = DashboardBuilder.CreateNavButton(items[i], i == 0);
                btn.Dock = DockStyle.None;
                int idx = i;
                btn.Click += (s, e) => SetActiveNav(idx);
                btn.Click += Nav_Click;
                navButtons[i] = btn;
                navStack.Controls.Add(btn);
            }
            navScroll.Controls.Add(navStack);

            profileCard = new Panel { Height = 64, BackColor = Color.FromArgb(20, 50, 100), Padding = new Padding(12) };
            profileCard.Controls.Add(new Label { Text = Session.FullName ?? "Admin", Font = UiHelper.BodyFont(10F, FontStyle.Bold), ForeColor = Color.White, Location = new Point(12, 12), AutoSize = true, BackColor = Color.Transparent });
            profileCard.Controls.Add(new Label { Text = "Super Administrator", Font = UiHelper.BodyFont(8F), ForeColor = Color.FromArgb(160, 180, 210), Location = new Point(12, 34), AutoSize = true, BackColor = Color.Transparent });

            btnLogout = DashboardBuilder.CreateLogoutButton();
            btnLogout.Dock = DockStyle.None;
            btnLogout.Click += BtnLogout_Click;

            navDivider = new Panel { Height = 1, BackColor = Color.FromArgb(40, 80, 140) };

            sidebar.Controls.Add(navScroll);
            sidebar.Controls.Add(navDivider);
            sidebar.Controls.Add(brandHeader);
            sidebar.Controls.Add(profileCard);
            sidebar.Controls.Add(btnLogout);
            brandHeader.BringToFront();

            sidebar.Resize += (s, e) => LayoutSidebar();
            Load += (s, e) => LayoutSidebar();

            mainArea = DashboardBuilder.CreateMainArea();
            var topBar = DashboardBuilder.CreateTopBar("Dashboard", $"Welcome back, {Session.FullName ?? "Admin"}", BtnBack_Click, BtnForward_Click);
            btnBack = topBar.Controls.OfType<Button>().FirstOrDefault(b => b.Text.Contains("Back"));
            btnForward = topBar.Controls.OfType<Button>().FirstOrDefault(b => b.Text.Contains("Forward"));
            lblTopTitle = topBar.Controls.OfType<Label>().First();
            lblTopSub = topBar.Controls.OfType<Label>().Skip(1).First();

            searchPanel = new Panel { Size = new Size(280, 36), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Color.White, Padding = new Padding(12, 8, 12, 8) };
            txtSearch = new TextBox { ForeColor = Theme.TextMuted, BorderStyle = BorderStyle.None, Dock = DockStyle.Fill, Font = UiHelper.BodyFont(10F) };
            ListSearchHelper.WirePlaceholder(txtSearch, ListSearchHelper.DefaultPlaceholder);
            txtSearch.Text = ListSearchHelper.DefaultPlaceholder;
            ListSearchHelper.WireLiveSearch(txtSearch, ListSearchHelper.DefaultPlaceholder, ApplySearch);
            searchPanel.Controls.Add(txtSearch);
            DashboardBuilder.ApplyRounded(searchPanel, 8);
            topBar.Controls.Add(searchPanel);
            topBar.Resize += (s, e) => searchPanel.Location = new Point(topBar.Width - searchPanel.Width - 8, 16);

            statsRow = new Panel { Dock = DockStyle.Top, Height = 138 };
            cardUsers = DashboardBuilder.CreateStatCard("Total Users", "0", Theme.Primary, "", "All login accounts");
            cardEmployees = DashboardBuilder.CreateStatCard("Total Employees", "0", Theme.PrimaryLight, "E", "Staff users only");
            cardAccounts = DashboardBuilder.CreateStatCard("Total Accounts", "0", Theme.AccentGreen, "", "Client bank accounts");
            cardTransactions = DashboardBuilder.CreateStatCard("Total Transactions", "0", Theme.AccentPurple, "", "All transaction records");
            cardBalance = DashboardBuilder.CreateStatCard("Total Balance", "$0", Theme.AccentOrange, "", "Sum of client balances");
            foreach (var c in new[] { cardBalance, cardTransactions, cardAccounts, cardEmployees, cardUsers })
            {
                c.Dock = DockStyle.None;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                statsRow.Controls.Add(c);
            }
            statsRow.Resize += (s, e) => LayoutStatCards();

            financeStatsRow = new Panel { Dock = DockStyle.Top, Height = 88, Visible = false, Padding = new Padding(0, 2, 0, 4) };
            cardFinDeposits = DashboardBuilder.CreateCompactStatCard("Total Deposits", "$0", Theme.AccentGreen, "v", "All time");
            cardFinWithdrawals = DashboardBuilder.CreateCompactStatCard("Total Withdrawals", "$0", Theme.AccentOrange, "^", "All time");
            cardFinTransfers = DashboardBuilder.CreateCompactStatCard("Total Transfers", "$0", Theme.Primary, "T", "All time");
            cardFinLoans = DashboardBuilder.CreateCompactStatCard("Total Loans", "$0", Theme.AccentPurple, "", "Portfolio exposure");
            cardFinTodayTx = DashboardBuilder.CreateCompactStatCard("Today's Txns", "0", Theme.PrimaryLight, "", "Count today");
            cardFinBalance = DashboardBuilder.CreateCompactStatCard("Client Funds", "$0", Theme.AccentOrange, "", "All accounts");
            foreach (var c in new[] { cardFinBalance, cardFinTodayTx, cardFinLoans, cardFinTransfers, cardFinWithdrawals, cardFinDeposits })
            {
                c.Dock = DockStyle.None;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                financeStatsRow.Controls.Add(c);
            }
            financeStatsRow.Resize += (s, e) => LayoutFinanceStatCards();

            viewHost = new Panel { Dock = DockStyle.Fill };
            BuildDashboardView();
            BuildFinanceView();
            BuildUsersView();
            BuildAccountsView();
            BuildTransactionsView();
            BuildLoansView();
            BuildCardsView();
            BuildReportsView();
            BuildAuditView();
            BuildSettingsView();
            BuildSystemView();
            BuildNotificationsView();

            mainArea.Controls.Add(viewHost);
            mainArea.Controls.Add(financeStatsRow);
            mainArea.Controls.Add(statsRow);
            mainArea.Controls.Add(topBar);

            var footer = DashboardBuilder.CreateFooter();
            Controls.Add(mainArea);
            Controls.Add(sidebar);
            Controls.Add(footer);
            // LayoutSidebar() calls LayoutSidebarNav() after sizing.
        }

        private void LayoutSidebar()
        {
            if (sidebar == null || navScroll == null || navStack == null || brandHeader == null || profileCard == null || btnLogout == null || navDivider == null)
                return;

            int w = sidebar.ClientSize.Width;
            int pad = 10;
            int headerH = brandHeader.Height; // comes from DashboardBuilder
            int footerH = btnLogout.Height;
            int profileH = profileCard.Height;
            int topGap = 10;

            brandHeader.SetBounds(0, 0, w, headerH);
            navDivider.SetBounds(pad, headerH + 4, w - pad * 2, 1);

            int navTop = headerH + topGap;
            int navBottom = sidebar.ClientSize.Height - profileH - footerH - 8;
            int navH = Math.Max(120, navBottom - navTop);

            navScroll.SetBounds(pad, navTop, w - pad * 2, navH);
            profileCard.SetBounds(pad, navBottom + 4, w - pad * 2, profileH);
            btnLogout.SetBounds(pad, navBottom + 4 + profileH, w - pad * 2, footerH);

            LayoutSidebarNav();
        }

        private void BuildDashboardView()
        {
            panelDashboard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
            var leftCol = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0) };
            var rightCol = new Panel { Dock = DockStyle.Right, Width = 320, Padding = new Padding(8, 0, 0, 0) };

            var txColumns = new[]
            {
                "Transaction ID", "Customer Name", "Account No.", "Type", "Amount", "Status", "Date"
            };

            var txCard = DashboardBuilder.CreateContentCard("");
            txCard.Dock = DockStyle.Fill;
            var lblHint = new Label
            {
                Text = "Double-click a row to view full customer details",
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Dock = DockStyle.Bottom,
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft
            };

            adminFieldHeaderBar = DashboardBuilder.CreateFieldNameHeader(txColumns);
            adminFieldHeaderBar.Dock = DockStyle.Top;

            gridTransactions = DashboardBuilder.CreateGrid(txColumns);
            gridTransactions.ColumnHeadersVisible = false;
            DashboardBuilder.ApplyColumnFillWeights(gridTransactions);
            gridTransactions.CellDoubleClick += GridTransactions_CellDoubleClick;

            var gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridBody.Controls.Add(gridTransactions);
            _dashboardTxEmpty = ListSearchHelper.CreateEmptyOverlay(gridBody);

            var lblTxTitle = new Label
            {
                Text = "Recent Transactions",
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            txCard.Controls.Add(lblHint);
            txCard.Controls.Add(gridBody);
            txCard.Controls.Add(adminFieldHeaderBar);
            txCard.Controls.Add(lblTxTitle);
            leftCol.Controls.Add(txCard);

            var actionsCard = DashboardBuilder.CreateContentCard("");
            actionsCard.Dock = DockStyle.Fill;

            var btnAdd = DashboardBuilder.CreatePrimaryButton("+ Add New User");
            btnAdd.Dock = DockStyle.Top;
            btnAdd.Margin = new Padding(0, 8, 0, 8);
            btnAdd.Height = 48;
            btnAdd.Click += (s, e) => AddNewUser();

            var btnAccount = DashboardBuilder.CreateOutlineButton("Open New Account");
            btnAccount.Dock = DockStyle.Top;
            btnAccount.Margin = new Padding(0, 0, 0, 8);
            btnAccount.Height = 48;
            btnAccount.Click += (s, e) => AddClient();

            var btnReport = DashboardBuilder.CreateOutlineButton("Generate Report");
            btnReport.Dock = DockStyle.Top;
            btnReport.Height = 48;
            btnReport.Click += (s, e) => GenerateReport();

            actionsCard.Controls.Add(btnReport);
            actionsCard.Controls.Add(btnAccount);
            actionsCard.Controls.Add(btnAdd);

            rightCol.Controls.Add(actionsCard);
            panelDashboard.Controls.Add(leftCol);
            panelDashboard.Controls.Add(rightCol);
            viewHost.Controls.Add(panelDashboard);
        }

        private void BuildFinanceView()
        {
            panelFinance = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };

            moneyDistributionCard = DashboardBuilder.CreateContentCard("Money Ownership Split");
            moneyDistributionCard.Dock = DockStyle.Fill;
            moneyDistributionCard.Padding = new Padding(24, 16, 24, 20);

            var distBody = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int y = 8;

            AddDistributionSection(distBody, "1. CLIENT ACCOUNT MONEY  -  lacagta accounts-ku leeyihiin", ref y);
            lblDistClientTotal = AddDistributionRow(distBody, "Total in all accounts (clients own)", "$0.00", Theme.AccentOrange, ref y);
            lblDistSavings = AddDistributionRow(distBody, "  -> Savings accounts", "$0.00", Theme.AccentGreen, ref y);
            lblDistCurrent = AddDistributionRow(distBody, "  -> Current accounts", "$0.00", Theme.Primary, ref y);
            lblDistAccounts = AddDistributionRow(distBody, "Account counts", "0", Theme.TextMuted, ref y);

            y += 16;
            AddDistributionSection(distBody, "2. BANK POSITION  -  booska bankiga", ref y);
            lblDistLoans = AddDistributionRow(distBody, "Loans owed to the bank", "$0.00", Theme.AccentPurple, ref y);
            lblDistNetFlow = AddDistributionRow(distBody, "Net cash in (deposits - withdrawals)", "$0.00", Theme.PrimaryLight, ref y);
            lblDistBankPosition = AddDistributionRow(distBody, "Bank working position", "$0.00", Theme.TextDark, ref y);

            var hint = new Label
            {
                Text = "Client money = balances in accounts.\r\nBank position = loans owed to the bank + net deposit flow (deposits - withdrawals).",
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                AutoSize = false,
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(0, 8, 0, 0)
            };

            moneyDistributionCard.Controls.Add(distBody);
            moneyDistributionCard.Controls.Add(hint);
            panelFinance.Controls.Add(moneyDistributionCard);
            viewHost.Controls.Add(panelFinance);
        }

        private static void AddDistributionSection(Control parent, string title, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = title,
                Font = UiHelper.BodyFont(9F, FontStyle.Bold),
                ForeColor = Theme.TextDark,
                AutoSize = true,
                Location = new Point(4, y)
            });
            y += 22;
        }

        private static Label AddDistributionRow(Control parent, string title, string value, Color valueColor, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = title,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(4, y)
            });
            y += 18;

            var valueLabel = new Label
            {
                Text = value,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = valueColor,
                AutoSize = true,
                Location = new Point(4, y)
            };
            parent.Controls.Add(valueLabel);
            y += 32;
            return valueLabel;
        }

        private void BuildUsersView()
        {
            panelUsers = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("");
            card.Dock = DockStyle.Fill;

            usersToolbarRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(0, 0, 0, 8),
                BackColor = Color.Transparent
            };

            usersToolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0),
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            lblUsersTotal = new Label
            {
                Text = "Total Users: 0",
                AutoSize = true,
                Font = UiHelper.BodyFont(10F, FontStyle.Bold),
                ForeColor = Theme.TextMuted,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            var btnAdd = CreateUsersActionButton("Add User");
            var btnView = CreateUsersActionButton("View");
            var btnEdit = CreateUsersActionButton("Edit");
            var btnDisable = CreateUsersActionButton("Disable / Enable");
            var btnPermissions = CreateUsersActionButton("Permissions");
            var btnPassword = CreateUsersActionButton("Change Password");
            btnPassword.Width = 150;

            btnAdd.Click += (s, e) => UsersAdd();
            btnView.Click += (s, e) => UsersView();
            btnEdit.Click += (s, e) => UsersEdit();
            btnDisable.Click += (s, e) => UsersToggleDisable();
            btnPermissions.Click += (s, e) => UsersEditPermissions();
            btnPassword.Click += (s, e) => UsersResetPassword();

            usersToolbar.Controls.AddRange(new Control[] { btnAdd, btnView, btnEdit, btnDisable, btnPermissions, btnPassword });

            usersToolbarRow.Controls.Add(usersToolbar);
            usersToolbarRow.Controls.Add(lblUsersTotal);
            lblUsersTotal.BringToFront();
            usersToolbarRow.Resize += (s, e) =>
            {
                lblUsersTotal.Location = new Point(
                    Math.Max(8, usersToolbarRow.ClientSize.Width - lblUsersTotal.Width - 4),
                    (usersToolbarRow.ClientSize.Height - lblUsersTotal.Height) / 2);
            };

            var columns = new[] { "Username", "Full Name", "Role", "Status", "Created", "Permissions", "Deposit", "Withdraw", "Transfer" };
            var fieldHeader = DashboardBuilder.CreateFieldNameHeader(columns);
            fieldHeader.Dock = DockStyle.Top;

            gridUsers = DashboardBuilder.CreateGrid(new[] { "Username", "Full Name", "Role", "Status", "Created", "Permissions" });
            gridUsers.ColumnHeadersVisible = false;
            gridUsers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridUsers.MultiSelect = false;
            DashboardBuilder.ApplyColumnFillWeights(gridUsers);

            AddUserActionColumn("Deposit", Theme.AccentGreen);
            AddUserActionColumn("Withdraw", Theme.AccentOrange);
            AddUserActionColumn("Transfer", Theme.Primary);
            gridUsers.CellContentClick += GridUsers_CellContentClick;

            var gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridBody.Controls.Add(gridUsers);
            _usersEmpty = ListSearchHelper.CreateEmptyOverlay(gridBody);

            var lblTitle = new Label
            {
                Text = "All Users",
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            card.Controls.Add(gridBody);
            card.Controls.Add(fieldHeader);
            card.Controls.Add(usersToolbarRow);
            card.Controls.Add(lblTitle);
            panelUsers.Controls.Add(card);
            viewHost.Controls.Add(panelUsers);
        }

        private void AddUserActionColumn(string name, Color color)
        {
            var col = new DataGridViewButtonColumn
            {
                Name = name,
                HeaderText = name,
                Text = name,
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 90
            };
            col.DefaultCellStyle.ForeColor = color;
            col.DefaultCellStyle.Font = UiHelper.BodyFont(9F, FontStyle.Bold);
            gridUsers.Columns.Add(col);
        }

        private static Button CreateUsersActionButton(string text)
        {
            var btn = DashboardBuilder.CreateOutlineButton(text, 36);
            btn.Width = 130;
            btn.Margin = new Padding(0, 0, 8, 0);
            return btn;
        }

        private void BuildAccountsView()
        {
            panelAccounts = CreatePagedGridView("All Accounts", out gridAccounts,
                new[] { "Full Name", "Account No.", "Type", "Balance", "Status" }, out _accountsPager);
            _accountsPager.SetRenderCallback(RenderAccountsPage);
            gridAccounts.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = gridAccounts.Rows[e.RowIndex];
                ShowCustomerDetails(row.Cells["Full Name"].Value?.ToString(), row.Cells["Account No."].Value?.ToString());
            };
        }

        private void BuildTransactionsView()
        {
            panelTransactions = CreatePagedGridView("All Transactions", out gridAllTransactions,
                new[] { "Transaction ID", "Customer", "Account", "Type", "Amount", "Status", "Handled By", "Date" }, out _transactionsPager);
            _transactionsPager.SetRenderCallback(RenderAllTransactionsPage);
            gridAllTransactions.CellDoubleClick += GridTransactions_CellDoubleClick;
        }

        private void BuildLoansView()
        {
            panelLoans = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("");
            card.Dock = DockStyle.Fill;

            var columns = new[]
            {
                "Loan ID", "Client Name", "Account No.", "Loan Amount", "Paid Amount",
                "Remaining Balance", "Status", "Due Date", "Guarantor / Collateral"
            };
            var fieldHeader = DashboardBuilder.CreateFieldNameHeader(columns);
            fieldHeader.Dock = DockStyle.Top;

            gridLoans = DashboardBuilder.CreateGrid(columns);
            gridLoans.ColumnHeadersVisible = false;
            DashboardBuilder.ApplyColumnFillWeights(gridLoans);

            var gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridBody.Controls.Add(gridLoans);
            _loansEmpty = ListSearchHelper.CreateEmptyOverlay(gridBody);

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 8)
            };
            var btnGive = DashboardBuilder.CreatePrimaryButton("Give Loan");
            btnGive.Width = 140;
            btnGive.Height = 40;
            btnGive.Click += (s, e) => LoansGive();
            var btnEdit = CreateUsersActionButton("Edit Loan");
            btnEdit.Click += (s, e) => LoansEdit();
            var btnPay = CreateUsersActionButton("Record Payment");
            btnPay.Click += (s, e) => LoansRecordPayment();
            var btnDelete = CreateUsersActionButton("Delete Loan");
            btnDelete.Click += (s, e) => LoansDelete();
            toolbar.Controls.AddRange(new Control[] { btnGive, btnEdit, btnPay, btnDelete });

            var lblTitle = new Label
            {
                Text = "Loan Portfolio - manage loans, borrowers, and guarantors",
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            card.Controls.Add(gridBody);
            card.Controls.Add(fieldHeader);
            card.Controls.Add(toolbar);
            card.Controls.Add(lblTitle);
            panelLoans.Controls.Add(card);
            viewHost.Controls.Add(panelLoans);
        }

        private string GetSelectedLoanId()
        {
            if (gridLoans == null || gridLoans.CurrentRow == null || gridLoans.CurrentRow.IsNewRow)
                return null;
            return gridLoans.CurrentRow.Cells[0]?.Value?.ToString();
        }

        private void LoansGive()
        {
            if (!PermissionHelper.CanAccess("Loans") && !PermissionHelper.CanAccess("Finance"))
            {
                MessageBox.Show("You do not have permission to manage loans.", "Loans",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!InputDialog.Show("Give Loan", new[]
            {
                "Client full name",
                "Account number",
                "Loan amount",
                "Guarantor name",
                "Collateral (optional)",
                "Due date (yyyy-MM-dd)",
                "Status"
            }, out var v,
                defaultValues: new[] { "", "", "0", "", "", DateTime.Today.AddMonths(3).ToString("yyyy-MM-dd"), "Active" },
                comboBoxIndexes: new[] { 6 },
                comboOptions: new[]
                {
                    null, null, null, null, null, null,
                    new[] { "Active", "Pending", "Overdue", "Paid" }
                },
                owner: this))
                return;

            if (!decimal.TryParse(v[2]?.Trim(), out var amount) || amount <= 0)
            {
                MessageBox.Show("Loan amount must be greater than zero.", "Give Loan",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!DateTime.TryParse(v[5]?.Trim(), out var due))
                due = DateTime.Today.AddMonths(3);

            if (!DataAccess.CreateLoan(v[0], v[1], amount, v[3], v[4], due, v[6], out var error))
            {
                MessageBox.Show(error, "Give Loan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoadLoansGrid();
            LoadDashboardData();
            MessageBox.Show("Loan created and funds credited to the account.", "Give Loan",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoansEdit()
        {
            var loanId = GetSelectedLoanId();
            if (string.IsNullOrWhiteSpace(loanId))
            {
                MessageBox.Show("Select a loan first.", "Edit Loan", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var row = DataAccess.GetLoanById(loanId);
            if (row == null)
            {
                MessageBox.Show("Loan not found.", "Edit Loan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!InputDialog.Show("Edit Loan - " + loanId, new[]
            {
                "Client full name",
                "Account number",
                "Loan amount",
                "Paid amount",
                "Guarantor name",
                "Collateral",
                "Due date (yyyy-MM-dd)",
                "Status"
            }, out var v,
                defaultValues: new[]
                {
                    row["ClientName"]?.ToString() ?? "",
                    row["AccountNumber"]?.ToString() ?? "",
                    Convert.ToDecimal(row["LoanAmount"]).ToString("0.##"),
                    Convert.ToDecimal(row["PaidAmount"]).ToString("0.##"),
                    row["Guarantor"]?.ToString() ?? "",
                    row["Collateral"]?.ToString() ?? "",
                    row["DueDate"]?.ToString() ?? DateTime.Today.ToString("yyyy-MM-dd"),
                    row["Status"]?.ToString() ?? "Active"
                },
                comboBoxIndexes: new[] { 7 },
                comboOptions: new[]
                {
                    null, null, null, null, null, null, null,
                    new[] { "Active", "Pending", "Overdue", "Paid" }
                },
                owner: this))
                return;

            if (!decimal.TryParse(v[2], out var loanAmt) || !decimal.TryParse(v[3], out var paidAmt))
            {
                MessageBox.Show("Invalid amounts.", "Edit Loan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!DateTime.TryParse(v[6], out var due))
                due = DateTime.Today;

            if (!DataAccess.UpdateLoan(loanId, v[0], v[1], loanAmt, paidAmt, v[4], v[5], due, v[7], out var error))
            {
                MessageBox.Show(error, "Edit Loan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadLoansGrid();
            LoadDashboardData();
            MessageBox.Show("Loan updated.", "Edit Loan", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoansRecordPayment()
        {
            var loanId = GetSelectedLoanId();
            if (string.IsNullOrWhiteSpace(loanId))
            {
                MessageBox.Show("Select a loan first.", "Record Payment", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var row = DataAccess.GetLoanById(loanId);
            if (row == null) return;

            var paid = Convert.ToDecimal(row["PaidAmount"]);
            var total = Convert.ToDecimal(row["LoanAmount"]);
            var remaining = Convert.ToDecimal(row["RemainingBalance"]);
            if (!decimal.TryParse(InputDialog.Show("Payment amount", "Record Payment - " + loanId, "0"), out var pay) || pay <= 0)
            {
                MessageBox.Show("Enter a payment greater than zero.", "Record Payment",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (pay > remaining)
            {
                MessageBox.Show("Payment cannot exceed remaining balance.", "Record Payment",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var newPaid = paid + pay;
            var status = newPaid >= total ? "Paid" : (row["Status"]?.ToString() ?? "Active");
            DateTime due;
            DateTime.TryParse(row["DueDate"]?.ToString(), out due);
            if (!DataAccess.UpdateLoan(
                loanId,
                row["ClientName"]?.ToString(),
                row["AccountNumber"]?.ToString(),
                total,
                newPaid,
                row["Guarantor"]?.ToString(),
                row["Collateral"]?.ToString(),
                due == default ? DateTime.Today : due,
                status,
                out var error))
            {
                MessageBox.Show(error, "Record Payment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadLoansGrid();
            LoadDashboardData();
            MessageBox.Show($"Payment of ${pay:N2} recorded.", "Record Payment",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoansDelete()
        {
            var loanId = GetSelectedLoanId();
            if (string.IsNullOrWhiteSpace(loanId))
            {
                MessageBox.Show("Select a loan first.", "Delete Loan", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show("Delete loan " + loanId + "?", "Delete Loan",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (!DataAccess.DeleteLoan(loanId, out var error))
            {
                MessageBox.Show(error, "Delete Loan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadLoansGrid();
            LoadDashboardData();
        }

        private void BuildCardsView()
        {
            panelCards = CreateFullGridView("Account Cards", out gridCards,
                new[] { "Customer", "Card / Account No.", "Type", "Status", "Balance" }, out _cardsEmpty);
        }

        private void BuildReportsView()
        {
            panelReports = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("Reports & Approvals");
            card.Dock = DockStyle.Fill;

            lblReportSummary = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(10F),
                ForeColor = Theme.TextDark,
                Padding = new Padding(8, 8, 8, 0)
            };

            var btnApprovals = DashboardBuilder.CreateOutlineButton("Review Pending Approvals");
            btnApprovals.Dock = DockStyle.Bottom;
            btnApprovals.Height = 48;
            btnApprovals.Click += (s, e) => ReviewPendingApprovals();

            var btnPrint = DashboardBuilder.CreateOutlineButton("Print / Save Account Statement");
            btnPrint.Dock = DockStyle.Bottom;
            btnPrint.Height = 48;
            btnPrint.Click += (s, e) => PrintSelectedAccountStatement();

            var btnGen = DashboardBuilder.CreatePrimaryButton("Generate & Save Report");
            btnGen.Dock = DockStyle.Bottom;
            btnGen.Height = 52;
            btnGen.Click += (s, e) => GenerateReport();

            card.Controls.Add(btnApprovals);
            card.Controls.Add(btnPrint);
            card.Controls.Add(btnGen);
            card.Controls.Add(lblReportSummary);
            panelReports.Controls.Add(card);
            viewHost.Controls.Add(panelReports);
        }

        private void BuildAuditView()
        {
            panelAudit = CreateFullGridView("Audit Logs", out gridAudit,
                new[] { "Date", "Category", "User", "Action", "Details", "Source" }, out _auditEmpty);
        }

        private void BuildSettingsView()
        {
            panelSettings = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("Session, Security & Backup");
            card.Dock = DockStyle.Fill;

            lblSettingsInfo = new Label
            {
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(11F),
                ForeColor = Theme.TextDark,
                Padding = new Padding(12, 16, 12, 12)
            };

            var btnRestore = DashboardBuilder.CreateOutlineButton("Restore Database from Backup");
            btnRestore.Dock = DockStyle.Bottom;
            btnRestore.Height = 48;
            btnRestore.Click += (s, e) => RestoreDatabaseBackup();

            var btnBackup = DashboardBuilder.CreateOutlineButton("Backup Database");
            btnBackup.Dock = DockStyle.Bottom;
            btnBackup.Height = 48;
            btnBackup.Click += (s, e) => BackupDatabaseNow();

            var btnRefresh = DashboardBuilder.CreateOutlineButton("Refresh Session Info");
            btnRefresh.Dock = DockStyle.Bottom;
            btnRefresh.Height = 48;
            btnRefresh.Click += (s, e) => LoadSettingsInfo();

            var btnChangePassword = DashboardBuilder.CreatePrimaryButton("Change My Password");
            btnChangePassword.Dock = DockStyle.Bottom;
            btnChangePassword.Height = 48;
            btnChangePassword.Click += (s, e) => ChangeOwnPassword();

            var btnChangeStaffPassword = DashboardBuilder.CreateOutlineButton("Change Client / Employee Password");
            btnChangeStaffPassword.Dock = DockStyle.Bottom;
            btnChangeStaffPassword.Height = 48;
            btnChangeStaffPassword.Click += (s, e) => AdminChangeStaffPassword();

            card.Controls.Add(btnRestore);
            card.Controls.Add(btnBackup);
            card.Controls.Add(btnChangeStaffPassword);
            card.Controls.Add(btnChangePassword);
            card.Controls.Add(btnRefresh);
            card.Controls.Add(lblSettingsInfo);
            panelSettings.Controls.Add(card);
            viewHost.Controls.Add(panelSettings);
        }

        private void BuildSystemView()
        {
            panelSystem = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("System Health Monitor");
            card.Dock = DockStyle.Fill;

            var infoPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 8, 8, 0) };
            lblSysDb = AddStatusRow(infoPanel, "Database Connection", "Checking...", Theme.TextMuted, 16);
            lblSysServer = AddStatusRow(infoPanel, "Application Status", "Checking...", Theme.TextMuted, 56);
            lblSysActivity = AddStatusRow(infoPanel, "Last Transaction", "Checking...", Theme.TextMuted, 96);
            lblSysSecurity = AddStatusRow(infoPanel, "Security Status", "Checking...", Theme.TextMuted, 136);
            lblSysUptime = AddStatusRow(infoPanel, "System Uptime", "-", Theme.Primary, 176);

            var btnRefresh = DashboardBuilder.CreatePrimaryButton("Refresh System Status");
            btnRefresh.Dock = DockStyle.Bottom;
            btnRefresh.Height = 52;
            btnRefresh.Click += (s, e) => RefreshSystemOverview();

            card.Controls.Add(btnRefresh);
            card.Controls.Add(infoPanel);
            panelSystem.Controls.Add(card);
            viewHost.Controls.Add(panelSystem);
        }

        private void BuildNotificationsView()
        {
            panelNotifications = CreateFullGridView("Notifications & Alerts", out gridNotifications,
                new[] { "Type", "Message", "Related ID", "Date", "Status" }, out _notificationsEmpty);
        }

        private Panel CreateFullGridView(string title, out DataGridView grid, string[] columns, out Label emptyLabel)
        {
            emptyLabel = null;
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("");
            card.Dock = DockStyle.Fill;

            var fieldHeader = DashboardBuilder.CreateFieldNameHeader(columns);
            fieldHeader.Dock = DockStyle.Top;

            grid = DashboardBuilder.CreateGrid(columns);
            grid.ColumnHeadersVisible = false;
            DashboardBuilder.ApplyColumnFillWeights(grid);
            AccountTypeHelper.AttachFormatting(grid);

            var gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridBody.Controls.Add(grid);
            emptyLabel = ListSearchHelper.CreateEmptyOverlay(gridBody);

            var lblTitle = new Label
            {
                Text = title,
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            card.Controls.Add(gridBody);
            card.Controls.Add(fieldHeader);
            card.Controls.Add(lblTitle);

            panel.Controls.Add(card);
            viewHost.Controls.Add(panel);
            return panel;
        }

        private Panel CreatePagedGridView(string title, out DataGridView grid, string[] columns, out GridPager pager)
        {
            pager = null;
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), Visible = false };
            var card = DashboardBuilder.CreateContentCard("");
            card.Dock = DockStyle.Fill;

            var fieldHeader = DashboardBuilder.CreateFieldNameHeader(columns);
            fieldHeader.Dock = DockStyle.Top;

            grid = DashboardBuilder.CreateGrid(columns);
            grid.ColumnHeadersVisible = false;
            DashboardBuilder.ApplyColumnFillWeights(grid);
            AccountTypeHelper.AttachFormatting(grid);

            var gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            gridBody.Controls.Add(grid);
            pager = new GridPager(grid, gridBody, (start, end) => { }, AdminPageSize);

            var lblTitle = new Label
            {
                Text = title,
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            card.Controls.Add(gridBody);
            card.Controls.Add(pager.Bar);
            card.Controls.Add(fieldHeader);
            card.Controls.Add(lblTitle);

            panel.Controls.Add(card);
            viewHost.Controls.Add(panel);
            return panel;
        }

        private void LayoutSidebarNav()
        {
            if (navScroll == null || navStack == null || navButtons == null) return;

            int width = Math.Max(200, navScroll.ClientSize.Width - 4);
            navStack.Width = width;
            const int gap = 6;
            const int btnH = 38;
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

        private void LayoutStatCards()
        {
            if (statsRow == null) return;
            var cards = new[] { cardBalance, cardTransactions, cardAccounts, cardEmployees, cardUsers };
            LayoutCardRow(statsRow, cards);
        }

        private void LayoutFinanceStatCards()
        {
            if (financeStatsRow == null) return;
            // One compact row of six - frees space for Money Ownership Split.
            var cards = new[] { cardFinBalance, cardFinTodayTx, cardFinLoans, cardFinTransfers, cardFinWithdrawals, cardFinDeposits };
            int gap = 8;
            int count = cards.Length;
            int available = Math.Max(300, financeStatsRow.ClientSize.Width - gap * (count - 1));
            int cardW = Math.Max(110, available / count);
            if (cardW * count + gap * (count - 1) > financeStatsRow.ClientSize.Width)
                cardW = Math.Max(100, (financeStatsRow.ClientSize.Width - gap * (count - 1)) / count);

            int cardH = Math.Max(72, financeStatsRow.ClientSize.Height - 8);
            int x = 0;
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.SetBounds(x, 2, cardW, cardH);
                x += cardW + gap;
            }
        }

        private static void LayoutCardRow(Panel row, Panel[] cards)
        {
            int gap = 12;
            int count = cards.Length;
            int available = Math.Max(200, row.ClientSize.Width - gap * (count - 1));
            int cardW = Math.Max(120, available / count);
            // Never let total width exceed the row (prevents a hidden overflow card).
            if (cardW * count + gap * (count - 1) > row.ClientSize.Width && count > 0)
                cardW = Math.Max(100, (row.ClientSize.Width - gap * (count - 1)) / count);
            int cardH = Math.Max(110, row.ClientSize.Height - 10);
            int x = 0;
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.SetBounds(x, 4, cardW, cardH);
                x += cardW + gap;
            }
        }

        private static Label AddStatusRow(Panel parent, string label, string value, Color color, int y)
        {
            parent.Controls.Add(new Label { Text = "* " + label, Font = UiHelper.BodyFont(10F), ForeColor = Theme.TextDark, AutoSize = true, Location = new Point(8, y) });
            var valueLbl = new Label { Text = value, Font = UiHelper.BodyFont(10F, FontStyle.Bold), ForeColor = color, AutoSize = true, Location = new Point(220, y) };
            parent.Controls.Add(valueLbl);
            return valueLbl;
        }

        private void FadeView(Action work)
        {
            if (viewHost == null || viewHost.IsDisposed)
            {
                work?.Invoke();
                return;
            }

            if (fadeOverlay == null)
            {
                fadeOverlay = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(0, Theme.Navy),
                    Visible = false,
                    Enabled = false
                };
                viewHost.Controls.Add(fadeOverlay);
                fadeOverlay.BringToFront();
            }

            fadeAlpha = 80;
            fadeOverlay.BackColor = Color.FromArgb(fadeAlpha, Theme.Navy);
            fadeOverlay.Visible = true;
            fadeOverlay.BringToFront();

            work?.Invoke();

            if (fadeTimer == null)
            {
                fadeTimer = new Timer { Interval = 20 };
                fadeTimer.Tick += (s, e) =>
                {
                    fadeAlpha -= 10;
                    if (fadeAlpha <= 0)
                    {
                        fadeTimer.Stop();
                        fadeOverlay.Visible = false;
                        return;
                    }
                    fadeOverlay.BackColor = Color.FromArgb(Math.Max(0, fadeAlpha), Theme.Navy);
                };
            }

            fadeTimer.Start();
        }

        private void ShowView(string view)
        {
            FadeView(() =>
            {
                currentView = view;
                panelDashboard.Visible = view == "Dashboard";
                panelFinance.Visible = view == "Finance";
                panelUsers.Visible = view == "All Users";
                panelAccounts.Visible = view == "Accounts";
                panelTransactions.Visible = view == "Transactions";
                panelLoans.Visible = view == "Loans";
                panelCards.Visible = view == "Cards";
                panelReports.Visible = view == "Reports";
                panelAudit.Visible = view == "Audit Logs";
                panelSettings.Visible = view == "Settings";
                panelSystem.Visible = view == "System";
                panelNotifications.Visible = view == "Notifications";

                statsRow.Visible = view == "Dashboard";
                financeStatsRow.Visible = view == "Finance";
                searchPanel.Visible = view == "Dashboard" || view == "Accounts" || view == "Transactions"
                    || view == "All Users" || view == "Finance" || view == "Audit Logs"
                    || view == "Notifications" || view == "Cards" || view == "Loans";

                switch (view)
                {
                    case "Dashboard":
                        lblTopTitle.Text = "Dashboard";
                        lblTopSub.Text = $"Welcome back, {Session.FullName ?? "Admin"}";
                        LoadDashboardData();
                        break;
                    case "Finance":
                        lblTopTitle.Text = "Finance";
                        lblTopSub.Text = "Bank-internal totals (admin only)";
                        LoadFinanceData();
                        break;
                    case "All Users":
                        lblTopTitle.Text = "All Users";
                        lblTopSub.Text = "Manage users, roles, and permissions";
                        LoadUsersGrid();
                        break;
                    case "Accounts":
                        lblTopTitle.Text = "Accounts";
                        lblTopSub.Text = "Manage all bank accounts";
                        LoadAccountsGrid();
                        break;
                    case "Transactions":
                        lblTopTitle.Text = "Transactions";
                        lblTopSub.Text = "Full transaction history";
                        LoadAllTransactionsGrid();
                        break;
                    case "Loans":
                        lblTopTitle.Text = "Loans";
                        lblTopSub.Text = "Loan portfolio overview";
                        LoadLoansGrid();
                        break;
                    case "Cards":
                        lblTopTitle.Text = "Cards";
                        lblTopSub.Text = "Active account cards";
                        LoadCardsGrid();
                        break;
                    case "Reports":
                        lblTopTitle.Text = "Reports";
                        lblTopSub.Text = "Generate system reports";
                        LoadReportSummary();
                        break;
                    case "Audit Logs":
                        lblTopTitle.Text = "Audit Logs";
                        lblTopSub.Text = "Recent system activity";
                        LoadAuditGrid();
                        break;
                    case "Settings":
                        lblTopTitle.Text = "Settings";
                        lblTopSub.Text = "Session and preferences";
                        LoadSettingsInfo();
                        break;
                    case "System":
                        lblTopTitle.Text = "System";
                        lblTopSub.Text = "Live system health";
                        RefreshSystemOverview();
                        break;
                    case "Notifications":
                        lblTopTitle.Text = "Notifications";
                        lblTopSub.Text = "Pending items and alerts";
                        LoadNotificationsGrid();
                        break;
                }

                if (statsRow.Visible)
                    LayoutStatCards();
                if (financeStatsRow.Visible)
                    LayoutFinanceStatCards();

                UpdateBackButtonState();

                var activeSearch = ListSearchHelper.GetTerm(txtSearch, ListSearchHelper.DefaultPlaceholder);
                if (searchPanel.Visible && activeSearch != null)
                    ApplySearch();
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

            if (btnForward != null)
            {
                var next = _navigation.PeekForwardTarget();
                btnForward.Enabled = _navigation.CanGoForward;
                btnForward.Text = !string.IsNullOrEmpty(next) ? next + " ->" : "Forward ->";
            }
        }

        private void NavigateToView(string view)
        {
            if (!PermissionHelper.CanAccessAdminView(view))
            {
                MessageBox.Show("You do not have permission to access this section.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _navigation.Record(currentView, view);
            ShowView(view);
            SetActiveNavForView(view);
        }

        private void RefreshSystemOverview()
        {
            string dbError;
            bool dbOk = DataAccess.TestConnection(out dbError);
            var dbInfo = DatabaseConfig.GetConnectionInfo();

            void SetStatus(Label lbl, string text, Color color)
            {
                if (lbl == null) return;
                lbl.Text = text;
                lbl.ForeColor = color;
            }

            var dbText = dbOk
                ? $"Connected - {dbInfo.Database} @ {dbInfo.Server}"
                : $"Disconnected - {dbError ?? "Unable to reach database"}";
            SetStatus(lblSysDb, dbText, dbOk ? Theme.AccentGreen : Theme.AccentRed);

            SetStatus(lblSysServer, dbInfo.IsProduction ? "Live SQL Server" : "Development Mode", Theme.AccentGreen);

            var lastTx = DataAccess.GetLastTransactionTime();
            if (lastTx.HasValue)
            {
                var text = lastTx.Value.ToString("yyyy-MM-dd HH:mm");
                SetStatus(lblSysActivity, text, Theme.AccentGreen);
            }
            else
            {
                SetStatus(lblSysActivity, "No activity yet", Theme.TextMuted);
            }

            var loginCount = DataAccess.GetLoginHistoryCount();
            var security = dbOk
                ? $"{loginCount:N0} login events recorded ({dbInfo.Authentication})"
                : "Check database configuration";
            var secColor = dbOk ? Theme.AccentGreen : Theme.AccentOrange;
            SetStatus(lblSysSecurity, security, secColor);

            var uptime = DateTime.Now - Session.AppStartedAt;
            var days = Math.Max(0, uptime.Days);
            var hours = Math.Max(0, uptime.Hours);
            var mins = Math.Max(0, uptime.Minutes);
            var uptimeText = days > 0 ? $"{days} Days, {hours} Hours" : $"{hours} Hours, {mins} Minutes";
            SetStatus(lblSysUptime, uptimeText, Theme.Primary);
        }

        private void SetActiveNav(int activeIndex)
        {
            for (int i = 0; i < navButtons.Length; i++)
            {
                var active = i == activeIndex;
                navButtons[i].BackColor = active ? Theme.Primary : Color.FromArgb(28, 58, 115);
                navButtons[i].ForeColor = Color.White;
            }
        }

        private void SetActiveNavForView(string view)
        {
            if (navButtons == null) return;
            for (int i = 0; i < navButtons.Length; i++)
            {
                if (string.Equals(navButtons[i].Tag?.ToString(), view, StringComparison.OrdinalIgnoreCase))
                {
                    SetActiveNav(i);
                    return;
                }
            }
        }

        private void LoadDashboardData()
        {
            DashboardBuilder.UpdateStatCard(cardUsers, DataAccess.GetUserCount().ToString("N0"));
            DashboardBuilder.UpdateStatCard(cardEmployees, DataAccess.GetEmployeeCount().ToString("N0"));
            DashboardBuilder.UpdateStatCard(cardAccounts, DataAccess.GetAccountCount().ToString("N0"));
            DashboardBuilder.UpdateStatCard(cardTransactions, DataAccess.GetTransactionCount().ToString("N0"));
            DashboardBuilder.UpdateStatCard(cardBalance, "$" + DataAccess.GetTotalBalance().ToString("N2"));
            PopulateTransactionGrid(gridTransactions, DataAccess.GetRecentTransactions(TransactionsLimit));
            ListSearchHelper.ApplyResult(gridTransactions, _dashboardTxEmpty, gridTransactions.Rows.Count, null);
        }

        private void LoadFinanceData()
        {
            LoadFinanceSummaryCards();
            LoadMoneyDistribution();
        }

        private void LoadFinanceSummaryCards()
        {
            DashboardBuilder.UpdateStatCard(cardFinDeposits, "$" + DataAccess.GetTotalDeposits().ToString("N2"));
            DashboardBuilder.UpdateStatCard(cardFinWithdrawals, "$" + DataAccess.GetTotalWithdrawals().ToString("N2"));
            DashboardBuilder.UpdateStatCard(cardFinTransfers, "$" + DataAccess.GetTotalTransfers().ToString("N2"));
            DashboardBuilder.UpdateStatCard(cardFinLoans, "$" + DataAccess.GetTotalLoanExposure().ToString("N2"));
            DashboardBuilder.UpdateStatCard(cardFinTodayTx, DataAccess.GetTodayTransactionCount().ToString("N0"));
            DashboardBuilder.UpdateStatCard(cardFinBalance, "$" + DataAccess.GetTotalBalance().ToString("N2"));
        }

        private void LoadMoneyDistribution()
        {
            if (lblDistClientTotal == null) return;

            var dist = DataAccess.GetBankMoneyDistribution();
            decimal savings = 0, current = 0, clientTotal = 0;
            int savingsCount = 0, currentCount = 0, totalAccounts = 0;

            if (dist.Rows.Count > 0)
            {
                var row = dist.Rows[0];
                savings = Convert.ToDecimal(row["SavingsBalance"]);
                current = Convert.ToDecimal(row["CurrentBalance"]);
                clientTotal = Convert.ToDecimal(row["TotalHeld"]);
                savingsCount = Convert.ToInt32(row["SavingsAccounts"]);
                currentCount = Convert.ToInt32(row["CurrentAccounts"]);
                totalAccounts = Convert.ToInt32(row["TotalAccounts"]);
            }

            var loans = DataAccess.GetTotalLoanExposure();
            var deposits = DataAccess.GetTotalDeposits();
            var withdrawals = DataAccess.GetTotalWithdrawals();
            var netFlow = deposits - withdrawals;
            // Bank working position: money moved through the bank + loans owed to it
            var bankPosition = netFlow + loans;

            lblDistClientTotal.Text = "$" + clientTotal.ToString("N2");
            lblDistSavings.Text = $"${savings:N2}  ({savingsCount} accounts)";
            lblDistCurrent.Text = $"${current:N2}  ({currentCount} accounts)";
            lblDistAccounts.Text = $"{totalAccounts} total  *  {savingsCount} saving  *  {currentCount} current";

            lblDistLoans.Text = "$" + loans.ToString("N2");
            lblDistNetFlow.Text = (netFlow >= 0 ? "+" : "") + "$" + netFlow.ToString("N2");
            lblDistNetFlow.ForeColor = netFlow >= 0 ? Theme.AccentGreen : Theme.AccentOrange;
            lblDistBankPosition.Text = "$" + bankPosition.ToString("N2");
        }

        private void LoadUsersGrid(string filter = null)
        {
            _usersCache = DataAccess.GetAllUsersExtended();
            gridUsers.Rows.Clear();

            var rows = _usersCache.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                rows = rows.Where(r =>
                    ContainsTerm(r["UserName"], filter)
                    || ContainsTerm(r["FullName"], filter)
                    || ContainsTerm(r["Role"], filter)
                    || ContainsTerm(DataAccess.GetPermissionSummary(r["UserName"]?.ToString()), filter));
            }

            foreach (DataRow row in rows)
            {
                var username = row["UserName"]?.ToString();
                var disabled = row.Table.Columns.Contains("IsDisabled") && row["IsDisabled"] != DBNull.Value && Convert.ToBoolean(row["IsDisabled"]);
                gridUsers.Rows.Add(
                    username,
                    row["FullName"],
                    row["Role"],
                    disabled ? "Disabled" : "Active",
                    Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd"),
                    DataAccess.GetPermissionSummary(username));
            }
            gridUsers.ClearSelection();
            ListSearchHelper.ApplyResult(gridUsers, _usersEmpty, gridUsers.Rows.Count, filter);
            UpdateUsersTotalLabel(filter);
        }

        private void UpdateUsersTotalLabel(string filter = null)
        {
            if (lblUsersTotal == null) return;

            int total = _usersCache?.Rows.Count ?? DataAccess.GetUserCount();
            int shown = gridUsers?.Rows.Count ?? 0;

            if (!string.IsNullOrWhiteSpace(filter) && shown != total)
                lblUsersTotal.Text = $"Total Users: {total}  ({shown} shown)";
            else
                lblUsersTotal.Text = $"Total Users: {total}";

            if (usersToolbarRow != null)
            {
                lblUsersTotal.Location = new Point(
                    Math.Max(8, usersToolbarRow.ClientSize.Width - lblUsersTotal.Width - 4),
                    (usersToolbarRow.ClientSize.Height - lblUsersTotal.Height) / 2);
            }
        }

        private string GetSelectedUsername()
        {
            if (gridUsers?.SelectedRows == null || gridUsers.SelectedRows.Count == 0)
                return null;
            return gridUsers.SelectedRows[0].Cells[0].Value?.ToString();
        }

        private void UsersAdd()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!UserManagementForms.ShowUserEditor(this, false, null, null, "Employee", out var username, out var fullName, out var role, out var password))
                return;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please complete all required fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserPermissionSet permissions = role == "Admin" ? UserPermissionSet.AdminAll()
                : role == "Employee" ? UserPermissionSet.EmployeeDefaults()
                : UserPermissionSet.ClientDefaults();

            string accountType = null;
            if (role == "Client")
            {
                var openAccount = MessageBox.Show(
                    "Open a bank account for this client now?\n\nThey can deposit money later - the account will start at $0.00.",
                    "Client Bank Account",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);
                if (openAccount == DialogResult.Cancel)
                    return;
                if (openAccount == DialogResult.Yes)
                {
                    if (!InputDialog.Show("Client Bank Account", new[] { "Account Type" }, out var clientValues, comboBoxIndexes: new[] { 0 }, owner: this))
                        return;
                    accountType = AccountTypeHelper.Normalize(clientValues[0]);
                }
                else
                {
                    accountType = null;
                }
            }

            var accountNumber = DataAccess.AdminCreateUser(username, password, fullName, role, accountType, permissions, out var error);
            if (error != null)
            {
                MessageBox.Show(error, "Create User", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var msg = accountNumber != null
                ? $"User created successfully.\n\nUsername: {username}\nRole: Client\nAccount No: {accountNumber}\nOpening balance: $0.00"
                : role == "Client"
                    ? $"Client user created successfully.\n\nUsername: {username}\nNo bank account opened yet - use Open New Account when ready."
                    : $"User created successfully.\n\nUsername: {username}\nRole: {role}\n\nNote: {role} users only need a login - no bank account is required.";
            MessageBox.Show(msg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadUsersGrid();
            if (currentView == "Dashboard") LoadDashboardData();
        }

        private void UsersView()
        {
            var username = GetSelectedUsername();
            if (username == null)
            {
                MessageBox.Show("Select a user first.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            UserManagementForms.ShowUserDetails(this, username);
        }

        private void UsersEdit()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var username = GetSelectedUsername();
            if (username == null)
            {
                MessageBox.Show("Select a user first.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var user = DataAccess.GetUserByUsername(username);
            if (user == null) return;

            if (!UserManagementForms.ShowUserEditor(this, true, username, user["FullName"]?.ToString(), user["Role"]?.ToString(),
                out _, out var fullName, out var role, out _))
                return;

            if (!DataAccess.UpdateUser(username, fullName, role, out var error))
            {
                MessageBox.Show(error, "Edit User", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("User updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadUsersGrid();
        }

        private void UsersToggleDisable()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var username = GetSelectedUsername();
            if (username == null)
            {
                MessageBox.Show("Select a user first.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.Equals(username, Session.Username, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("You cannot disable your own account.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var disable = !DataAccess.IsUserDisabled(username);
            var action = disable ? "disable" : "enable";
            if (MessageBox.Show($"Are you sure you want to {action} user '{username}'?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (!DataAccess.SetUserDisabled(username, disable, out var error))
            {
                MessageBox.Show(error, "All Users", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoadUsersGrid();
        }

        private void UsersEditPermissions()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var username = GetSelectedUsername();
            if (username == null)
            {
                MessageBox.Show("Select a user first.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var current = DataAccess.GetUserPermissions(username);
            if (!UserManagementForms.ShowPermissionsEditor(this, username, current, out var updated))
                return;

            DataAccess.SaveUserPermissions(username, updated);
            if (string.Equals(username, Session.Username, StringComparison.OrdinalIgnoreCase))
                Session.Permissions = updated;

            MessageBox.Show("Permissions updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadUsersGrid();
        }

        private void UsersResetPassword()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var username = GetSelectedUsername();
            if (username == null)
            {
                MessageBox.Show("Select a user first.", "All Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var user = DataAccess.GetUserByUsername(username);
            var role = user?["Role"]?.ToString() ?? "";
            if (string.Equals(username, Session.Username, StringComparison.OrdinalIgnoreCase))
            {
                ChangeOwnPassword();
                return;
            }

            if (!UserManagementForms.ShowAdminPasswordReset(this, username, role, out var currentPassword, out var newPassword))
                return;

            if (!ApplyAdminPasswordChange(username, currentPassword, newPassword, role))
                return;

            MessageBox.Show($"Password for {username} ({role}) has been updated successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void AdminChangeStaffPassword()
        {
            if (!PermissionHelper.IsAdminRole() && !PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("Only administrators can change client and employee passwords.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!UserManagementForms.ShowAdminChangeStaffPassword(this, out var username, out var currentPassword, out var newPassword))
                return;

            var user = DataAccess.GetUserByUsername(username);
            var role = user?["Role"]?.ToString() ?? "";
            if (!ApplyAdminPasswordChange(username, currentPassword, newPassword, role))
                return;

            MessageBox.Show($"Password for {username} ({role}) has been updated successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ApplyAdminPasswordChange(string username, string currentPassword, string newPassword, string role)
        {
            if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                MessageBox.Show("Please fill in all password fields.", "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!DataAccess.ChangePasswordByAdmin(username, currentPassword, newPassword, out var error))
            {
                MessageBox.Show(error, "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void ChangeOwnPassword()
        {
            if (!UserManagementForms.ShowChangeOwnPassword(this, out var current, out var newPassword))
                return;

            if (!DataAccess.ChangePassword(Session.Username, current, newPassword, out var error))
            {
                MessageBox.Show(error, "Change Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("Your password has been changed successfully.", "Change Password",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyPermissionGates()
        {
            if (navButtons == null) return;
            for (int i = 0; i < navButtons.Length; i++)
            {
                var view = navButtons[i].Tag?.ToString();
                navButtons[i].Visible = PermissionHelper.CanAccessAdminView(view);
            }
            LayoutSidebarNav();
        }

        private void LoadAccountsGrid(string filter = null)
        {
            _accountsCache = DataAccess.GetAllAccounts();
            var indices = new List<int>();
            for (int i = 0; i < _accountsCache.Rows.Count; i++)
            {
                var row = _accountsCache.Rows[i];
                if (string.IsNullOrWhiteSpace(filter)
                    || ContainsTerm(row["FullName"], filter)
                    || ContainsTerm(row["AccountNumber"], filter)
                    || ContainsTerm(row["AccountType"], filter)
                    || ContainsTerm(row["Status"], filter))
                {
                    indices.Add(i);
                }
            }

            _accountsPager?.SetItems(indices, filter);
        }

        private void RenderAccountsPage(int start, int end)
        {
            if (_accountsCache == null || gridAccounts == null || _accountsPager == null) return;
            gridAccounts.Rows.Clear();
            var indices = _accountsPager.CurrentIndices;
            for (int i = start; i < end && i < indices.Count; i++)
            {
                var row = _accountsCache.Rows[indices[i]];
                gridAccounts.Rows.Add(
                    row["FullName"], row["AccountNumber"],
                    AccountTypeHelper.Normalize(row["AccountType"]?.ToString()),
                    "$" + Convert.ToDecimal(row["Balance"]).ToString("N2"), row["Status"]);
            }
        }

        private void LoadAllTransactionsGrid(string filter = null)
        {
            _allTransactionsCache = DataAccess.GetAllTransactions();
            var indices = new List<int>();
            for (int i = 0; i < _allTransactionsCache.Rows.Count; i++)
            {
                var row = _allTransactionsCache.Rows[i];
                if (string.IsNullOrWhiteSpace(filter) || TransactionRowMatchesSearch(row, filter))
                    indices.Add(i);
            }

            _transactionsPager?.SetItems(indices, filter);
        }

        private void RenderAllTransactionsPage(int start, int end)
        {
            if (_allTransactionsCache == null || gridAllTransactions == null || _transactionsPager == null) return;
            gridAllTransactions.Rows.Clear();
            var indices = _transactionsPager.CurrentIndices;
            for (int i = start; i < end && i < indices.Count; i++)
            {
                var row = _allTransactionsCache.Rows[indices[i]];
                var type = row["Type"].ToString();
                var txId = DataAccess.FormatTransactionId(row["TransactionId"]?.ToString());
                int idx = gridAllTransactions.Rows.Add(
                    txId, row["CustomerName"], row["AccountNumber"], type,
                    "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"), row["Status"],
                    row["HandledBy"], Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm"));
                var color = type == "Deposit" ? Theme.AccentGreen : type == "Withdraw" ? Theme.AccentOrange : Theme.Primary;
                gridAllTransactions.Rows[idx].Cells[3].Style.ForeColor = color;
                gridAllTransactions.Rows[idx].Cells[4].Style.ForeColor = color;
            }
        }

        private static bool TransactionRowMatchesSearch(DataRow row, string filter)
        {
            return ContainsTerm(row["CustomerName"], filter)
                || ContainsTerm(row["AccountNumber"], filter)
                || ContainsTerm(row["TransactionId"], filter)
                || ContainsTerm(row["HandledBy"], filter)
                || ContainsTerm(row["Type"], filter)
                || ContainsTerm(row["Status"], filter);
        }

        private void LoadLoansGrid(string filter = null)
        {
            _loanDataCache = DataAccess.GetAllLoans();
            FilterLoansGrid(filter);
        }

        private void FilterLoansGrid(string filter = null)
        {
            if (gridLoans == null) return;

            gridLoans.Rows.Clear();
            if (_loanDataCache == null) return;

            var term = filter;
            if (string.IsNullOrWhiteSpace(term))
                term = null;

            IEnumerable<DataRow> rows = _loanDataCache.AsEnumerable();
            if (!string.IsNullOrEmpty(term))
            {
                rows = rows.Where(r => LoanRowMatchesSearch(r, term));
            }

            foreach (DataRow row in rows)
            {
                var status = row["Status"]?.ToString() ?? "";
                int idx = gridLoans.Rows.Add(
                    row["LoanId"],
                    row["ClientName"],
                    row["AccountNumber"],
                    "$" + Convert.ToDecimal(row["LoanAmount"]).ToString("N2"),
                    "$" + Convert.ToDecimal(row["PaidAmount"]).ToString("N2"),
                    "$" + Convert.ToDecimal(row["RemainingBalance"]).ToString("N2"),
                    status,
                    Convert.ToDateTime(row["DueDate"]).ToString("yyyy-MM-dd"),
                    DataAccess.FormatGuarantorCollateral(row["Guarantor"], row["Collateral"]));

                var statusColor = GetLoanStatusColor(status);
                gridLoans.Rows[idx].Cells[6].Style.ForeColor = statusColor;
                gridLoans.Rows[idx].Cells[6].Style.Font = UiHelper.BodyFont(9F, FontStyle.Bold);
            }
            gridLoans.ClearSelection();
            ListSearchHelper.ApplyResult(gridLoans, _loansEmpty, gridLoans.Rows.Count, term);
        }

        private static bool LoanRowMatchesSearch(DataRow row, string term)
        {
            return ContainsTerm(row["LoanId"], term)
                || ContainsTerm(row["ClientName"], term)
                || ContainsTerm(row["AccountNumber"], term)
                || ContainsTerm(row["Status"], term)
                || ContainsTerm(row["Guarantor"], term)
                || ContainsTerm(row["Collateral"], term)
                || ContainsTerm(DataAccess.FormatGuarantorCollateral(row["Guarantor"], row["Collateral"]), term)
                || ContainsTerm(Convert.ToDecimal(row["LoanAmount"]).ToString("N2"), term)
                || ContainsTerm(Convert.ToDecimal(row["PaidAmount"]).ToString("N2"), term)
                || ContainsTerm(Convert.ToDecimal(row["RemainingBalance"]).ToString("N2"), term)
                || ContainsTerm(Convert.ToDateTime(row["DueDate"]).ToString("yyyy-MM-dd"), term);
        }

        private static bool ContainsTerm(object value, string term)
        {
            return (value?.ToString() ?? "").IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Color GetLoanStatusColor(string status)
        {
            if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                return Theme.AccentGreen;
            if (string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase))
                return Theme.AccentRed;
            if (string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
                return Theme.AccentOrange;
            if (string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase))
                return Theme.TextMuted;
            return Theme.Primary;
        }

        private void LoadCardsGrid(string filter = null)
        {
            _cardsCache = DataAccess.GetAllAccounts();
            gridCards.Rows.Clear();

            var rows = _cardsCache.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(filter))
            {
                rows = rows.Where(r =>
                    ContainsTerm(r["FullName"], filter)
                    || ContainsTerm(r["AccountNumber"], filter)
                    || ContainsTerm(r["AccountType"], filter)
                    || ContainsTerm(r["Status"], filter));
            }

            foreach (DataRow row in rows)
            {
                gridCards.Rows.Add(
                    row["FullName"], row["AccountNumber"],
                    AccountTypeHelper.Normalize(row["AccountType"]?.ToString()),
                    row["Status"], "$" + Convert.ToDecimal(row["Balance"]).ToString("N2"));
            }
            gridCards.ClearSelection();
            ListSearchHelper.ApplyResult(gridCards, _cardsEmpty, gridCards.Rows.Count, filter);
        }

        private void LoadAuditGrid(string filter = null)
        {
            gridAudit.Rows.Clear();
            var entries = new List<Tuple<DateTime, string, string, string, string, string>>();

            foreach (DataRow row in DataAccess.GetRecentLoginHistory(100).Rows)
            {
                var success = row["Success"] != DBNull.Value && Convert.ToBoolean(row["Success"]);
                entries.Add(Tuple.Create(
                    Convert.ToDateTime(row["CreatedAt"]),
                    "Login",
                    row["UserName"]?.ToString() ?? "",
                    success ? "Success" : "Failed",
                    row["FailureReason"]?.ToString() ?? (success ? "Authenticated" : ""),
                    row["ClientMachine"]?.ToString() ?? ""));
            }

            foreach (DataRow row in DataAccess.GetRecentAuditLogs(100).Rows)
            {
                entries.Add(Tuple.Create(
                    Convert.ToDateTime(row["CreatedAt"]),
                    row["Category"]?.ToString() ?? "General",
                    row["UserName"]?.ToString() ?? "",
                    row["Action"]?.ToString() ?? "",
                    row["Details"]?.ToString() ?? "",
                    ""));
            }

            var ordered = entries.OrderByDescending(e => e.Item1).Take(200);
            if (!string.IsNullOrWhiteSpace(filter))
            {
                ordered = ordered.Where(e =>
                    ContainsTerm(e.Item1.ToString("yyyy-MM-dd HH:mm"), filter)
                    || ContainsTerm(e.Item2, filter)
                    || ContainsTerm(e.Item3, filter)
                    || ContainsTerm(e.Item4, filter)
                    || ContainsTerm(e.Item5, filter)
                    || ContainsTerm(e.Item6, filter));
            }

            foreach (var entry in ordered)
            {
                gridAudit.Rows.Add(
                    entry.Item1.ToString("yyyy-MM-dd HH:mm"),
                    entry.Item2, entry.Item3, entry.Item4, entry.Item5, entry.Item6);
            }

            gridAudit.ClearSelection();
            ListSearchHelper.ApplyResult(gridAudit, _auditEmpty, gridAudit.Rows.Count, filter);
        }

        private void LoadNotificationsGrid(string filter = null)
        {
            gridNotifications.Rows.Clear();
            var pending = DataAccess.GetRecentTransactions(50).AsEnumerable()
                .Where(r => (r["Status"]?.ToString() ?? "").Equals("Pending", StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(filter))
            {
                pending = pending.Where(r =>
                    ContainsTerm(r["Type"], filter)
                    || ContainsTerm(r["TransactionId"], filter)
                    || ContainsTerm(r["CustomerName"], filter)
                    || ContainsTerm(r["Status"], filter));
            }

            foreach (DataRow row in pending)
            {
                gridNotifications.Rows.Add(
                    "Transaction", $"Pending {row["Type"]} requires review",
                    DataAccess.FormatTransactionId(row["TransactionId"]?.ToString()),
                    Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm"),
                    row["Status"]);
            }

            if (gridNotifications.Rows.Count == 0 && string.IsNullOrWhiteSpace(filter))
            {
                gridNotifications.Rows.Add("System", "All transactions are up to date", "-",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm"), "OK");
            }
            gridNotifications.ClearSelection();
            ListSearchHelper.ApplyResult(gridNotifications, _notificationsEmpty, gridNotifications.Rows.Count, filter);
        }

        private void LoadReportSummary()
        {
            lblReportSummary.Text =
                "TRUSTBANK MANAGEMENT SYSTEM - SUMMARY\r\n" +
                $"Generated preview: {DateTime.Now:yyyy-MM-dd HH:mm}\r\n" +
                $"Administrator: {Session.FullName}\r\n\r\n" +
                $"Total Users:         {DataAccess.GetUserCount():N0}\r\n" +
                $"Total Accounts:      {DataAccess.GetAccountCount():N0}\r\n" +
                $"Total Transactions:  {DataAccess.GetTransactionCount():N0}\r\n" +
                $"Total Balance:       ${DataAccess.GetTotalBalance():N2}\r\n" +
                $"Pending Items:       {DataAccess.GetPendingTransactionCount():N0}\r\n" +
                $"Database Status:     {(DataAccess.TestConnection() ? "Connected" : "Disconnected")}\r\n\r\n" +
                "Click the button below to save this report as a text file.";
        }

        private void LoadSettingsInfo()
        {
            lblSettingsInfo.Text =
                $"Logged-in User\r\n" +
                $"------------------------------\r\n" +
                $"Full Name:     {Session.FullName ?? "Admin"}\r\n" +
                $"Username:      {Session.Username ?? "admin"}\r\n" +
                $"Role:          {Session.Role ?? "Admin"}\r\n" +
                $"Session Start: {Session.AppStartedAt:yyyy-MM-dd HH:mm}\r\n" +
                $"Idle Timeout:  {SecurityPolicy.SessionTimeoutMinutes} minutes\r\n" +
                $"Lockout:       {SecurityPolicy.MaxFailedLogins} fails / {SecurityPolicy.LockoutMinutes} min\r\n" +
                $"Approval >=:    {SecurityPolicy.LargeAmountApprovalThreshold:C}\r\n\r\n" +
                $"Application\r\n" +
                $"------------------------------\r\n" +
                $"Edition:       Training Edition (Phase 2)\r\n" +
                $"Version:       TrustBank v1.2\r\n" +
                $"Database:      {DatabaseConfig.GetConnectionInfo().DisplayName}\r\n" +
                $"Passwords:     PBKDF2 hashed\r\n\r\n" +
                $"Admin Tools\r\n" +
                $"------------------------------\r\n" +
                $"* Backup / Restore database\r\n" +
                $"* Change passwords (policy: {SecurityPolicy.MinPasswordLength}+ chars, letter+number)\r\n" +
                $"* Reports -> pending approvals & statements";
        }

        private void BackupDatabaseNow()
        {
            using (var dlg = new SaveFileDialog
            {
                Filter = "SQL Backup (*.bak)|*.bak",
                FileName = $"TrustBank_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (DataAccess.BackupDatabase(dlg.FileName, out var error))
                    MessageBox.Show(this, "Backup saved:\r\n" + dlg.FileName, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(this, error, "Backup Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreDatabaseBackup()
        {
            using (var dlg = new OpenFileDialog { Filter = "SQL Backup (*.bak)|*.bak" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var confirm = MessageBox.Show(this,
                    "Restore will replace the current TrustBank database.\r\nContinue?",
                    "Confirm Restore", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirm != DialogResult.Yes) return;

                if (DataAccess.RestoreDatabase(dlg.FileName, out var error))
                    MessageBox.Show(this, "Restore completed. Restart TrustBank to refresh all screens.", "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(this, error, "Restore Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PrintSelectedAccountStatement()
        {
            var account = InputDialog.Show("Enter account number:", "Account Statement");
            if (string.IsNullOrWhiteSpace(account)) return;
            var row = DataAccess.GetAccountByNumber(account.Trim());
            if (row == null)
            {
                MessageBox.Show(this, "Account not found.", "Statement", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var choice = MessageBox.Show(this,
                "Yes = Print\r\nNo = Save as text file\r\nCancel = Abort",
                "Account Statement", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            var name = row["FullName"]?.ToString() ?? account;
            if (choice == DialogResult.Yes)
                StatementPrinter.PrintAccountStatement(account.Trim(), name);
            else if (choice == DialogResult.No)
                StatementPrinter.SaveAccountStatement(account.Trim(), name);
        }

        private void ReviewPendingApprovals()
        {
            var pending = DataAccess.GetPendingApprovals();
            if (pending.Rows.Count == 0)
            {
                MessageBox.Show(this, "No pending approval requests.", "Approvals", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Pending large-amount requests:");
            sb.AppendLine();
            foreach (System.Data.DataRow r in pending.Rows)
            {
                sb.AppendLine($"{r["RequestId"]}: {r["OperationType"]} {Convert.ToDecimal(r["Amount"]):C} on {r["AccountNumber"]} by {r["RequestedBy"]}");
            }
            sb.AppendLine();
            sb.AppendLine("Enter a RequestId to review:");

            var id = InputDialog.Show(sb.ToString(), "Approvals");
            if (string.IsNullOrWhiteSpace(id)) return;

            var decision = MessageBox.Show(this, "Approve this request?\r\nYes = Approve, No = Reject", "Review",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (decision == DialogResult.Cancel) return;

            if (!DataAccess.ReviewApproval(id.Trim(), decision == DialogResult.Yes, null, out var error))
                MessageBox.Show(this, error, "Approvals", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                MessageBox.Show(this, decision == DialogResult.Yes ? "Approved and posted." : "Rejected.", "Approvals",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void PopulateTransactionGrid(DataGridView grid, DataTable data, bool includeHandler = false)
        {
            grid.Rows.Clear();
            grid.ColumnHeadersVisible = false;
            foreach (DataRow row in data.Rows)
            {
                var type = row["Type"].ToString();
                var txId = DataAccess.FormatTransactionId(row["TransactionId"]?.ToString());
                int idx;
                if (includeHandler)
                {
                    idx = grid.Rows.Add(
                        txId, row["CustomerName"], row["AccountNumber"], type,
                        "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"), row["Status"],
                        row["HandledBy"], Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm"));
                }
                else
                {
                    idx = grid.Rows.Add(
                        txId, row["CustomerName"], row["AccountNumber"], type,
                        "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"), row["Status"],
                        Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm"));
                }
                var color = type == "Deposit" ? Theme.AccentGreen : type == "Withdraw" ? Theme.AccentOrange : Theme.Primary;
                grid.Rows[idx].Cells[3].Style.ForeColor = color;
                grid.Rows[idx].Cells[4].Style.ForeColor = color;
            }
            grid.ClearSelection();
        }

        private void GridTransactions_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var grid = (DataGridView)sender;
            var row = grid.Rows[e.RowIndex];
            var accountNumber = row.Cells.Cast<DataGridViewCell>()
                .FirstOrDefault(c => c.OwningColumn.Name == "Account No." || c.OwningColumn.HeaderText == "Account No.")?.Value?.ToString()
                ?? row.Cells.Cast<DataGridViewCell>()
                .FirstOrDefault(c => c.OwningColumn.HeaderText.Contains("Account"))?.Value?.ToString();
            var customerName = row.Cells.Cast<DataGridViewCell>()
                .FirstOrDefault(c => c.OwningColumn.Name == "Customer Name" || c.OwningColumn.HeaderText == "Customer Name")?.Value?.ToString()
                ?? row.Cells.Cast<DataGridViewCell>()
                .FirstOrDefault(c => c.OwningColumn.HeaderText.Contains("Customer"))?.Value?.ToString();
            ShowCustomerDetails(customerName, accountNumber);
        }

        private void ShowCustomerDetails(string customerName, string accountNumber)
        {
            var account = DataAccess.GetAccountByNumber(accountNumber);
            if (account == null)
            {
                MessageBox.Show("Account not found.", "Customer Details", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var user = DataAccess.GetUserByFullName(customerName);
            var txs = DataAccess.GetCustomerTransactions(accountNumber, TransactionsLimit);

            var txLines = txs.Rows.Count == 0
                ? "No transactions found."
                : string.Join(Environment.NewLine, txs.AsEnumerable().Select(r =>
                    $"  * {r["Type"]}  ${Convert.ToDecimal(r["Amount"]):N2}  |  {r["Status"]}  |  {Convert.ToDateTime(r["CreatedAt"]):yyyy-MM-dd HH:mm}  |  by {r["HandledBy"]}"));

            var details =
                $"CUSTOMER PROFILE\n" +
                $"---------------------------------\n" +
                $"Full Name:      {account["FullName"]}\n" +
                $"Account No:     {account["AccountNumber"]}\n" +
                $"Account Type:   {AccountTypeHelper.Normalize(account["AccountType"]?.ToString())}\n" +
                $"Balance:        ${Convert.ToDecimal(account["Balance"]):N2}\n" +
                $"Status:         {account["Status"]}\n\n" +
                $"LOGIN INFO\n" +
                $"---------------------------------\n" +
                $"Username:       {(user != null ? user["UserName"] : "N/A")}\n" +
                $"Role:           {(user != null ? user["Role"] : "N/A")}\n" +
                $"Registered:     {(user != null ? Convert.ToDateTime(user["CreatedAt"]).ToString("yyyy-MM-dd") : "N/A")}\n\n" +
                $"RECENT TRANSACTIONS\n" +
                $"---------------------------------\n" +
                txLines;

            MessageBox.Show(details, $"Customer Details - {customerName}", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Nav_Click(object sender, EventArgs e)
        {
            var btn = (Button)sender;
            var text = btn.Tag?.ToString() ?? btn.Text.Trim();
            if (text == "Logout")
            {
                BtnLogout_Click(sender, e);
                return;
            }
            if (!PermissionHelper.CanAccessAdminView(text))
            {
                MessageBox.Show("You do not have permission to access this section.", "Access Denied",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            NavigateToView(text);
        }

        private void GenerateReport()
        {
            var report =
                "TRUSTBANK MANAGEMENT SYSTEM - SUMMARY REPORT\r\n" +
                $"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}\r\n" +
                $"Administrator: {Session.FullName}\r\n" +
                "----------------------------------------\r\n" +
                $"Total Users:         {DataAccess.GetUserCount():N0}\r\n" +
                $"Total Accounts:      {DataAccess.GetAccountCount():N0}\r\n" +
                $"Total Transactions:  {DataAccess.GetTransactionCount():N0}\r\n" +
                $"Total Balance:       ${DataAccess.GetTotalBalance():N2}\r\n" +
                $"Pending Items:       {DataAccess.GetPendingTransactionCount():N0}\r\n" +
                $"Database Status:     {(DataAccess.TestConnection() ? "Connected" : "Disconnected")}\r\n";

            using (var dlg = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt",
                FileName = $"TrustBank_Report_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    System.IO.File.WriteAllText(dlg.FileName, report);
                    MessageBox.Show($"Report saved to:\n{dlg.FileName}", "Report Generated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void ApplySearch()
        {
            var term = ListSearchHelper.GetTerm(txtSearch, ListSearchHelper.DefaultPlaceholder);

            switch (currentView)
            {
                case "Dashboard":
                    if (term == null) LoadDashboardData();
                    else FilterDashboardTransactions(term);
                    break;
                case "Accounts":
                    LoadAccountsGrid(term);
                    break;
                case "Transactions":
                    LoadAllTransactionsGrid(term);
                    break;
                case "All Users":
                    LoadUsersGrid(term);
                    break;
                case "Loans":
                    LoadLoansGrid(term);
                    break;
                case "Audit Logs":
                    LoadAuditGrid(term);
                    break;
                case "Notifications":
                    LoadNotificationsGrid(term);
                    break;
                case "Cards":
                    LoadCardsGrid(term);
                    break;
            }
        }

        private void FilterDashboardTransactions(string term)
        {
            var rows = DataAccess.GetRecentTransactions(TransactionsLimit).AsEnumerable()
                .Where(r => TransactionRowMatchesSearch(r, term));
            var filtered = DataAccess.GetRecentTransactions(1).Clone();
            foreach (DataRow row in rows)
                filtered.ImportRow(row);
            PopulateTransactionGrid(gridTransactions, filtered);
            ListSearchHelper.ApplyResult(gridTransactions, _dashboardTxEmpty, filtered.Rows.Count, term);
        }

        private void AddNewUser()
        {
            if (!PermissionHelper.CanAccess("UserManagement"))
            {
                MessageBox.Show("You do not have permission to manage users.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UsersAdd();
        }

        private void AddClient()
        {
            var clientOptions = DataAccess.GetClientUserDisplayOptions();
            if (clientOptions.Length == 0)
            {
                MessageBox.Show("No client users found. Create a client user first.", "Open New Account",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var autoAccount = DataAccess.GenerateUniqueAccountNumber();
            if (!InputDialog.Show("Open New Account",
                new[] { "Account For (Client)", "Account Number (auto)", "Account Type" },
                out var values,
                comboBoxIndexes: new[] { 0, 2 },
                comboOptions: new[] { clientOptions, null, AccountTypeHelper.Options },
                readOnlyIndexes: new[] { 1 },
                defaultValues: new[] { clientOptions[0], autoAccount, "Savings" },
                owner: this))
                return;

            if (!DataAccess.TryParseClientUserDisplay(values[0], out _, out var fullName))
            {
                MessageBox.Show("Please select a client from the dropdown.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var type = AccountTypeHelper.Normalize(values[2]);

            var accountNumber = DataAccess.OpenAdditionalAccount(fullName, type, out var error);
            if (error != null && accountNumber == null)
            {
                MessageBox.Show(error, "Open New Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (currentView == "Dashboard") LoadDashboardData();
            else ShowView(currentView);
            MessageBox.Show($"Account {accountNumber} created for {fullName}.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void GridUsers_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var colName = gridUsers.Columns[e.ColumnIndex].Name;
            if (colName != "Deposit" && colName != "Withdraw" && colName != "Transfer") return;

            var username = gridUsers.Rows[e.RowIndex].Cells["Username"].Value?.ToString();
            if (string.IsNullOrEmpty(username)) return;

            if (colName == "Deposit") UserQuickDeposit(username);
            else if (colName == "Withdraw") UserQuickWithdraw(username);
            else UserQuickTransfer(username);
        }

        private DataRow GetUserAccountOrWarn(string username)
        {
            var account = DataAccess.GetPrimaryAccountForUser(username);
            if (account != null) return account;

            MessageBox.Show(
                "This user has no linked bank account. Link an account with the same full name first.",
                "No Account",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return null;
        }

        private void UserQuickDeposit(string username)
        {
            if (!PermissionHelper.CanAccess("Deposits") && !PermissionHelper.CanAccess("Finance"))
            {
                MessageBox.Show("You do not have permission for deposits.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var account = GetUserAccountOrWarn(username);
            if (account == null) return;

            if (!decimal.TryParse(InputDialog.Show("Amount", "Deposit - " + username, "0"), out var amount) || amount <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.", "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var acctNo = account["AccountNumber"].ToString();
            if (!DataAccess.ProcessDeposit(acctNo, amount, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show($"Deposit of ${amount:N2} completed for {username}.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAfterUserTransaction();
        }

        private void UserQuickWithdraw(string username)
        {
            if (!PermissionHelper.CanAccess("Withdrawals") && !PermissionHelper.CanAccess("Finance"))
            {
                MessageBox.Show("You do not have permission for withdrawals.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var account = GetUserAccountOrWarn(username);
            if (account == null) return;

            if (!decimal.TryParse(InputDialog.Show("Amount", "Withdraw - " + username, "0"), out var amount) || amount <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var acctNo = account["AccountNumber"].ToString();
            if (!DataAccess.ProcessWithdraw(acctNo, amount, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show($"Withdrawal of ${amount:N2} completed for {username}.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAfterUserTransaction();
        }

        private void UserQuickTransfer(string username)
        {
            if (!PermissionHelper.CanAccess("Transfers") && !PermissionHelper.CanAccess("Finance"))
            {
                MessageBox.Show("You do not have permission for transfers.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var account = GetUserAccountOrWarn(username);
            if (account == null) return;

            var srcAcct = account["AccountNumber"].ToString();
            if (!InputDialog.Show("Transfer - " + username, new[]
            {
                "Source Account",
                "Destination Account",
                "Amount"
            }, out var values, defaultValues: new[] { srcAcct, "", "0" }, readOnlyIndexes: new[] { 0 }))
                return;

            var dstAcct = values[1]?.Trim();
            if (!decimal.TryParse(values[2], out var amount) || amount <= 0 || string.IsNullOrEmpty(dstAcct))
            {
                MessageBox.Show("Enter a valid destination account and an amount greater than zero.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!DataAccess.ProcessTransfer(srcAcct, dstAcct, amount, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            MessageBox.Show($"Transfer of ${amount:N2} completed for {username}.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAfterUserTransaction();
        }

        private void RefreshAfterUserTransaction()
        {
            if (currentView == "All Users") LoadUsersGrid();
            if (currentView == "Dashboard") LoadDashboardData();
            if (currentView == "Finance") LoadFinanceData();
            if (currentView == "Accounts") LoadAccountsGrid();
            if (currentView == "Transactions") LoadAllTransactionsGrid();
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

            if (!PermissionHelper.CanAccessAdminView(target))
                target = "Dashboard";

            ShowView(target);
            SetActiveNavForView(target);
            _navigation.EndNavigation();
            UpdateBackButtonState();
        }

        private void BtnForward_Click(object sender, EventArgs e)
        {
            var target = _navigation.GoForward(currentView);
            if (string.IsNullOrEmpty(target))
            {
                _navigation.EndNavigation();
                UpdateBackButtonState();
                return;
            }

            if (!PermissionHelper.CanAccessAdminView(target))
            {
                _navigation.EndNavigation();
                UpdateBackButtonState();
                return;
            }

            ShowView(target);
            SetActiveNavForView(target);
            _navigation.EndNavigation();
            UpdateBackButtonState();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            LoginForm.ReturnFromDashboard(this, logout: true);
        }
    }
}


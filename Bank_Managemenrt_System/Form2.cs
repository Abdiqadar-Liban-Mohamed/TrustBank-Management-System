using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.Sqlite;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;

namespace Bank_Managemenrt_System
{
    public partial class Form2 : Form
    {
        private Panel sidebar, mainArea, statsRow, brandHeader;
        private Panel cardServed, cardDeposits, cardWithdrawals;
        private DataGridView gridTransactions;
        private Panel statusBar, paginationBar, gridBody, fieldHeaderBar;
        private Label lblEmptyTransactions, lblTxTitle;
        private DateTimePicker dtpFilter;
        private CheckBox chkAllDates;
        private ComboBox cmbTypeFilter;
        private TextBox txtSearch;
        private TextBox txtCustomerSearch;
        private Button btnCustomerSearch;
        private Panel fadeOverlay;
        private Timer fadeTimer;
        private int fadeAlpha;
        private Label lblPageInfo;
        private Button btnPrevPage, btnNextPage;
        private List<DataRow> _filteredRows = new List<DataRow>();
        private int _currentPage = 1;
        private const int PageSize = 10;
        private string _selectedAccountNumber = "";

        public Form2()
        {
            InitializeComponent();
            BuildUi();
            LoadData();
            WindowState = FormWindowState.Maximized;
            SessionGuard.Attach(this);
        }

        private void BuildUi()
        {
            BackColor = Theme.PageBg;
            Text = "TrustBank Employee Dashboard";

            sidebar = DashboardBuilder.CreateSidebar(280);
            brandHeader = DashboardBuilder.CreateBrandHeader(sidebar, "Employee Dashboard");
            brandHeader.Dock = DockStyle.None;

            var navScroll = new Panel { AutoScroll = true, BackColor = Color.Transparent };
            var navStack = new Panel { Location = new Point(0, 0), BackColor = Color.Transparent };
            var menuItems = new (string text, EventHandler handler, Color accent, bool filled)[]
            {
                ("New Customer", (s, e) => AddCustomer(), Theme.AccentGreen, true),
                ("Open Account", (s, e) => OpenAccount(), Theme.PrimaryLight, false),
                ("Deposit", BtnDeposit_Click, Theme.AccentGreen, false),
                ("Withdraw", BtnWithdraw_Click, Theme.AccentOrange, false),
                ("Transfer Money", BtnTransfer_Click, Theme.Primary, false),
                ("Individual Report", (s, e) => GenerateIndividualReport(), Theme.AccentPurple, false),
                ("Transaction History", (s, e) => LoadData(), Theme.PrimaryLight, false),
                ("Change Password", (s, e) => ChangeOwnPassword(), Theme.AccentOrange, false)
            };
            var navBtns = new Button[menuItems.Length];
            for (int i = 0; i < menuItems.Length; i++)
            {
                var (text, handler, accent, filled) = menuItems[i];
                var btn = DashboardBuilder.CreateEmployeeNavButton(text, accent, filled);
                btn.Tag = text;
                btn.Dock = DockStyle.None;
                btn.Click += handler;
                navBtns[i] = btn;
                navStack.Controls.Add(btn);
            }
            navScroll.Controls.Add(navStack);

            ApplyEmployeePermissionGates(navStack);

            var navDivider = new Panel { Height = 1, BackColor = Color.FromArgb(40, 80, 140) };
            var logoutFooter = DashboardBuilder.CreateLogoutFooter(BtnLogout_Click);
            logoutFooter.Dock = DockStyle.None;

            void LayoutSidebar()
            {
                int w = sidebar.ClientSize.Width;
                int pad = 10;
                int headerH = 100;
                int footerH = 58;
                int topGap = 10;

                brandHeader.SetBounds(0, 0, w, headerH);

                int navTop = headerH + topGap;
                int navH = Math.Max(120, sidebar.ClientSize.Height - navTop - footerH - 8);
                navScroll.SetBounds(pad, navTop, w - pad * 2, navH);
                navDivider.SetBounds(pad, headerH + 4, w - pad * 2, 1);
                logoutFooter.SetBounds(pad, sidebar.ClientSize.Height - footerH, w - pad * 2, footerH - 4);

                int width = Math.Max(200, navScroll.ClientSize.Width);
                int btnW = width - 4;
                navStack.Width = width;
                const int gap = 10;
                const int btnH = 42;
                int y = 6;

                foreach (var btn in navBtns)
                {
                    btn.SetBounds(2, y, btnW, btnH);
                    y += btnH + gap;
                }
                navStack.Height = y + 4;
                navScroll.AutoScrollMinSize = new Size(0, navStack.Height);
                navScroll.AutoScrollPosition = new Point(0, 0);
            }

            navScroll.Resize += (s, e) => LayoutSidebar();
            sidebar.Resize += (s, e) => LayoutSidebar();
            Load += (s, e) => LayoutSidebar();

            sidebar.Controls.Add(navScroll);
            sidebar.Controls.Add(navDivider);
            sidebar.Controls.Add(logoutFooter);
            sidebar.Controls.Add(brandHeader);

            mainArea = DashboardBuilder.CreateMainArea();
            var topBar = DashboardBuilder.CreateTopBar("Employee Dashboard", $"Welcome, {Session.FullName ?? "Employee"}");

            // Top-right customer search (replaces sidebar button).
            var customerSearchWrap = new Panel
            {
                Size = new Size(320, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.White,
                Padding = new Padding(10, 7, 44, 7)
            };
            DashboardBuilder.ApplyRounded(customerSearchWrap, 8);

            txtCustomerSearch = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(10F),
                ForeColor = Theme.TextMuted,
                Text = "Search account number..."
            };
            txtCustomerSearch.GotFocus += (s, e) =>
            {
                if (txtCustomerSearch.Text == "Search account number...")
                {
                    txtCustomerSearch.Text = "";
                    txtCustomerSearch.ForeColor = Theme.TextDark;
                }
            };
            txtCustomerSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtCustomerSearch.Text))
                {
                    txtCustomerSearch.Text = "Search account number...";
                    txtCustomerSearch.ForeColor = Theme.TextMuted;
                }
            };
            txtCustomerSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                RunCustomerSearch();
            };

            btnCustomerSearch = new Button
            {
                Text = "",
                Size = new Size(36, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnCustomerSearch.FlatAppearance.BorderSize = 0;
            btnCustomerSearch.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 244, 255);
            btnCustomerSearch.Click += (s, e) => RunCustomerSearch();

            customerSearchWrap.Controls.Add(txtCustomerSearch);
            topBar.Controls.Add(customerSearchWrap);
            topBar.Controls.Add(btnCustomerSearch);
            topBar.Resize += (s, e) =>
            {
                customerSearchWrap.Location = new Point(topBar.Width - customerSearchWrap.Width - 8, 18);
                btnCustomerSearch.Location = new Point(customerSearchWrap.Right - 38, customerSearchWrap.Top + 4);
            };
            customerSearchWrap.Location = new Point(topBar.Width - customerSearchWrap.Width - 8, 18);
            btnCustomerSearch.Location = new Point(customerSearchWrap.Right - 38, customerSearchWrap.Top + 4);

            statsRow = new Panel { Dock = DockStyle.Top, Height = 130, Padding = new Padding(0, 0, 0, 8) };
            cardServed = DashboardBuilder.CreateStatCard("Customers Served", "0", Theme.Primary, "", "Today");
            cardDeposits = DashboardBuilder.CreateStatCard("Today's Deposits", "$0", Theme.AccentGreen, "v", "Total Amount");
            cardWithdrawals = DashboardBuilder.CreateStatCard("Today's Withdrawals", "$0", Theme.AccentOrange, "^", "Total Amount");
            foreach (var c in new[] { cardServed, cardDeposits, cardWithdrawals })
            {
                c.Dock = DockStyle.None;
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                statsRow.Controls.Add(c);
            }
            statsRow.Resize += (s, e) => LayoutStatCards();
            LayoutStatCards();

            var txCard = DashboardBuilder.CreateContentCard("");
            txCard.Dock = DockStyle.Fill;

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(0, 4, 0, 4) };
            var lblDateFilter = new Label
            {
                Text = "Date",
                AutoSize = true,
                Font = UiHelper.BodyFont(8.5F, FontStyle.Bold),
                ForeColor = Theme.TextMuted
            };
            dtpFilter = new DateTimePicker
            {
                Width = 140,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today,
                Font = UiHelper.BodyFont(9F)
            };
            var lblTypeFilter = new Label
            {
                Text = "Transaction Type",
                AutoSize = true,
                Font = UiHelper.BodyFont(8.5F, FontStyle.Bold),
                ForeColor = Theme.TextMuted
            };
            cmbTypeFilter = new ComboBox
            {
                Width = 150,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiHelper.BodyFont(9F)
            };
            cmbTypeFilter.Items.AddRange(new object[] { "All Transactions", "Deposit", "Withdraw", "Transfer" });
            cmbTypeFilter.SelectedIndex = 0;

            var lblSearchFilter = new Label
            {
                Text = "Search",
                AutoSize = true,
                Font = UiHelper.BodyFont(8.5F, FontStyle.Bold),
                ForeColor = Theme.TextMuted
            };
            var searchWrap = new Panel { Width = 200, Height = 32, BackColor = Color.White, Padding = new Padding(10, 6, 10, 6) };
            txtSearch = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Text = "Search..."
            };
            txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "Search...") { txtSearch.Text = ""; txtSearch.ForeColor = Theme.TextDark; } };
            txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Search..."; txtSearch.ForeColor = Theme.TextMuted; } };
            txtSearch.TextChanged += (s, e) => { if (txtSearch.Focused || txtSearch.Text != "Search...") ApplyFilters(); };
            searchWrap.Controls.Add(txtSearch);
            DashboardBuilder.ApplyRounded(searchWrap, 6);

            dtpFilter.ValueChanged += (s, e) => { if (!chkAllDates.Checked) ApplyFilters(); };

            chkAllDates = new CheckBox
            {
                Text = "All dates",
                AutoSize = true,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Checked = true
            };
            chkAllDates.CheckedChanged += (s, e) =>
            {
                dtpFilter.Enabled = !chkAllDates.Checked;
                ApplyFilters();
            };
            dtpFilter.Enabled = false;

            cmbTypeFilter.SelectedIndexChanged += (s, e) => ApplyFilters();

            toolbar.Controls.Add(chkAllDates);
            toolbar.Controls.Add(searchWrap);
            toolbar.Controls.Add(lblSearchFilter);
            toolbar.Controls.Add(cmbTypeFilter);
            toolbar.Controls.Add(lblTypeFilter);
            toolbar.Controls.Add(dtpFilter);
            toolbar.Controls.Add(lblDateFilter);
            toolbar.Resize += (s, e) =>
            {
                lblDateFilter.Location = new Point(0, 2);
                dtpFilter.Location = new Point(0, 22);
                chkAllDates.Location = new Point(dtpFilter.Right + 8, 24);
                lblTypeFilter.Location = new Point(chkAllDates.Right + 12, 2);
                cmbTypeFilter.Location = new Point(lblTypeFilter.Left, 22);
                searchWrap.Location = new Point(toolbar.Width - searchWrap.Width, 22);
                lblSearchFilter.Location = new Point(searchWrap.Left, 2);
            };
            lblDateFilter.Location = new Point(0, 2);
            dtpFilter.Location = new Point(0, 22);
            chkAllDates.Location = new Point(148, 24);
            lblTypeFilter.Location = new Point(230, 2);
            cmbTypeFilter.Location = new Point(230, 22);
            searchWrap.Location = new Point(400, 22);
            lblSearchFilter.Location = new Point(400, 2);

            paginationBar = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(0, 8, 0, 0) };
            lblPageInfo = new Label
            {
                AutoSize = true,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Location = new Point(0, 10),
                Text = "Showing 0 to 0 of 0 entries"
            };
            btnPrevPage = new Button
            {
                Text = "<",
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                Font = UiHelper.BodyFont(9F),
                Cursor = Cursors.Hand
            };
            btnNextPage = new Button
            {
                Text = ">",
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                Font = UiHelper.BodyFont(9F),
                Cursor = Cursors.Hand
            };
            btnPrevPage.FlatAppearance.BorderColor = Theme.Border;
            btnNextPage.FlatAppearance.BorderColor = Theme.Border;
            btnPrevPage.Click += (s, e) => { if (_currentPage > 1) { _currentPage--; RenderPage(); } };
            btnNextPage.Click += (s, e) =>
            {
                int maxPage = Math.Max(1, (int)Math.Ceiling(_filteredRows.Count / (double)PageSize));
                if (_currentPage < maxPage) { _currentPage++; RenderPage(); }
            };
            paginationBar.Controls.Add(btnNextPage);
            paginationBar.Controls.Add(btnPrevPage);
            paginationBar.Controls.Add(lblPageInfo);
            paginationBar.Resize += (s, e) =>
            {
                btnNextPage.Location = new Point(paginationBar.Width - 36, 6);
                btnPrevPage.Location = new Point(btnNextPage.Left - 40, 6);
            };

            var txColumns = new[]
            {
                "Transaction ID", "Customer Name", "Account No.", "Sent/Received", "Type", "Amount", "Date", "Status", "Handled By"
            };

            fieldHeaderBar = DashboardBuilder.CreateFieldNameHeader(txColumns);
            fieldHeaderBar.Dock = DockStyle.Top;

            gridTransactions = DashboardBuilder.CreateGrid(txColumns);
            gridTransactions.ColumnHeadersVisible = false;
            DashboardBuilder.ApplyColumnFillWeights(gridTransactions);
            gridTransactions.CellFormatting += GridTransactions_CellFormatting;
            gridTransactions.CellClick += (s, e) => CaptureSelectedAccountFromGrid();
            gridTransactions.SelectionChanged += (s, e) => CaptureSelectedAccountFromGrid();

            gridBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, MinimumSize = new Size(0, 180) };
            gridBody.Controls.Add(gridTransactions);

            lblEmptyTransactions = new Label
            {
                Text = "No transactions match the selected filters.",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = UiHelper.BodyFont(10F),
                ForeColor = Theme.TextMuted,
                Visible = false
            };
            gridBody.Controls.Add(lblEmptyTransactions);

            lblTxTitle = new Label
            {
                Text = "Recent Transactions",
                Font = Theme.FontSubheading,
                ForeColor = Theme.TextDark,
                Dock = DockStyle.Top,
                Height = 32
            };

            txCard.Controls.Add(gridBody);
            txCard.Controls.Add(paginationBar);
            txCard.Controls.Add(fieldHeaderBar);
            txCard.Controls.Add(toolbar);
            txCard.Controls.Add(lblTxTitle);

            mainArea.Controls.Add(txCard);
            mainArea.Controls.Add(statsRow);
            mainArea.Controls.Add(topBar);

            statusBar = DashboardBuilder.CreateStatusBar($"Logged in as: {Session.Username ?? "Employee01"}  |  Role: Teller");
            var footer = DashboardBuilder.CreateFooter();

            Controls.Add(mainArea);
            Controls.Add(sidebar);
            Controls.Add(statusBar);
            Controls.Add(footer);
        }

        private void LayoutStatCards()
        {
            if (statsRow == null) return;
            var cards = new[] { cardServed, cardDeposits, cardWithdrawals };
            int gap = 16;
            int count = cards.Length;
            int available = Math.Max(240, statsRow.ClientSize.Width - gap * (count - 1));
            int cardW = Math.Max(240, available / count);
            int x = 0;
            foreach (var card in cards)
            {
                if (card == null) continue;
                card.SetBounds(x, 4, cardW, statsRow.ClientSize.Height - 8);
                x += cardW + gap;
            }
        }

        private static bool IsCurrentEmployeeTransaction(DataRow row)
        {
            var by = (row["HandledBy"]?.ToString() ?? "").Trim();
            if (string.IsNullOrEmpty(by)) return false;

            var user = (Session.Username ?? "").Trim();
            var name = (Session.FullName ?? "").Trim();

            if (!string.IsNullOrEmpty(user) && by.Equals(user, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.IsNullOrEmpty(name) && by.Equals(name, StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        private static string FormatTransferDetail(DataRow row)
        {
            var type = row["Type"]?.ToString() ?? "";
            if (!type.Equals("Transfer", StringComparison.OrdinalIgnoreCase))
                return "-";

            var related = row.Table.Columns.Contains("RelatedAccountNumber")
                ? row["RelatedAccountNumber"]?.ToString()
                : null;
            var dir = row.Table.Columns.Contains("TransferDirection")
                ? row["TransferDirection"]?.ToString()
                : null;
            var other = string.IsNullOrWhiteSpace(related) ? "-" : related.Trim();

            if (dir != null && dir.Equals("Out", StringComparison.OrdinalIgnoreCase))
                return "Sent to " + other;
            if (dir != null && dir.Equals("In", StringComparison.OrdinalIgnoreCase))
                return "Received from " + other;
            return other;
        }

        private void GridTransactions_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var grid = gridTransactions;
            var col = grid.Columns[e.ColumnIndex].HeaderText;

            if (col == "Status" && e.Value != null)
            {
                var status = e.Value.ToString();
                if (status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
                {
                    e.CellStyle.BackColor = Color.FromArgb(220, 252, 231);
                    e.CellStyle.ForeColor = Color.FromArgb(22, 101, 52);
                }
                else if (status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 237, 213);
                    e.CellStyle.ForeColor = Color.FromArgb(154, 52, 18);
                }
            }
        }

        private void LoadData()
        {
            DashboardBuilder.UpdateStatCard(cardServed, DataAccess.GetCustomersServedToday().ToString());
            DashboardBuilder.UpdateStatCard(cardDeposits, "$" + DataAccess.GetTodayDeposits().ToString("N2"));
            DashboardBuilder.UpdateStatCard(cardWithdrawals, "$" + DataAccess.GetTodayWithdrawals().ToString("N2"));

            _filteredRows = DataAccess.GetEmployeeTransactions(
                Session.Username ?? string.Empty,
                Session.FullName ?? string.Empty,
                null,
                null,
                null).AsEnumerable().ToList();
            _currentPage = 1;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            DateTime? day = null;
            if (chkAllDates != null && !chkAllDates.Checked && dtpFilter != null)
                day = dtpFilter.Value.Date;

            string typeFilter = null;
            if (cmbTypeFilter != null && cmbTypeFilter.SelectedIndex > 0)
                typeFilter = cmbTypeFilter.SelectedItem?.ToString();

            var term = txtSearch?.Text?.Trim();
            if (string.IsNullOrEmpty(term) || term == "Search...")
                term = null;

            var dt = DataAccess.GetEmployeeTransactions(
                Session.Username ?? string.Empty,
                Session.FullName ?? string.Empty,
                day,
                typeFilter,
                term);

            _filteredRows = dt.AsEnumerable().ToList();
            _currentPage = 1;
            RenderPage();
        }

        private void FadeRefresh(Action work)
        {
            if (gridTransactions == null || gridBody == null)
            {
                work?.Invoke();
                return;
            }

            var host = gridBody;
            if (fadeOverlay == null)
            {
                fadeOverlay = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(0, Theme.Navy),
                    Visible = false,
                    Enabled = false
                };
                host.Controls.Add(fadeOverlay);
                fadeOverlay.BringToFront();
            }

            fadeAlpha = 70;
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

        private void RenderPage()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.Visible = false;
                fadeTimer?.Stop();
            }

            gridTransactions.Rows.Clear();
            gridTransactions.ColumnHeadersVisible = false;
            gridTransactions.Visible = _filteredRows.Count > 0;
            if (lblEmptyTransactions != null)
            {
                var term = txtSearch?.Text?.Trim();
                if (string.IsNullOrEmpty(term) || term == "Search...")
                    term = null;
                lblEmptyTransactions.Text = !string.IsNullOrEmpty(term)
                    ? ListSearchHelper.FormatNotFoundMessage(term)
                    : "No transactions match the selected filters.";
                lblEmptyTransactions.Visible = _filteredRows.Count == 0;
            }

            if (_filteredRows.Count == 0)
            {
                lblPageInfo.Text = "Showing 0 to 0 of 0 entries";
                gridTransactions.ClearSelection();
                return;
            }

            int maxPage = Math.Max(1, (int)Math.Ceiling(_filteredRows.Count / (double)PageSize));
            if (_currentPage > maxPage) _currentPage = maxPage;
            if (_currentPage < 1) _currentPage = 1;

            int start = (_currentPage - 1) * PageSize;
            int end = Math.Min(start + PageSize, _filteredRows.Count);

            for (int i = start; i < end; i++)
            {
                var row = _filteredRows[i];
                var type = row["Type"].ToString();
                var handledBy = row["HandledBy"]?.ToString() ?? "";
                if (IsCurrentEmployeeTransaction(row))
                    handledBy = Session.FullName ?? Session.Username ?? handledBy;

                var idx = gridTransactions.Rows.Add(
                    DataAccess.FormatTransactionId(row["TransactionId"]?.ToString()),
                    row["CustomerName"], row["AccountNumber"], FormatTransferDetail(row), type,
                    "$" + Convert.ToDecimal(row["Amount"]).ToString("N2"),
                    Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd hh:mm tt"),
                    row["Status"], handledBy);
                var color = type == "Deposit" ? Theme.AccentGreen : type == "Withdraw" ? Theme.AccentOrange : Theme.Primary;
                gridTransactions.Rows[idx].Cells[4].Style.ForeColor = color;
                gridTransactions.Rows[idx].Cells[5].Style.ForeColor = color;
            }

            lblPageInfo.Text = $"Showing {start + 1} to {end} of {_filteredRows.Count} entries";
            btnPrevPage.Enabled = _currentPage > 1;
            btnNextPage.Enabled = _currentPage < maxPage;
            gridTransactions.ClearSelection();
            gridTransactions.Refresh();
        }

        private DataRow FindAccount(string acct)
        {
            var dt = DataAccess.Query("SELECT * FROM Accounts WHERE AccountNumber=@a", new SqliteParameter("@a", acct));
            return dt.Rows.Count == 1 ? dt.Rows[0] : null;
        }

        private void CaptureSelectedAccountFromGrid()
        {
            try
            {
                if (gridTransactions == null || gridTransactions.CurrentRow == null) return;
                var cell = gridTransactions.CurrentRow.Cells["Account No."]?.Value;
                var acct = cell?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(acct))
                    _selectedAccountNumber = acct;
            }
            catch
            {
                // ignore selection issues
            }
        }

        private string GetAutoAccountOrPrompt(string title)
        {
            if (!string.IsNullOrWhiteSpace(_selectedAccountNumber))
                return _selectedAccountNumber;

            var acct = InputDialog.Show("Account number", title);
            return acct?.Trim();
        }

        private void RunCustomerSearch()
        {
            var acct = txtCustomerSearch?.Text?.Trim();
            if (string.IsNullOrWhiteSpace(acct) || acct == "Search account number...")
                return;

            var account = FindAccount(acct);
            if (account == null) { MessageBox.Show("Not found.", "Customer Search"); return; }

            MessageBox.Show(
                $"Customer: {account["FullName"]}\nAccount: {account["AccountNumber"]}\nBalance: ${Convert.ToDecimal(account["Balance"]):N2}\nStatus: {account["Status"]}",
                "Customer Search");
        }

        private void GenerateIndividualReport()
        {
            if (!EnsurePermission("Reports", "reports")) return;
            var acct = !string.IsNullOrWhiteSpace(_selectedAccountNumber)
                ? _selectedAccountNumber
                : InputDialog.Show("Account number", "Individual Report")?.Trim();

            if (string.IsNullOrWhiteSpace(acct))
                return;

            var account = FindAccount(acct);
            if (account == null)
            {
                MessageBox.Show("Account not found.", "Individual Report", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var txs = DataAccess.GetAccountTransactions(acct);

            string TransferDetail(DataRow row) => FormatTransferDetail(row);

            var sb = new StringBuilder();
            sb.AppendLine("TRUSTBANK - INDIVIDUAL CUSTOMER REPORT");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Generated By (Employee): {Session.Username ?? "Employee01"}");
            sb.AppendLine("----------------------------------------");
            sb.AppendLine($"Customer Name:  {account["FullName"]}");
            sb.AppendLine($"Account Number: {account["AccountNumber"]}");
            sb.AppendLine($"Account Type:   {AccountTypeHelper.Normalize(account["AccountType"]?.ToString())}");
            sb.AppendLine($"Status:         {account["Status"]}");
            sb.AppendLine($"Balance:        ${Convert.ToDecimal(account["Balance"]):N2}");
            sb.AppendLine("----------------------------------------");
            sb.AppendLine("Transactions:");
            sb.AppendLine("ID | Date | Type | Amount | Status | Handled By | Sent/Received");

            foreach (DataRow row in txs.Rows)
            {
                var tid = DataAccess.FormatTransactionId(row["TransactionId"]?.ToString());
                var date = Convert.ToDateTime(row["CreatedAt"]).ToString("yyyy-MM-dd HH:mm");
                var type = row["Type"]?.ToString();
                var amt = "$" + Convert.ToDecimal(row["Amount"]).ToString("N2");
                var status = row["Status"]?.ToString();
                var by = row["HandledBy"]?.ToString();
                var detail = TransferDetail(row);
                sb.AppendLine($"{tid} | {date} | {type} | {amt} | {status} | {by} | {detail}");
            }

            using (var dlg = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt",
                FileName = $"TrustBank_IndividualReport_{acct}_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                File.WriteAllText(dlg.FileName, sb.ToString());
                MessageBox.Show($"Report saved to:\n{dlg.FileName}", "Report Generated",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void AddCustomer()
        {
            if (!EnsurePermission("Deposits", "new customers")) return;
            if (!InputDialog.Show("New Customer", new[]
            {
                "Full Name",
                "Username",
                "Password",
                "Account Type"
            }, out var v, comboBoxIndexes: new[] { 3 }, owner: this))
                return;

            var fullName = v[0]?.Trim();
            var username = v[1]?.Trim();
            var password = v[2]?.Trim();
            var accountType = AccountTypeHelper.Normalize(v[3]);

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please fill required fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var accountNumber = DataAccess.RegisterCustomer(username, password, fullName, accountType, out var error);
            if (error != null)
            {
                MessageBox.Show(error, "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoadData();
            MessageBox.Show($"Client created successfully.\nUsername: {username}\nAccount No: {accountNumber}\nOpening balance: $0.00", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OpenAccount()
        {
            if (!EnsurePermission("Deposits", "open accounts")) return;

            var clientOptions = DataAccess.GetClientUserDisplayOptions();
            if (clientOptions.Length == 0)
            {
                MessageBox.Show("No client users found. Register a customer first.", "Open Account",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var autoAccount = DataAccess.GenerateUniqueAccountNumber();
            if (!InputDialog.Show("Open Account",
                new[] { "Account For (Client)", "Account Number (auto)", "Account Type" },
                out var v,
                comboBoxIndexes: new[] { 0, 2 },
                comboOptions: new[] { clientOptions, null, AccountTypeHelper.Options },
                readOnlyIndexes: new[] { 1 },
                defaultValues: new[] { clientOptions[0], autoAccount, "Savings" },
                owner: this))
                return;

            if (!DataAccess.TryParseClientUserDisplay(v[0], out _, out var fullName))
            {
                MessageBox.Show("Please select a client from the dropdown.", "Open Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var accountType = AccountTypeHelper.Normalize(v[2]);

            var accountNumber = DataAccess.OpenAdditionalAccount(fullName, accountType, out var error);
            if (accountNumber == null)
            {
                MessageBox.Show(error ?? "Unable to open account.", "Open Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoadData();
            MessageBox.Show($"Account {accountNumber} opened for {fullName}.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnDeposit_Click(object sender, EventArgs e)
        {
            if (!EnsurePermission("Deposits", "deposits")) return;
            var destDefault = !string.IsNullOrWhiteSpace(_selectedAccountNumber) ? _selectedAccountNumber : "";
            if (!InputDialog.Show("Deposit", new[]
            {
                "Source account",
                "Destination account",
                "Amount"
            }, out var v, defaultValues: new[] { "", destDefault, "0" }, owner: this))
                return;

            var src = v[0]?.Trim();
            var dst = v[1]?.Trim();
            if (string.IsNullOrWhiteSpace(src) || string.IsNullOrWhiteSpace(dst))
            {
                MessageBox.Show("Please enter both source and destination account numbers.", "Deposit",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!decimal.TryParse(v[2]?.Trim(), out var amt) || amt <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.", "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Move funds from source into destination (recorded as a transfer of cash into the destination).
            if (!DataAccess.ProcessTransfer(src, dst, amt, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Deposit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadData();
            MessageBox.Show(
                $"Deposit completed.\nSource: {src}\nDestination: {dst}\nAmount: ${amt:N2}",
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnWithdraw_Click(object sender, EventArgs e)
        {
            if (!EnsurePermission("Withdrawals", "withdrawals")) return;
            var srcDefault = !string.IsNullOrWhiteSpace(_selectedAccountNumber) ? _selectedAccountNumber : "";
            if (!InputDialog.Show("Withdraw", new[]
            {
                "Source account",
                "Destination account",
                "Amount"
            }, out var v, defaultValues: new[] { srcDefault, "", "0" }, owner: this))
                return;

            var src = v[0]?.Trim();
            var dst = v[1]?.Trim();
            if (string.IsNullOrWhiteSpace(src) || string.IsNullOrWhiteSpace(dst))
            {
                MessageBox.Show("Please enter both source and destination account numbers.", "Withdraw",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!decimal.TryParse(v[2]?.Trim(), out var amt) || amt <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.", "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!DataAccess.ProcessTransfer(src, dst, amt, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Withdraw", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadData();
            MessageBox.Show(
                $"Withdrawal completed.\nSource: {src}\nDestination: {dst}\nAmount: ${amt:N2}",
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnTransfer_Click(object sender, EventArgs e)
        {
            if (!EnsurePermission("Transfers", "transfers")) return;
            var srcDefault = !string.IsNullOrWhiteSpace(_selectedAccountNumber) ? _selectedAccountNumber : "";
            if (!InputDialog.Show("Transfer", new[]
            {
                "Source account (selected)",
                "Destination account",
                "Amount"
            }, out var v, defaultValues: new[] { srcDefault, "", "0" }, readOnlyIndexes: new[] { 0 }, owner: this))
                return;

            var src = v[0]?.Trim();
            var dst = v[1]?.Trim();
            if (!decimal.TryParse(v[2]?.Trim(), out var amt) || amt <= 0)
            {
                MessageBox.Show("Amount must be greater than zero.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(src) || string.IsNullOrWhiteSpace(dst))
            {
                MessageBox.Show("Please select valid source and destination accounts.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!DataAccess.ProcessTransfer(src, dst, amt, DataAccess.GetTransactionActor(), out var error))
            {
                MessageBox.Show(error, "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            LoadData();
            MessageBox.Show("Transfer completed.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            var acct = InputDialog.Show("Account number", "Search");
            var account = FindAccount(acct?.Trim());
            if (account == null) { MessageBox.Show("Not found."); return; }
            MessageBox.Show($"Customer: {account["FullName"]}\nAccount: {account["AccountNumber"]}\nBalance: ${Convert.ToDecimal(account["Balance"]):N2}\nStatus: {account["Status"]}", "Customer Search");
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            LoginForm.ReturnFromDashboard(this, logout: true);
        }

        private static void ApplyEmployeePermissionGates(Panel navStack)
        {
            foreach (Control control in navStack.Controls)
            {
                if (!(control is Button btn)) continue;
                var text = btn.Tag?.ToString() ?? btn.Text.Trim();
                bool visible = true;
                if (text == "Deposit")
                    visible = PermissionHelper.CanAccess("Deposits");
                else if (text == "Withdraw")
                    visible = PermissionHelper.CanAccess("Withdrawals");
                else if (text == "Transfer Money")
                    visible = PermissionHelper.CanAccess("Transfers");
                else if (text == "Individual Report" || text == "Transaction History")
                    visible = PermissionHelper.CanAccess("Reports");
                else if (text == "New Customer" || text == "Open Account")
                    visible = PermissionHelper.CanAccess("Deposits");
                btn.Visible = visible;
            }
        }

        private static bool EnsurePermission(string permissionKey, string actionLabel)
        {
            if (PermissionHelper.CanAccess(permissionKey))
                return true;

            MessageBox.Show($"You do not have permission for {actionLabel}.", "Access Denied",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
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
    }
}


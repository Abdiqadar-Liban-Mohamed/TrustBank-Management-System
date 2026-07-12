using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public partial class LoginForm : Form
    {
        private const int EM_SETCUEBANNER = 0x1501;
        private const int IconPad = 16;
        private const int IconSize = 20;
        private const int IconGap = 10;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private const int FormW = 1280;
        private const int FormH = 768;
        private const float LeftRatio = 0.44f;
        private const int FieldHeight = 50;

        private Panel panelLeft, panelRight, panelTitle, panelFooter;
        private Label lblWelcome, lblSignIn, lblLoginAs, lblUsername, lblPassword;
        private ComboBox cmbRole;
        private TextBox txtUsername, txtPassword;
        private CheckBox chkRemember;
        private LinkLabel lnkForgot;
        private Button btnLogin, btnClose, btnMinimize, btnMaximize, btnTogglePassword;
        private Panel formContent;
        private Panel pnlPassField;
        private Image _sidebarImage;
        private Timer _animTimer;
        private int _animStep;
        private float _sidebarProgress = 1f;

        public LoginForm()
        {
            InitializeComponent();
            try
            {
                LocalDbBootstrap.EnsureStarted();
                CloudDbSync.PullNow();
                DataAccess.EnsureSchema();
                CloudDbSync.NotifyLocalChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    LocalDbBootstrap.FriendlyConnectionHelp(ex),
                    "Database Connection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            _sidebarImage = AssetManager.LoadImage("login_sidebar.png")
                ?? AssetManager.LoadImage("login_bg.png");
            Opacity = 0;
            BuildUi();
            Shown += (s, e) => UpdateChecker.CheckInBackground(this);
        }

        private void BuildUi()
        {
            BackColor = Color.White;
            ClientSize = new Size(FormW, FormH);
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;

            panelTitle = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
            btnMinimize = MakeTitleBtn("—");
            btnMaximize = MakeTitleBtn("□");
            btnClose = MakeTitleBtn("✕");
            btnClose.Click += (s, e) => Application.Exit();
            btnMinimize.Click += (s, e) => WindowState = FormWindowState.Minimized;
            btnMaximize.Click += (s, e) => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
            panelTitle.Controls.AddRange(new Control[] { btnMinimize, btnMaximize, btnClose });
            panelTitle.Resize += (s, e) => PositionTitleButtons();

            panelLeft = new Panel
            {
                Dock = DockStyle.Left,
                Width = (int)(FormW * LeftRatio),
                BackColor = Theme.Navy
            };
            EnableDoubleBuffer(panelLeft);
            panelLeft.Paint += PanelLeft_Paint;

            panelRight = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            EnableDoubleBuffer(panelRight);

            formContent = new Panel { Size = new Size(460, 480), BackColor = Color.White };

            lblWelcome = new Label
            {
                Text = "Welcome Back",
                Font = UiHelper.BodyFont(13F, FontStyle.Bold),
                ForeColor = Theme.Primary,
                AutoSize = true,
                Location = new Point(0, 0),
                UseCompatibleTextRendering = true
            };
            lblSignIn = new Label
            {
                Text = "Sign in to your account",
                Font = UiHelper.BodyFont(26F, FontStyle.Bold),
                ForeColor = Theme.TextDark,
                AutoSize = true,
                Location = new Point(0, 30),
                UseCompatibleTextRendering = true
            };

            int y = 100;
            lblLoginAs = MakeFieldLabel("Login As", y);
            y += 26;
            var pnlRole = CreateIconField(cmbRole = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiHelper.BodyFont(11F),
                IntegralHeight = false
            }, "👤");
            cmbRole.Items.AddRange(new object[] { "Administrator", "Employee", "Client" });
            cmbRole.SelectedIndex = 0;
            pnlRole.Location = new Point(0, y);
            pnlRole.Size = new Size(460, FieldHeight);
            y += FieldHeight + 20;

            lblUsername = MakeFieldLabel("User Name", y);
            y += 26;
            txtUsername = new TextBox { Font = UiHelper.BodyFont(11F) };
            txtUsername.HandleCreated += (s, e) => SetCueBanner(txtUsername, "Enter your user name");
            var pnlUser = CreateIconField(txtUsername, "👤");
            pnlUser.Location = new Point(0, y);
            pnlUser.Size = new Size(460, FieldHeight);
            y += FieldHeight + 20;

            lblPassword = MakeFieldLabel("Password", y);
            y += 26;
            txtPassword = new TextBox { UseSystemPasswordChar = true, Font = UiHelper.BodyFont(11F) };
            txtPassword.HandleCreated += (s, e) => SetCueBanner(txtPassword, "Enter your password");
            pnlPassField = CreateIconField(txtPassword, "🔒", true);
            pnlPassField.Location = new Point(0, y);
            pnlPassField.Size = new Size(460, FieldHeight);

            btnTogglePassword = PasswordFieldHelper.CreateToggleButton(txtPassword);
            btnTogglePassword.Size = new Size(32, 32);
            pnlPassField.Controls.Add(btnTogglePassword);
            y += FieldHeight + 16;

            chkRemember = new CheckBox
            {
                Text = "Remember me",
                Font = UiHelper.BodyFont(10F),
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(0, y),
                Checked = true,
                UseCompatibleTextRendering = true
            };
            lnkForgot = new LinkLabel
            {
                Text = "Forgot Password?",
                Font = UiHelper.BodyFont(10F),
                LinkColor = Theme.PrimaryLight,
                AutoSize = true,
                Location = new Point(320, y + 2),
                UseCompatibleTextRendering = true
            };
            y += 44;

            btnLogin = new Button
            {
                Text = "Login",
                Size = new Size(460, 52),
                Location = new Point(0, y),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = UiHelper.BodyFont(13F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                BackColor = Theme.Primary
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Paint += BtnLogin_Paint;
            btnLogin.Click += BtnLogin_Click;
            AcceptButton = btnLogin;

            foreach (var input in new Control[] { cmbRole, txtUsername, txtPassword })
                input.KeyDown += LoginInput_KeyDown;

            formContent.Controls.AddRange(new Control[]
            {
                lblWelcome, lblSignIn, lblLoginAs, pnlRole,
                lblUsername, pnlUser, lblPassword, pnlPassField,
                chkRemember, lnkForgot, btnLogin
            });

            panelRight.Controls.Add(formContent);
            panelRight.Resize += (s, e) => LayoutRightPanel();

            panelFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            var footerLogo = new PictureBox
            {
                Size = new Size(18, 18),
                Location = new Point(20, 9),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            AssetManager.SetPicture(footerLogo, "logo.png");
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            var verText = ver == null ? "1.3.1" : $"{ver.Major}.{ver.Minor}.{ver.Build}";
            var footerLeft = new Label
            {
                Text = "TrustBank Management System  ·  v" + verText + "  ·  SQLite",
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Location = new Point(44, 10),
                UseCompatibleTextRendering = true
            };
            var footerRight = new Label
            {
                Text = "© 2026 All rights reserved.",
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                UseCompatibleTextRendering = true
            };
            panelFooter.Controls.AddRange(new Control[] { footerLogo, footerLeft, footerRight });
            panelFooter.Resize += (s, e) => footerRight.Location = new Point(panelFooter.Width - footerRight.Width - 20, 10);

            Controls.Add(panelRight);
            Controls.Add(panelLeft);
            Controls.Add(panelFooter);
            Controls.Add(panelTitle);

            Load += LoginForm_Load;
            Resize += (s, e) =>
            {
                UiHelper.ApplyRoundedRegion(this, 20);
                panelLeft.Width = (int)(ClientSize.Width * LeftRatio);
                LayoutRightPanel();
                PositionTitleButtons();
                panelLeft.Invalidate();
            };
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            UiHelper.ApplyRoundedRegion(this, 20);
            LayoutRightPanel();
            PositionTitleButtons();
            StartEntranceAnimation();
        }

        private void StartEntranceAnimation()
        {
            LayoutRightPanel();
            _animStep = 0;
            _sidebarProgress = 0f;

            int targetX = formContent.Left;
            int startX = targetX + 56;
            formContent.Left = startX;

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += (s, e) =>
            {
                _animStep++;
                const int total = 42;

                float sidebarT = EaseOutCubic(Math.Min(1f, _animStep / 28f));
                float formT = EaseOutCubic(Math.Min(1f, Math.Max(0f, (_animStep - 6f) / 30f)));
                float fadeT = EaseOutCubic(Math.Min(1f, _animStep / 22f));

                _sidebarProgress = sidebarT;
                Opacity = fadeT;
                formContent.Left = startX - (int)((startX - targetX) * formT);
                panelLeft.Invalidate();

                if (_animStep >= total)
                {
                    _animTimer.Stop();
                    _sidebarProgress = 1f;
                    Opacity = 1;
                    formContent.Left = targetX;
                    panelLeft.Invalidate();
                }
            };
            _animTimer.Start();
        }

        private static float EaseOutCubic(float t) => 1f - (float)Math.Pow(1f - t, 3);

        private static void EnableDoubleBuffer(Control control)
        {
            typeof(Control).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, control, new object[] { true });
        }

        private Label MakeFieldLabel(string text, int y) => new Label
        {
            Text = text,
            Font = UiHelper.BodyFont(11F, FontStyle.Bold),
            ForeColor = Theme.TextDark,
            AutoSize = true,
            Location = new Point(0, y),
            UseCompatibleTextRendering = true
        };

        private Button MakeTitleBtn(string text) => new Button
        {
            Text = text,
            Size = new Size(36, 28),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent,
            ForeColor = Theme.TextMuted,
            Font = new Font("Segoe UI", 11F),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Cursor = Cursors.Hand
        };

        private void PositionTitleButtons()
        {
            btnClose.Location = new Point(panelTitle.Width - 44, 4);
            btnMaximize.Location = new Point(panelTitle.Width - 82, 4);
            btnMinimize.Location = new Point(panelTitle.Width - 120, 4);
        }

        private Panel CreateIconField(Control input, string iconText, bool withToggle = false)
        {
            var panel = new Panel { BackColor = Color.White };
            var focused = false;
            var icon = new Label
            {
                Text = iconText,
                Size = new Size(IconSize, IconSize),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = UiHelper.BodyFont(11F),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent
            };

            void LayoutInput()
            {
                int h = panel.Height;
                int inputX = IconPad + IconSize + IconGap;
                int rightPad = withToggle ? 44 : 14;
                int inputW = Math.Max(80, panel.Width - inputX - rightPad);

                icon.Location = new Point(IconPad, (h - IconSize) / 2);

                if (input is TextBox tb)
                {
                    int lineH = GetSingleLineHeight(tb.Font);
                    int boxH = Math.Min(lineH + 8, h - 6);
                    int inputY = (h - boxH) / 2;
                    tb.SetBounds(inputX, inputY, inputW, boxH);
                }
                else if (input is ComboBox cb)
                {
                    int lineH = GetSingleLineHeight(cb.Font);
                    int cbH = Math.Min(lineH + 10, h - 8);
                    cb.SetBounds(inputX, (h - cbH) / 2, inputW, cbH);
                }
                else
                {
                    int inputH = Math.Min(32, h - 10);
                    input.SetBounds(inputX, (h - inputH) / 2, inputW, inputH);
                }

                if (withToggle && btnTogglePassword != null)
                {
                    btnTogglePassword.Location = new Point(panel.Width - 40, (h - btnTogglePassword.Height) / 2);
                    btnTogglePassword.BringToFront();
                }
            }

            input.BackColor = Color.White;
            if (input is TextBox tbInit)
            {
                tbInit.BorderStyle = BorderStyle.None;
                tbInit.Multiline = false;
                tbInit.AutoSize = false;
            }
            else if (input is ComboBox cbInit)
            {
                cbInit.FlatStyle = FlatStyle.Flat;
                cbInit.BackColor = Color.White;
            }

            panel.Controls.Add(icon);
            panel.Controls.Add(input);
            panel.Resize += (s, e) => LayoutInput();
            input.Enter += (s, e) => { focused = true; panel.Invalidate(); LayoutInput(); };
            input.Leave += (s, e) => { focused = false; panel.Invalidate(); };
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                using (var path = UiHelper.RoundedRect(rect, 10))
                using (var pen = new Pen(focused ? Theme.Primary : Theme.Border, focused ? 2f : 1.5f))
                    e.Graphics.DrawPath(pen, path);
            };

            panel.HandleCreated += (s, e) => LayoutInput();
            return panel;
        }

        private static void SetCueBanner(TextBox tb, string text)
        {
            if (tb.IsHandleCreated)
                SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
        }

        private static int GetSingleLineHeight(Font font)
        {
            return TextRenderer.MeasureText("Ag", font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Height;
        }

        private void LayoutRightPanel()
        {
            if (formContent == null || panelRight == null) return;
            int x = Math.Max(48, (panelRight.ClientSize.Width - formContent.Width) / 2);
            int y = Math.Max(40, (panelRight.ClientSize.Height - formContent.Height) / 2);
            if (_animTimer == null || !_animTimer.Enabled)
                formContent.Location = new Point(x, y);
            else
                formContent.Top = y;

            if (pnlPassField != null && btnTogglePassword != null)
            {
                btnTogglePassword.Location = new Point(pnlPassField.Width - 40, (pnlPassField.Height - btnTogglePassword.Height) / 2);
                btnTogglePassword.BringToFront();
            }
        }

        private void PanelLeft_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            var rect = panelLeft.ClientRectangle;

            if (_sidebarImage == null)
            {
                using (var bg = new LinearGradientBrush(rect, Theme.Navy, Theme.NavyDark, 90f))
                    g.FillRectangle(bg, rect);
                return;
            }

            var src = new Rectangle(0, 0, _sidebarImage.Width, _sidebarImage.Height);
            float zoom = 1.03f - 0.03f * _sidebarProgress;
            int drawW = (int)(rect.Width * zoom);
            int drawH = (int)(rect.Height * zoom);
            int slideX = (int)(20 * (1f - _sidebarProgress));
            var dest = new Rectangle(-slideX, 0, drawW, drawH);

            var state = g.Save();
            g.SetClip(rect);
            if (_sidebarProgress < 1f)
            {
                using (var attrs = new ImageAttributes())
                {
                    var matrix = new ColorMatrix { Matrix33 = _sidebarProgress };
                    attrs.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(_sidebarImage, dest, src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, attrs);
                }
            }
            else
            {
                g.DrawImage(_sidebarImage, dest, src, GraphicsUnit.Pixel);
            }
            g.Restore(state);
        }

        private void BtnLogin_Paint(object sender, PaintEventArgs e)
        {
            var btn = (Button)sender;
            var r = btn.ClientRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var grad = new LinearGradientBrush(r, Color.FromArgb(2, 120, 255), Color.FromArgb(0, 87, 255), 90f))
            using (var path = UiHelper.RoundedRect(r, 10))
                e.Graphics.FillPath(grad, path);

            DrawLockIcon(e.Graphics, new Rectangle(r.Width / 2 - 42, (r.Height - 20) / 2, 20, 20));
            var textX = r.Width / 2 - 10;
            TextRenderer.DrawText(e.Graphics, "Login", btn.Font, new Point(textX, (r.Height - btn.Font.Height) / 2), Color.White);
        }

        private static void DrawLockIcon(Graphics g, Rectangle r)
        {
            using (var pen = new Pen(Color.White, 2f))
            {
                g.DrawArc(pen, r.X + 4, r.Y, 12, 12, 180, 180);
                g.DrawRectangle(pen, r.X + 2, r.Y + 8, 16, 12);
            }
        }

        private string MapRole(string display)
        {
            if (display == "Administrator") return "Admin";
            if (display == "Employee") return "Employee";
            return "Client";
        }

        public static void ReturnFromDashboard(Form dashboard, bool logout)
        {
            var login = Application.OpenForms.OfType<LoginForm>().FirstOrDefault();
            if (login == null || login.IsDisposed)
                login = new LoginForm();

            login.PrepareForReturn(logout);
            login.Show();
            login.Activate();
            login.BringToFront();

            if (logout)
                dashboard.Close();
            else
                dashboard.Hide();
        }

        private void PrepareForReturn(bool logout)
        {
            Opacity = 1;
            WindowState = FormWindowState.Normal;
            txtPassword.Clear();

            if (logout)
            {
                Session.Clear();
                txtUsername.Clear();
                if (cmbRole.Items.Count > 0)
                    cmbRole.SelectedIndex = 0;
                return;
            }

            if (!string.IsNullOrEmpty(Session.Username))
                txtUsername.Text = Session.Username;

            if (!string.IsNullOrEmpty(Session.Role))
            {
                var display = Session.Role == "Admin" ? "Administrator"
                    : Session.Role == "Employee" ? "Employee"
                    : "Client";
                var idx = cmbRole.Items.IndexOf(display);
                if (idx >= 0)
                    cmbRole.SelectedIndex = idx;
            }
        }

        private static void CloseOpenDashboards()
        {
            foreach (var form in Application.OpenForms.Cast<Form>().ToList())
            {
                if (form is Form1 || form is Form2 || form is Form3)
                    form.Close();
            }
        }

        private static Form FindHiddenDashboard(string role)
        {
            foreach (var form in Application.OpenForms.Cast<Form>().ToList())
            {
                if (form.IsDisposed || form.Visible)
                    continue;

                if (role == "Admin" && form is Form1) return form;
                if (role == "Employee" && form is Form2) return form;
                if (role == "Client" && form is Form3) return form;
            }

            return null;
        }

        private void OpenDashboard(Form dashboard)
        {
            _animTimer?.Stop();
            Opacity = 1;
            dashboard.Opacity = 0;
            dashboard.Show();
            dashboard.Activate();

            var fadeIn = new Timer { Interval = 16 };
            int step = 0;
            fadeIn.Tick += (s, ev) =>
            {
                step++;
                float t = EaseOutCubic(Math.Min(1f, step / 22f));
                dashboard.Opacity = t;
                Opacity = 1f - t;
                if (step >= 22)
                {
                    fadeIn.Stop();
                    fadeIn.Dispose();
                    if (dashboard is Form3 clientDashboard)
                        clientDashboard.EnsureDataLoaded();
                    Hide();
                }
            };
            fadeIn.Start();
        }

        private void LoginInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            if (sender is ComboBox roleBox && roleBox.DroppedDown) return;

            e.SuppressKeyPress = true;
            e.Handled = true;
            btnLogin.PerformClick();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData & Keys.KeyCode) == Keys.Enter && ShouldSubmitLoginOnEnter())
            {
                btnLogin.PerformClick();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool ShouldSubmitLoginOnEnter()
        {
            if (cmbRole.DroppedDown) return false;

            var control = ActiveControl;
            while (control != null)
            {
                if (control == txtUsername || control == txtPassword || control == cmbRole || control == chkRemember)
                    return true;
                control = control.Parent;
            }

            return false;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            var user = txtUsername.Text?.Trim();
            var pass = txtPassword.Text?.Trim();
            var role = MapRole(cmbRole.SelectedItem?.ToString());

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please enter username and password.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!DataAccess.TryAuthenticate(user, pass, role, out var authError))
            {
                var disabled = DataAccess.UserExists(user) && DataAccess.IsUserDisabled(user);
                var actualRole = DataAccess.GetUserRole(user);
                var reason = disabled ? "Account disabled"
                    : (authError != null && authError.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0 ? "Account locked" : "Invalid credentials");
                DataAccess.LogLoginAttempt(user, role, false, reason);

                string msg = authError;
                if (string.IsNullOrEmpty(msg))
                {
                    if (disabled)
                        msg = "This account has been disabled. Contact an administrator.";
                    else if (!string.IsNullOrEmpty(actualRole) && !string.Equals(actualRole, role, StringComparison.OrdinalIgnoreCase))
                        msg = $"Wrong role selected.\n\nUser '{user}' is registered as {DataAccess.GetRoleDisplayName(actualRole)}.\nPlease change \"Login As\" and try again.";
                    else
                        msg = "Invalid username, password, or role.";
                }
                else if (!disabled && !string.IsNullOrEmpty(actualRole) &&
                         !string.Equals(actualRole, role, StringComparison.OrdinalIgnoreCase) &&
                         msg.IndexOf("locked", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    msg = $"Wrong role selected.\n\nUser '{user}' is registered as {DataAccess.GetRoleDisplayName(actualRole)}.\nPlease change \"Login As\" and try again.";
                }

                MessageBox.Show(msg, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DataAccess.LogLoginAttempt(user, role, true);
            DataAccess.LogAudit("Authentication", "Login", user, $"Role: {role}");

            Session.Username = user;
            Session.Role = role;
            Session.FullName = DataAccess.GetUserFullName(user);
            Session.Permissions = DataAccess.GetUserPermissions(user);
            Session.Touch();

            var hiddenDashboard = FindHiddenDashboard(role);
            if (hiddenDashboard != null)
            {
                OpenDashboard(hiddenDashboard);
                return;
            }

            CloseOpenDashboards();

            Form next;
            if (role == "Admin") next = new Form1();
            else if (role == "Employee") next = new Form2();
            else next = new Form3();

            OpenDashboard(next);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _animTimer?.Stop();
            _animTimer?.Dispose();
            _sidebarImage?.Dispose();
            base.OnFormClosed(e);
        }
    }
}

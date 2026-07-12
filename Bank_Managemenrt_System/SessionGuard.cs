using System;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    /// <summary>Idle session timeout — logs out and returns to login after inactivity.</summary>
    public static class SessionGuard
    {
        private static Timer _timer;
        private static Form _host;
        private static bool _promptOpen;

        public static void Attach(Form form)
        {
            if (form == null) return;
            Detach();
            _host = form;
            form.FormClosed += (s, e) => Detach();
            Application.AddMessageFilter(ActivityFilter.Instance);

            _timer = new Timer { Interval = 15_000 };
            _timer.Tick += (s, e) => CheckTimeout();
            _timer.Start();
            Session.Touch();
        }

        public static void Detach()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }
            Application.RemoveMessageFilter(ActivityFilter.Instance);
            _host = null;
            _promptOpen = false;
        }

        private static void CheckTimeout()
        {
            if (_promptOpen || string.IsNullOrEmpty(Session.Username))
                return;
            if (!Session.IsIdleTimedOut(SecurityPolicy.SessionTimeoutMinutes))
                return;

            _promptOpen = true;
            try
            {
                MessageBox.Show(
                    _host,
                    $"Your session expired after {SecurityPolicy.SessionTimeoutMinutes} minutes of inactivity.\r\nPlease sign in again.",
                    "Session Timeout",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                var host = _host;
                Detach();
                Session.Clear();
                if (host != null && !host.IsDisposed)
                    LoginForm.ReturnFromDashboard(host, logout: true);
            }
            finally
            {
                _promptOpen = false;
            }
        }

        private sealed class ActivityFilter : IMessageFilter
        {
            public static readonly ActivityFilter Instance = new ActivityFilter();

            public bool PreFilterMessage(ref Message m)
            {
                // WM_KEYDOWN, WM_MOUSEMOVE, WM_LBUTTONDOWN, WM_RBUTTONDOWN, WM_MOUSEWHEEL
                const int WM_KEYDOWN = 0x0100;
                const int WM_MOUSEMOVE = 0x0200;
                const int WM_LBUTTONDOWN = 0x0201;
                const int WM_RBUTTONDOWN = 0x0204;
                const int WM_MOUSEWHEEL = 0x020A;
                if (m.Msg == WM_KEYDOWN || m.Msg == WM_MOUSEMOVE ||
                    m.Msg == WM_LBUTTONDOWN || m.Msg == WM_RBUTTONDOWN || m.Msg == WM_MOUSEWHEEL)
                {
                    Session.Touch();
                }
                return false;
            }
        }
    }
}

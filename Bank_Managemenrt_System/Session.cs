using System;

namespace Bank_Managemenrt_System
{
    public static class Session
    {
        public static DateTime AppStartedAt { get; set; } = DateTime.Now;
        public static string Username { get; set; }
        public static string Role { get; set; }
        public static string FullName { get; set; }
        public static UserPermissionSet Permissions { get; set; }
        public static string DisplayRole => Role ?? "User";
        public static DateTime LastActivityUtc { get; private set; } = DateTime.UtcNow;

        public static void Touch() => LastActivityUtc = DateTime.UtcNow;

        public static bool IsIdleTimedOut(int timeoutMinutes)
        {
            if (timeoutMinutes <= 0 || string.IsNullOrEmpty(Username))
                return false;
            return (DateTime.UtcNow - LastActivityUtc).TotalMinutes >= timeoutMinutes;
        }

        public static void Clear()
        {
            Username = null;
            Role = null;
            FullName = null;
            Permissions = null;
            LastActivityUtc = DateTime.UtcNow;
        }
    }
}

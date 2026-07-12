using System;
using System.Configuration;
using System.Linq;
using System.Text.RegularExpressions;

namespace Bank_Managemenrt_System
{
    /// <summary>Phase 2 security policy (password, lockout, session, approval threshold).</summary>
    public static class SecurityPolicy
    {
        public static int MinPasswordLength => GetInt("MinPasswordLength", 8);
        public static int MaxFailedLogins => GetInt("MaxFailedLogins", 5);
        public static int LockoutMinutes => GetInt("LockoutMinutes", 15);
        public static int SessionTimeoutMinutes => GetInt("SessionTimeoutMinutes", 20);
        public static decimal LargeAmountApprovalThreshold => GetDecimal("LargeAmountApprovalThreshold", 5000m);

        public static bool TryValidateNewPassword(string password, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(password))
            {
                error = "Password is required.";
                return false;
            }

            if (password.Length < MinPasswordLength)
            {
                error = $"Password must be at least {MinPasswordLength} characters.";
                return false;
            }

            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            {
                error = "Password must include at least one letter and one number.";
                return false;
            }

            if (Regex.IsMatch(password, @"\s"))
            {
                error = "Password cannot contain spaces.";
                return false;
            }

            return true;
        }

        private static int GetInt(string key, int fallback)
        {
            var raw = ConfigurationManager.AppSettings[key];
            return int.TryParse(raw, out var v) && v > 0 ? v : fallback;
        }

        private static decimal GetDecimal(string key, decimal fallback)
        {
            var raw = ConfigurationManager.AppSettings[key];
            return decimal.TryParse(raw, out var v) && v >= 0 ? v : fallback;
        }
    }
}

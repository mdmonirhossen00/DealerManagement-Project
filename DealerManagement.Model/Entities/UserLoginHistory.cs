using System;

namespace DealerManagement.Model.Entities
{
    public class UserLoginHistory
    {
        public long LoginHistoryID { get; set; }
        public int UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? RoleName { get; set; }
        public Guid SessionToken { get; set; }
        public DateTime LoginTime { get; set; }
        public DateTime? LogoutTime { get; set; }
        public DateTime LastActivityTime { get; set; }
        public int StayDurationSeconds { get; set; }
        public bool IsOnline { get; set; }
        public string? LogoutReason { get; set; }
        public string? IpAddress { get; set; }
        public string? Browser { get; set; }
        public string? Device { get; set; }
        public string? UserAgent { get; set; }

        public string FormattedDuration
        {
            get
            {
                int seconds = StayDurationSeconds;
                if (IsOnline && seconds <= 0)
                {
                    seconds = Math.Max(0, (int)(DateTime.Now - LoginTime).TotalSeconds);
                }
                var ts = TimeSpan.FromSeconds(Math.Max(0, seconds));
                return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            }
        }
    }
}

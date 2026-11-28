using System;

namespace DealerManagement.Model.ViewModels
{
    public class UserStayTimeVM
    {
        public int UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? RoleName { get; set; }
        public DateTime UsageDate { get; set; }
        public int SessionCount { get; set; }
        public int TotalStaySeconds { get; set; }
        public DateTime FirstLoginTime { get; set; }
        public DateTime LastActivityTime { get; set; }
        public bool HasActiveSession { get; set; }

        public string FormattedTotalTime
        {
            get
            {
                var ts = TimeSpan.FromSeconds(Math.Max(0, TotalStaySeconds));
                return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            }
        }
    }
}

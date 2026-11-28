using System;

namespace DealerManagement.Model.Entities
{
    public class UserActivityLog
    {
        public long ActivityLogID { get; set; }
        public int UserID { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string ActionType { get; set; } = string.Empty; // Insert, Update, Delete
        public string ModuleName { get; set; } = string.Empty;
        public string? RecordId { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        public string? IpAddress { get; set; }
        public DateTime ActionDateTime { get; set; }
    }
}

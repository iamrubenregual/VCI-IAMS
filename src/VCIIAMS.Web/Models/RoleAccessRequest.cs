namespace VCIIAMS.Web.Models
{
    public static class RoleAccessRequestStatuses
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    public class RoleAccessRequest
    {
        public int RoleAccessRequestId { get; set; }
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = RoleAccessRequestStatuses.Pending;
        public DateTime RequestedDate { get; set; }
        public int? ReviewedByUserId { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewComment { get; set; }
    }
}

namespace VCIIAMS.Web.Models
{
    public class RoleAssignmentAudit
    {
        public int RoleAssignmentAuditId { get; set; }
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public int ChangedByUserId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public DateTime ChangedDate { get; set; }
    }
}

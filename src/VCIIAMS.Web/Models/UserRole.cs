namespace VCIIAMS.Web.Models
{
    public class UserRole
    {
        public int UserRoleId { get; set; }
        public int UserId { get; set; }
        public int RoleId { get; set; }
        public string AssignedBy { get; set; } = string.Empty;
        public DateTime AssignedDate { get; set; }
    }
}

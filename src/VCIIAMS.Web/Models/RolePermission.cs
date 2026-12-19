namespace VCIIAMS.Web.Models
{
    public class RolePermission
    {
        public int RolePermissionId { get; set; }
        public int RoleId { get; set; }
        public int PermissionId { get; set; }
        public string AssignedBy { get; set; } = string.Empty;
        public DateTime AssignedDate { get; set; }
    }
}

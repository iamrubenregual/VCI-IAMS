using System.ComponentModel.DataAnnotations;

namespace VCIIAMS.Web.Models
{
    public class RoleAccessRequestCreateViewModel
    {
        [Required]
        [Display(Name = "Requested role")]
        public int RoleId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 10)]
        [Display(Name = "Reason for access")]
        public string Reason { get; set; } = string.Empty;
    }

    public class RoleAccessRequestListItemViewModel
    {
        public int RoleAccessRequestId { get; set; }
        public int UserId { get; set; }
        public string Requester { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime RequestedDate { get; set; }
        public string? Reviewer { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? ReviewComment { get; set; }
    }

    public class UserRoleAssignmentViewModel
    {
        public int UserRoleId { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public DateTime AssignedDate { get; set; }
        public string AssignedBy { get; set; } = string.Empty;
    }

    public class RoleAccessRequestReviewViewModel
    {
        [Required]
        public int RoleAccessRequestId { get; set; }

        [StringLength(500)]
        [Display(Name = "Review comment")]
        public string? ReviewComment { get; set; }
    }

    public class RoleAssignmentRevokeViewModel
    {
        [Required]
        public int UserRoleId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 10)]
        public string Reason { get; set; } = string.Empty;
    }
}

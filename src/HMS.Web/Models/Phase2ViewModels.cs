using System.ComponentModel.DataAnnotations;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Domain.Enums;

namespace HMS.Web.Models;

public sealed class PortalLoginViewModel
{
    public UserPortalType PortalType { get; set; }
    public string PortalTitle { get; set; } = string.Empty;
    public string PortalSubtitle { get; set; } = string.Empty;
    public string PostAction { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }

    [Required(ErrorMessage = "Username or email is required.")]
    [Display(Name = "Username or Email")]
    public string Identifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(10, ErrorMessage = "Password must be at least 10 characters.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class ForgotPasswordViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? InfoMessage { get; set; }
    public string? DevResetToken { get; set; }
}

public sealed class ResetPasswordViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    [MinLength(10)]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword))]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class UserListPageViewModel
{
    public UserListQuery Query { get; set; } = new();
    public PagedResult<UserSummaryDto> Result { get; set; } = new();
}

public sealed class CreateUserViewModel
{
    [Required, MaxLength(100)]
    [Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, MinLength(10), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Portal Category")]
    public UserPortalType UserCategory { get; set; } = UserPortalType.Staff;

    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Employee Code")]
    public string? EmployeeCode { get; set; }

    [Display(Name = "Require Password Change on Next Login")]
    public bool MustChangePassword { get; set; } = true;

    public List<Guid> SelectedRoleIds { get; set; } = [];

    [Display(Name = "Hospital ID (Guid)")]
    public Guid? HospitalId { get; set; }

    [Display(Name = "Hospital Name")]
    public string? HospitalName { get; set; }

    [Display(Name = "Branch ID (Optional Guid)")]
    public Guid? BranchId { get; set; }

    [Display(Name = "Branch Name")]
    public string? BranchName { get; set; }

    [Display(Name = "Department ID (Optional Guid)")]
    public Guid? DepartmentId { get; set; }

    [Display(Name = "Department Name")]
    public string? DepartmentName { get; set; }

    public IReadOnlyList<RoleSummaryDto> AvailableRoles { get; set; } = [];
}

public sealed class EditUserViewModel
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Employee Code")]
    public string? EmployeeCode { get; set; }

    [Display(Name = "Account Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Must Change Password")]
    public bool MustChangePassword { get; set; }
}

public sealed class ManageUserAccessViewModel
{
    public UserDetailDto User { get; set; } = null!;
    public IReadOnlyList<RoleSummaryDto> AvailableRoles { get; set; } = [];
    public IReadOnlyList<PermissionGroupDto> PermissionGroups { get; set; } = [];
    public List<Guid> SelectedRoleIds { get; set; } = [];
    public Guid? PrimaryHospitalId { get; set; }
    public string? PrimaryHospitalName { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public string? PrimaryBranchName { get; set; }
    public Guid? PrimaryDepartmentId { get; set; }
    public string? PrimaryDepartmentName { get; set; }
}

public sealed class RoleFormViewModel
{
    public Guid? Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public RoleCategory Category { get; set; } = RoleCategory.HospitalOperations;

    [Display(Name = "Hospital Scope ID (Optional for Super Admin)")]
    public Guid? HospitalId { get; set; }
}

public sealed class PermissionMatrixViewModel
{
    public RoleCategory? SelectedCategory { get; set; }
    public Guid? SelectedRoleId { get; set; }
    public string? ModuleFilter { get; set; }
    public string? Search { get; set; }
    public PermissionMatrixDto Matrix { get; set; } = null!;
    public RoleDetailDto? ActiveRole { get; set; }
}

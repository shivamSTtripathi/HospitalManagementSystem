using System.Security.Claims;
using HMS.Application.Common.Exceptions;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Enums;
using HMS.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HMS.Web.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUser;

    public AccountController(IAuthService authService, ICurrentUserService currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToDashboardByPortalClaim();
        }
        return View();
    }

    [HttpGet("/SuperAdmin/Login")]
    [HttpGet("/Account/SuperAdminLogin")]
    [AllowAnonymous]
    public IActionResult SuperAdminLogin(string? returnUrl = null)
    {
        return View("PortalLogin", BuildLoginModel(
            UserPortalType.SuperAdmin,
            "Super Administrator Sign In",
            "Platform governance, hospital onboarding, system RBAC, and global audit",
            nameof(SuperAdminLogin),
            returnUrl));
    }

    [HttpPost("/SuperAdmin/Login")]
    [HttpPost("/Account/SuperAdminLogin")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SuperAdminLogin(PortalLoginViewModel model, CancellationToken cancellationToken)
    {
        model.PortalType = UserPortalType.SuperAdmin;
        model.PortalTitle = "Super Administrator Sign In";
        model.PortalSubtitle = "Platform governance, hospital onboarding, system RBAC, and global audit";
        model.PostAction = nameof(SuperAdminLogin);
        return HandlePortalLoginAsync(model, "/SuperAdmin/Dashboard", cancellationToken);
    }

    [HttpGet("/Admin/Login")]
    [HttpGet("/Account/HospitalAdminLogin")]
    [AllowAnonymous]
    public IActionResult HospitalAdminLogin(string? returnUrl = null)
    {
        return View("PortalLogin", BuildLoginModel(
            UserPortalType.HospitalAdmin,
            "Hospital Administrator Sign In",
            "Hospital user administration, branch permissions, and operational oversight",
            nameof(HospitalAdminLogin),
            returnUrl));
    }

    [HttpPost("/Admin/Login")]
    [HttpPost("/Account/HospitalAdminLogin")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> HospitalAdminLogin(PortalLoginViewModel model, CancellationToken cancellationToken)
    {
        model.PortalType = UserPortalType.HospitalAdmin;
        model.PortalTitle = "Hospital Administrator Sign In";
        model.PortalSubtitle = "Hospital user administration, branch permissions, and operational oversight";
        model.PostAction = nameof(HospitalAdminLogin);
        return HandlePortalLoginAsync(model, "/Admin/Dashboard", cancellationToken);
    }

    [HttpGet("/Staff/Login")]
    [HttpGet("/Account/StaffLogin")]
    [AllowAnonymous]
    public IActionResult StaffLogin(string? returnUrl = null)
    {
        return View("PortalLogin", BuildLoginModel(
            UserPortalType.Staff,
            "Hospital Staff Sign In",
            "Clinical, nursing, diagnostics, pharmacy, billing, HR, and support staff",
            nameof(StaffLogin),
            returnUrl));
    }

    [HttpPost("/Staff/Login")]
    [HttpPost("/Account/StaffLogin")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> StaffLogin(PortalLoginViewModel model, CancellationToken cancellationToken)
    {
        model.PortalType = UserPortalType.Staff;
        model.PortalTitle = "Hospital Staff Sign In";
        model.PortalSubtitle = "Clinical, nursing, diagnostics, pharmacy, billing, HR, and support staff";
        model.PostAction = nameof(StaffLogin);
        return HandlePortalLoginAsync(model, "/Staff/Dashboard", cancellationToken);
    }

    [HttpGet("/Patient/Login")]
    [HttpGet("/Account/PatientLogin")]
    [AllowAnonymous]
    public IActionResult PatientLogin(string? returnUrl = null)
    {
        return View("PortalLogin", BuildLoginModel(
            UserPortalType.Patient,
            "Patient Portal Sign In",
            "Access your appointments, prescriptions, reports, and invoices",
            nameof(PatientLogin),
            returnUrl));
    }

    [HttpPost("/Patient/Login")]
    [HttpPost("/Account/PatientLogin")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> PatientLogin(PortalLoginViewModel model, CancellationToken cancellationToken)
    {
        model.PortalType = UserPortalType.Patient;
        model.PortalTitle = "Patient Portal Sign In";
        model.PortalSubtitle = "Access your appointments, prescriptions, reports, and invoices";
        model.PostAction = nameof(PatientLogin);
        return HandlePortalLoginAsync(model, "/Patient/Dashboard", cancellationToken);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _authService.LogoutAsync(null, cancellationToken);
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        TempData["Success"] = "You have been signed out securely.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (!_currentUser.UserGuidId.HasValue)
            return RedirectToAction(nameof(Login));

        try
        {
            await _authService.ChangePasswordAsync(
                _currentUser.UserGuidId.Value,
                new ChangePasswordRequest(model.CurrentPassword, model.NewPassword, model.ConfirmNewPassword),
                cancellationToken);

            TempData["Success"] = "Password changed successfully.";
            return RedirectToDashboardByPortalClaim();
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _authService.ForgotPasswordAsync(new ForgotPasswordRequest(model.Email), cancellationToken);
        model.InfoMessage = result.Message;
        model.DevResetToken = result.ResetTokenForDevelopmentOnly;
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string? email = null, string? token = null)
    {
        return View(new ResetPasswordViewModel
        {
            Email = email ?? string.Empty,
            Token = token ?? string.Empty
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _authService.ResetPasswordAsync(
                new ResetPasswordRequest(model.Email, model.Token, model.NewPassword, model.ConfirmNewPassword),
                cancellationToken);

            TempData["Success"] = "Password reset completed. Please sign in.";
            return RedirectToAction(nameof(Login));
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View(model);
        }
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private async Task<IActionResult> HandlePortalLoginAsync(
        PortalLoginViewModel model,
        string defaultDashboardUrl,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("PortalLogin", model);

        try
        {
            var profile = await _authService.ValidateCookieLoginAsync(
                new LoginRequest(model.Identifier, model.Password, model.RememberMe),
                model.PortalType,
                cancellationToken);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, profile.Id.ToString()),
                new(ClaimTypes.Name, profile.UserName),
                new(ClaimTypes.Email, profile.Email),
                new("full_name", profile.FullName),
                new("portal_type", model.PortalType.ToString())
            };

            foreach (var role in profile.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
                if (role.Equals("Super Administrator", StringComparison.OrdinalIgnoreCase))
                    claims.Add(new Claim("is_super_admin", "true"));
            }

            var primaryHospital = profile.Hospitals.FirstOrDefault(h => h.IsPrimary) ?? profile.Hospitals.FirstOrDefault();
            if (primaryHospital is not null)
                claims.Add(new Claim("hospital_id", primaryHospital.HospitalId.ToString()));
            foreach (var h in profile.Hospitals)
                claims.Add(new Claim("assigned_hospital_id", h.HospitalId.ToString()));

            var primaryBranch = profile.Branches.FirstOrDefault(b => b.IsPrimary) ?? profile.Branches.FirstOrDefault();
            if (primaryBranch is not null)
                claims.Add(new Claim("branch_id", primaryBranch.BranchId.ToString()));
            foreach (var b in profile.Branches)
                claims.Add(new Claim("assigned_branch_id", b.BranchId.ToString()));

            var primaryDepartment = profile.Departments.FirstOrDefault(d => d.IsPrimary) ?? profile.Departments.FirstOrDefault();
            if (primaryDepartment is not null)
                claims.Add(new Claim("department_id", primaryDepartment.DepartmentId.ToString()));
            foreach (var d in profile.Departments)
                claims.Add(new Claim("assigned_department_id", d.DepartmentId.ToString()));

            var identity = new ClaimsIdentity(claims, IdentityConstants.ApplicationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                IdentityConstants.ApplicationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            if (profile.MustChangePassword)
            {
                TempData["Warning"] = "Please update your temporary password before continuing.";
                return RedirectToAction(nameof(ChangePassword));
            }

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return LocalRedirect(defaultDashboardUrl);
        }
        catch (AppException ex)
        {
            foreach (var err in ex.Errors)
                ModelState.AddModelError(string.Empty, err);
            return View("PortalLogin", model);
        }
    }

    private IActionResult RedirectToDashboardByPortalClaim()
    {
        var portal = User.FindFirstValue("portal_type");
        return portal switch
        {
            nameof(UserPortalType.SuperAdmin) => LocalRedirect("/SuperAdmin/Dashboard"),
            nameof(UserPortalType.HospitalAdmin) => LocalRedirect("/Admin/Dashboard"),
            nameof(UserPortalType.Staff) => LocalRedirect("/Staff/Dashboard"),
            nameof(UserPortalType.Patient) => LocalRedirect("/Patient/Dashboard"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    private static PortalLoginViewModel BuildLoginModel(
        UserPortalType portalType,
        string title,
        string subtitle,
        string postAction,
        string? returnUrl) =>
        new()
        {
            PortalType = portalType,
            PortalTitle = title,
            PortalSubtitle = subtitle,
            PostAction = postAction,
            ReturnUrl = returnUrl
        };
}

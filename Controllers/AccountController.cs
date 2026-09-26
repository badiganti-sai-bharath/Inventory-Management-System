using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Services;
using InventoryManagementSystem.Models;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly EmailService _emailService;

        public AccountController(
            ApplicationDbContext context,
            PasswordService passwordService,
            EmailService emailService)
        {
            _context = context;
            _passwordService = passwordService;
            _emailService = emailService;
        }

        // =========================================================
        // LOGIN - GET
        // =========================================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            return View(
                new AccountViewModel
                {
                    Login = new LoginViewModel(),
                    Register = new RegisterViewModel()
                });
        }

        // =========================================================
        // LOGIN - POST
        // =========================================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            AccountViewModel model,
            string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            // =====================================================
            // IMPORTANT
            //
            // AccountViewModel contains BOTH:
            //
            // Login
            // Register
            //
            // During login, Register fields are empty.
            // Therefore remove registration validation errors.
            // Otherwise ModelState.IsValid can become false before
            // the login code is executed.
            // =====================================================

            var registerValidationKeys = ModelState
                .Where(x =>
                    x.Key.StartsWith(
                        "Register.",
                        StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key)
                .ToList();

            foreach (var key in registerValidationKeys)
            {
                ModelState.Remove(key);
            }

            // =====================================================
            // LOGIN VALIDATION
            // =====================================================

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // =====================================================
            // CHECK LOGIN OBJECT
            // =====================================================

            if (model.Login == null)
            {
                ModelState.AddModelError(
                    "",
                    "Login information is required.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Login.Email))
            {
                ModelState.AddModelError(
                    "Login.Email",
                    "Email address is required.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Login.Password))
            {
                ModelState.AddModelError(
                    "Login.Password",
                    "Password is required.");

                return View(model);
            }

            // =====================================================
            // NORMALIZE EMAIL
            // =====================================================

            string email = model.Login.Email
                .Trim()
                .ToLowerInvariant();

            // =====================================================
            // FIND USER
            // =====================================================

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(
                    u => u.Email.ToLower() == email);

            if (user == null)
            {
                ModelState.AddModelError(
                    "Login.Email",
                    "Invalid email or password.");

                return View(model);
            }

            // =====================================================
            // CHECK ACTIVE STATUS
            // =====================================================

            if (!user.IsActive)
            {
                ModelState.AddModelError(
                    "Login.Email",
                    "Your account is inactive. Please contact the administrator.");

                return View(model);
            }

            // =====================================================
            // VERIFY PASSWORD
            // =====================================================

            bool passwordValid =
                _passwordService.VerifyPassword(
                    model.Login.Password,
                    user.PasswordHash);

            if (!passwordValid)
            {
                ModelState.AddModelError(
                    "Login.Password",
                    "Invalid email or password.");

                return View(model);
            }

            // =====================================================
            // BUILD CLAIMS
            // =====================================================

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.Username ?? string.Empty),

                new Claim(
                    ClaimTypes.Email,
                    user.Email ?? string.Empty),

                new Claim(
                    "FirstName",
                    user.FirstName ?? string.Empty),

                new Claim(
                    "LastName",
                    user.LastName ?? string.Empty)
            };

            // =====================================================
            // ROLE CLAIM
            // =====================================================

            string roleName =
                user.Role?.Name ?? "User";

            claims.Add(
                new Claim(
                    ClaimTypes.Role,
                    roleName));

            // =====================================================
            // ACCOUNT TYPE
            //
            // DashboardController expects EXACT values:
            //
            // AssetManager
            // InventoryExecutive
            // User
            //
            // =====================================================

            string accountType = "User";

            // =====================================================
            // ASSET MANAGER
            // =====================================================

            if (roleName.Equals(
                    "Asset Manager",
                    StringComparison.OrdinalIgnoreCase))
            {
                var assetManager =
                    await _context.AssetManagers
                        .FirstOrDefaultAsync(
                            am =>
                                am.UserId == user.Id &&
                                am.IsActive);

                if (assetManager != null)
                {
                    accountType = "AssetManager";
                }
                else
                {
                    // Role says Asset Manager but there is no
                    // active AssetManager mapping.
                    ModelState.AddModelError(
                        "",
                        "Asset Manager account is not configured correctly.");

                    return View(model);
                }
            }

            // =====================================================
            // INVENTORY EXECUTIVE
            // =====================================================

            else if (roleName.Equals(
                         "Inventory Executive",
                         StringComparison.OrdinalIgnoreCase))
            {
                var inventoryManager =
                    await _context.InventoryManagers
                        .FirstOrDefaultAsync(
                            im =>
                                im.UserId == user.Id &&
                                im.IsActive);

                if (inventoryManager != null)
                {
                    accountType = "InventoryExecutive";
                }
                else
                {
                    // Role says Inventory Executive but there is
                    // no active InventoryManager mapping.
                    ModelState.AddModelError(
                        "",
                        "Inventory Executive account is not configured correctly.");

                    return View(model);
                }
            }

            // =====================================================
            // NORMAL USER
            // =====================================================

            else
            {
                accountType = "User";
            }

            // =====================================================
            // ACCOUNT TYPE CLAIM
            // =====================================================

            claims.Add(
                new Claim(
                    "AccountType",
                    accountType));

            // =====================================================
            // LOAD PERMISSIONS
            // =====================================================

            var permissions =
                await _context.RolePermissions
                    .Where(rp =>
                        rp.RoleId == user.RoleId)
                    .Include(rp => rp.Permission)
                    .Select(rp => rp.Permission!.Name)
                    .ToListAsync();

            foreach (var permission in permissions)
            {
                claims.Add(
                    new Claim(
                        "Permission",
                        permission));
            }

            // =====================================================
            // CREATE IDENTITY
            // =====================================================

            var identity =
                new ClaimsIdentity(
                    claims,
                    "InventoryCookie");

            var principal =
                new ClaimsPrincipal(identity);

            // =====================================================
            // SIGN IN
            // =====================================================

            await HttpContext.SignInAsync(
                "InventoryCookie",
                principal,
                new AuthenticationProperties
                {
                    IsPersistent =
                        model.Login.RememberMe,

                    ExpiresUtc =
                        DateTimeOffset.UtcNow.AddHours(
                            model.Login.RememberMe
                                ? 24 * 30
                                : 8)
                });

            // =====================================================
            // RETURN URL
            // =====================================================

            if (!string.IsNullOrWhiteSpace(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // =====================================================
            // ASSET MANAGER DASHBOARD
            // =====================================================

            if (accountType == "AssetManager")
            {
                return RedirectToAction(
                    "AssetManager",
                    "Dashboard");
            }

            // =====================================================
            // INVENTORY EXECUTIVE DASHBOARD
            // =====================================================

            if (accountType == "InventoryExecutive")
            {
                return RedirectToAction(
                    "InventoryExecutive",
                    "Dashboard");
            }

            // =====================================================
            // NORMAL USER DASHBOARD
            // =====================================================

            return RedirectToAction(
                "UserDashboard",
                "Dashboard");
        }

        // =========================================================
        // REGISTER - GET
        // =========================================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View(
                new RegisterViewModel());
        }

        // =========================================================
        // REGISTER - POST
        // PUBLIC REGISTRATION CREATES NORMAL USER ONLY
        // =========================================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // =====================================================
            // NORMALIZE EMAIL
            // =====================================================

            string email =
                model.Email
                    .Trim()
                    .ToLowerInvariant();

            string username =
                model.Username
                    .Trim();

            // =====================================================
            // DUPLICATE EMAIL
            // =====================================================

            bool emailExists =
                await _context.Users
                    .AnyAsync(
                        u =>
                            u.Email.ToLower() ==
                            email);

            if (emailExists)
            {
                ModelState.AddModelError(
                    "Email",
                    "An account with this email already exists.");

                return View(model);
            }

            // =====================================================
            // DUPLICATE USERNAME
            // =====================================================

            bool usernameExists =
                await _context.Users
                    .AnyAsync(
                        u =>
                            u.Username.ToLower() ==
                            username.ToLower());

            if (usernameExists)
            {
                ModelState.AddModelError(
                    "Username",
                    "This username is already taken.");

                return View(model);
            }

            // =====================================================
            // GET NORMAL USER ROLE
            // =====================================================

            var userRole =
                await _context.Roles
                    .FirstOrDefaultAsync(
                        r =>
                            r.Name == "User");

            if (userRole == null)
            {
                ModelState.AddModelError(
                    "",
                    "User role is not configured.");

                return View(model);
            }

            // =====================================================
            // CREATE NORMAL USER
            // =====================================================

            var user =
                new User
                {
                    FirstName =
                        model.FirstName.Trim(),

                    LastName =
                        model.LastName.Trim(),

                    Email =
                        email,

                    Username =
                        username,

                    PasswordHash =
                        _passwordService.HashPassword(
                            model.Password),

                    RoleId =
                        userRole.Id,

                    IsActive =
                        true,

                    CreatedDate =
                        DateTime.Now,

                    UpdatedDate =
                        DateTime.Now
                };

            _context.Users.Add(user);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Registration successful. Please login with your credentials.";

            return RedirectToAction(
                nameof(Login));
        }

        // =========================================================
        // FORGOT PASSWORD - GET
        // =========================================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View(
                new ForgotPasswordViewModel());
        }

        // =========================================================
        // FORGOT PASSWORD - POST
        // =========================================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email =
                model.Email
                    .Trim()
                    .ToLowerInvariant();

            var user =
                await _context.Users
                    .FirstOrDefaultAsync(
                        u =>
                            u.Email.ToLower() ==
                            email);

            // =====================================================
            // DON'T REVEAL WHETHER EMAIL EXISTS
            // =====================================================

            if (user == null ||
                !user.IsActive)
            {
                TempData["SuccessMessage"] =
                    "If an account exists for this email, " +
                    "a verification code has been sent.";

                return RedirectToAction(
                    nameof(VerifyResetCode),
                    new
                    {
                        email =
                            model.Email.Trim()
                    });
            }

            // =====================================================
            // INVALIDATE OLD TOKENS
            // =====================================================

            var oldTokens =
                await _context.PasswordResetTokens
                    .Where(
                        t =>
                            t.UserId == user.Id &&
                            !t.IsUsed)
                    .ToListAsync();

            foreach (var token in oldTokens)
            {
                token.IsUsed = true;
            }

            // =====================================================
            // GENERATE 6 DIGIT CODE
            // =====================================================

            string code =
                RandomNumberGenerator
                    .GetInt32(
                        100000,
                        1000000)
                    .ToString();

            string codeHash =
                HashResetCode(code);

            // =====================================================
            // CREATE RESET TOKEN
            // =====================================================

            var resetToken =
                new PasswordResetToken
                {
                    UserId =
                        user.Id,

                    CodeHash =
                        codeHash,

                    ExpiresAt =
                        DateTime.Now.AddMinutes(10),

                    CreatedDate =
                        DateTime.Now,

                    IsUsed =
                        false
                };

            _context.PasswordResetTokens.Add(
                resetToken);

            await _context.SaveChangesAsync();

            // =====================================================
            // EMAIL CONTENT
            // =====================================================

            string safeName =
                System.Net.WebUtility.HtmlEncode(
                    user.FirstName);

            string htmlBody = $"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="UTF-8">
                    <title>AssetNexus Password Reset</title>
                </head>

                <body style="
                    margin:0;
                    padding:0;
                    background:#f4f6f9;
                    font-family:Arial,Helvetica,sans-serif;
                ">

                    <div style="
                        max-width:600px;
                        margin:40px auto;
                        background:#ffffff;
                        border-radius:12px;
                        overflow:hidden;
                        box-shadow:0 5px 20px rgba(0,0,0,0.08);
                    ">

                        <div style="
                            background:#0d6efd;
                            color:#ffffff;
                            padding:30px;
                            text-align:center;
                        ">

                            <h1 style="
                                margin:0;
                                font-size:28px;
                            ">
                                AssetNexus
                            </h1>

                            <p style="
                                margin:8px 0 0;
                                font-size:14px;
                            ">
                                One Nexus for Every Organisational Asset.
                            </p>

                        </div>

                        <div style="
                            padding:35px;
                            color:#333333;
                        ">

                            <h2>
                                Password Reset Request
                            </h2>

                            <p>
                                Hello {safeName},
                            </p>

                            <p>
                                We received a request to reset your
                                AssetNexus account password.
                            </p>

                            <p>
                                Your verification code is:
                            </p>

                            <div style="
                                background:#f0f4ff;
                                border:1px solid #dbe5ff;
                                border-radius:10px;
                                padding:20px;
                                text-align:center;
                                margin:25px 0;
                            ">

                                <span style="
                                    font-size:32px;
                                    font-weight:bold;
                                    letter-spacing:8px;
                                    color:#0d6efd;
                                ">
                                    {code}
                                </span>

                            </div>

                            <p>
                                This verification code is valid for
                                <strong>10 minutes</strong>.
                            </p>

                            <p style="
                                color:#777777;
                                font-size:13px;
                            ">
                                If you did not request a password reset,
                                you can safely ignore this email.
                            </p>

                        </div>

                        <div style="
                            background:#f8f9fa;
                            padding:20px;
                            text-align:center;
                            color:#777777;
                            font-size:12px;
                        ">

                            © {DateTime.Now.Year} AssetNexus

                        </div>

                    </div>

                </body>
                </html>
                """;

            await _emailService.SendEmailAsync(
                user.Email,
                "AssetNexus - Password Reset Verification Code",
                htmlBody);

            TempData["SuccessMessage"] =
                "A verification code has been sent to your registered email address.";

            return RedirectToAction(
                nameof(VerifyResetCode),
                new
                {
                    email =
                        user.Email
                });
        }

        // =========================================================
        // VERIFY RESET CODE - GET
        // =========================================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult VerifyResetCode(
            string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction(
                    nameof(ForgotPassword));
            }

            return View(
                new ResetPasswordViewModel
                {
                    Email =
                        email.Trim()
                });
        }

        // =========================================================
        // VERIFY RESET CODE - POST
        // =========================================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyResetCode(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string email =
                model.Email
                    .Trim()
                    .ToLowerInvariant();

            var user =
                await _context.Users
                    .FirstOrDefaultAsync(
                        u =>
                            u.Email.ToLower() ==
                            email);

            if (user == null ||
                !user.IsActive)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid password reset request.");

                return View(model);
            }

            // =====================================================
            // GET LATEST ACTIVE TOKEN
            // =====================================================

            var resetToken =
                await _context.PasswordResetTokens
                    .Where(
                        t =>
                            t.UserId == user.Id &&
                            !t.IsUsed)
                    .OrderByDescending(
                        t =>
                            t.CreatedDate)
                    .FirstOrDefaultAsync();

            if (resetToken == null)
            {
                ModelState.AddModelError(
                    "Code",
                    "Verification code is invalid or has expired.");

                return View(model);
            }

            // =====================================================
            // CHECK EXPIRY
            // =====================================================

            if (resetToken.ExpiresAt <
                DateTime.Now)
            {
                resetToken.IsUsed =
                    true;

                await _context.SaveChangesAsync();

                ModelState.AddModelError(
                    "Code",
                    "Verification code has expired. " +
                    "Please request a new code.");

                return View(model);
            }

            // =====================================================
            // HASH ENTERED CODE
            // =====================================================

            string enteredCodeHash =
                HashResetCode(
                    model.Code.Trim());

            bool codeMatches =
                string.Equals(
                    resetToken.CodeHash,
                    enteredCodeHash,
                    StringComparison.OrdinalIgnoreCase);

            if (!codeMatches)
            {
                ModelState.AddModelError(
                    "Code",
                    "Invalid verification code.");

                return View(model);
            }

            // =====================================================
            // UPDATE PASSWORD
            // =====================================================

            user.PasswordHash =
                _passwordService.HashPassword(
                    model.NewPassword!);

            user.UpdatedDate =
                DateTime.Now;

            // =====================================================
            // MARK TOKEN USED
            // =====================================================

            resetToken.IsUsed =
                true;

            // =====================================================
            // INVALIDATE OTHER TOKENS
            // =====================================================

            var otherTokens =
                await _context.PasswordResetTokens
                    .Where(
                        t =>
                            t.UserId == user.Id &&
                            !t.IsUsed &&
                            t.Id != resetToken.Id)
                    .ToListAsync();

            foreach (var token in otherTokens)
            {
                token.IsUsed =
                    true;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your password has been reset successfully. " +
                "Please login with your new password.";

            return RedirectToAction(
                nameof(Login));
        }

        // =========================================================
        // HASH RESET CODE
        // =========================================================

        private static string HashResetCode(
            string code)
        {
            byte[] bytes =
                Encoding.UTF8.GetBytes(code);

            byte[] hash =
                SHA256.HashData(bytes);

            return Convert.ToHexString(hash);
        }

        // =========================================================
        // LOGOUT
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                "InventoryCookie");

            return RedirectToAction(
                nameof(Login));
        }

        // =========================================================
        // ACCESS DENIED
        // =========================================================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // =========================================================
        // PROFILE
        // =========================================================

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            int userId =
                GetCurrentUserId();

            var user =
                await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(
                        u =>
                            u.Id == userId);

            if (user == null)
            {
                await HttpContext.SignOutAsync(
                    "InventoryCookie");

                return RedirectToAction(
                    nameof(Login));
            }

            return View(user);
        }

        // =========================================================
        // CHANGE PASSWORD - GET
        // =========================================================

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // =========================================================
        // CHANGE PASSWORD - POST
        // =========================================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string? currentPassword,
            string? newPassword,
            string? confirmPassword)
        {
            // =====================================================
            // VALIDATE CURRENT PASSWORD
            // =====================================================

            if (string.IsNullOrWhiteSpace(
                    currentPassword))
            {
                ModelState.AddModelError(
                    "currentPassword",
                    "Current password is required.");
            }

            // =====================================================
            // VALIDATE NEW PASSWORD
            // =====================================================

            if (string.IsNullOrWhiteSpace(
                    newPassword))
            {
                ModelState.AddModelError(
                    "newPassword",
                    "New password is required.");
            }

            // =====================================================
            // VALIDATE CONFIRM PASSWORD
            // =====================================================

            if (string.IsNullOrWhiteSpace(
                    confirmPassword))
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Confirm password is required.");
            }

            // =====================================================
            // CHECK PASSWORD MATCH
            // =====================================================

            if (!string.Equals(
                    newPassword,
                    confirmPassword,
                    StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    "confirmPassword",
                    "Passwords do not match.");
            }

            // =====================================================
            // CHECK PASSWORD LENGTH
            // =====================================================

            if (newPassword?.Length < 8)
            {
                ModelState.AddModelError(
                    "newPassword",
                    "Password must contain at least 8 characters.");
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            // =====================================================
            // GET CURRENT USER
            // =====================================================

            int userId =
                GetCurrentUserId();

            var user =
                await _context.Users
                    .FirstOrDefaultAsync(
                        u =>
                            u.Id == userId);

            if (user == null)
            {
                return RedirectToAction(
                    nameof(Login));
            }

            // =====================================================
            // VERIFY CURRENT PASSWORD
            // =====================================================

            bool currentPasswordValid =
                _passwordService.VerifyPassword(
                    currentPassword!,
                    user.PasswordHash);

            if (!currentPasswordValid)
            {
                ModelState.AddModelError(
                    "currentPassword",
                    "Current password is incorrect.");

                return View();
            }

            // =====================================================
            // UPDATE PASSWORD
            // =====================================================

            user.PasswordHash =
                _passwordService.HashPassword(
                    newPassword!);

            user.UpdatedDate =
                DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your password has been changed successfully.";

            return RedirectToAction(
                nameof(Profile));
        }

        // =========================================================
        // GET CURRENT USER ID
        // =========================================================

        private int GetCurrentUserId()
        {
            string? userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (int.TryParse(
                    userId,
                    out int id))
            {
                return id;
            }

            return 0;
        }
    }
}
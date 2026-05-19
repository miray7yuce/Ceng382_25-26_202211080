using CateringApp.Data;
using CateringApp.Models.Entities;
using CateringApp.Models.ViewModels;
using CateringApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text.Json;

namespace CateringApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailService _emailService;
        private readonly LogService _logService;
        private readonly AppDbContext _db;

        private const string SessionKey         = "2fa_pending";
        private const int    CodeExpiryMinutes  = 10;
        private const int    MaxAttempts        = 3;
        private const int    ResendCooldownSecs = 60;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            EmailService emailService,
            LogService logService,
            AppDbContext db)
        {
            _userManager   = userManager;
            _signInManager = signInManager;
            _emailService  = emailService;
            _logService    = logService;
            _db            = db;
        }

        // Holds 2FA state in the server-side session between Login/Register and VerifyCode.
        private sealed class TwoFactorState
        {
            public string   UserId        { get; set; } = "";
            public string   Email         { get; set; } = "";
            public string   Code          { get; set; } = "";
            public DateTime ExpiresAt     { get; set; }
            public DateTime SentAt        { get; set; }
            public int      Attempts      { get; set; }
            public bool     RememberMe    { get; set; }
            public string?  ReturnUrl     { get; set; }
            // Registration-specific fields (empty/default for login flow)
            public bool     IsRegistration{ get; set; }
            public string   FullName      { get; set; } = "";
            public string   PlainPassword { get; set; } = "";
            public string   Role          { get; set; } = "";
        }

        // ─── Register ────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.Role != "User" && model.Role != "Caterer")
            {
                ModelState.AddModelError("Role", "Geçersiz rol seçimi.");
                return View(model);
            }

            // Reject early if email already exists
            var existing = await _userManager.FindByEmailAsync(model.Email);
            if (existing != null)
            {
                ModelState.AddModelError(string.Empty, "Bu e-posta adresi zaten kullanımda.");
                return View(model);
            }

            // Validate the password against Identity's full policy before sending the 2FA code.
            // CreateAsync runs these same validators internally — we run them early so errors
            // surface on the Register page instead of the VerifyCode page.
            var tempUser = new ApplicationUser { UserName = model.Email, Email = model.Email };
            foreach (var validator in _userManager.PasswordValidators)
            {
                var pwResult = await validator.ValidateAsync(_userManager, tempUser, model.Password);
                if (!pwResult.Succeeded)
                    foreach (var err in pwResult.Errors)
                        ModelState.AddModelError("Password", err.Description);
            }
            if (!ModelState.IsValid)
                return View(model);

            var code  = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var state = new TwoFactorState
            {
                IsRegistration = true,
                UserId         = "",
                Email          = model.Email,
                FullName       = model.FullName,
                PlainPassword  = model.Password,
                Role           = model.Role,
                Code           = code,
                ExpiresAt      = DateTime.UtcNow.AddMinutes(CodeExpiryMinutes),
                SentAt         = DateTime.UtcNow,
                Attempts       = 0,
                RememberMe     = false,
            };
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(state));

            await _emailService.Send2faCodeAsync(model.Email, code);

            return RedirectToAction(nameof(VerifyCode));
        }

        // ─── Login ───────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            // Validate credentials without creating a session yet
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
            {
                await _logService.LogAsync("LoginFailed", $"Failed login attempt for {model.Email}", "Warning", null, ip);
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
            }

            // Admins bypass 2FA — sign in directly and redirect to dashboard.
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);
                await _logService.LogAsync("LoginSuccess", $"User {user.Email} logged in", "Info", user.Id, ip);
                try
                {
                    var log = new Log
                    {
                        Action    = "LoginSuccess",
                        Details   = $"User {model.Email} logged in successfully",
                        Level     = "Info",
                        UserId    = user.Id,
                        IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.Logs.Add(log);
                    await _db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("LOG WRITE FAILED: " + ex.Message);
                }
                return RedirectBasedOnRole("Admin");
            }

            // Generate cryptographically random 6-digit code
            var code  = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var state = new TwoFactorState
            {
                UserId    = user.Id,
                Email     = user.Email!,
                Code      = code,
                ExpiresAt = DateTime.UtcNow.AddMinutes(CodeExpiryMinutes),
                SentAt    = DateTime.UtcNow,
                Attempts  = 0,
                RememberMe= model.RememberMe,
                ReturnUrl = returnUrl
            };
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(state));

            await _emailService.Send2faCodeAsync(user.Email!, code);

            try
            {
                var log = new Log
                {
                    Action    = "LoginSuccess",
                    Details   = $"User {model.Email} logged in successfully",
                    Level     = "Info",
                    UserId    = user.Id,
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    CreatedAt = DateTime.UtcNow
                };
                _db.Logs.Add(log);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine("LOG WRITE FAILED: " + ex.Message);
            }

            return RedirectToAction(nameof(VerifyCode));
        }

        // ─── VerifyCode ──────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult VerifyCode()
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            var json = HttpContext.Session.GetString(SessionKey);
            if (json == null)
                return RedirectToAction(nameof(Login));

            var state = JsonSerializer.Deserialize<TwoFactorState>(json)!;
            PopulateVerifyViewData(state);
            return View(new VerifyCodeViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            if (User.Identity!.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            var json = HttpContext.Session.GetString(SessionKey);
            if (json == null)
                return RedirectToAction(nameof(Login));

            var state = JsonSerializer.Deserialize<TwoFactorState>(json)!;
            PopulateVerifyViewData(state);

            // Code expired
            if (DateTime.UtcNow > state.ExpiresAt)
            {
                HttpContext.Session.Remove(SessionKey);
                ViewData["Expired"] = true;
                return View(model);
            }

            // Too many wrong attempts
            if (state.Attempts >= MaxAttempts)
            {
                ViewData["MaxAttempts"] = true;
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme. Lütfen yeni kod isteyin.");
                return View(model);
            }

            if (!ModelState.IsValid)
                return View(model);

            if (model.Code.Trim() != state.Code)
            {
                state.Attempts++;
                HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(state));
                var left = MaxAttempts - state.Attempts;
                if (left <= 0)
                {
                    ViewData["MaxAttempts"] = true;
                    ModelState.AddModelError(string.Empty, "Tüm haklarınız doldu. Lütfen yeni kod isteyin.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, $"Hatalı kod. {left} deneme hakkınız kaldı.");
                }
                return View(model);
            }

            // ✓ Correct — clear session and complete the flow
            HttpContext.Session.Remove(SessionKey);

            if (state.IsRegistration)
            {
                var newUser = new ApplicationUser
                {
                    UserName = state.Email,
                    Email    = state.Email,
                    FullName = state.FullName,
                };
                var createResult = await _userManager.CreateAsync(newUser, state.PlainPassword);
                if (!createResult.Succeeded)
                {
                    PopulateVerifyViewData(state);
                    foreach (var err in createResult.Errors)
                        ModelState.AddModelError(string.Empty, err.Description);
                    return View(model);
                }
                await _userManager.AddToRoleAsync(newUser, state.Role);
                await _signInManager.SignInAsync(newUser, isPersistent: false);
                var regIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _logService.LogAsync("UserRegistered", $"New user registered: {state.Email}", "Info", newUser.Id, regIp);
                return RedirectBasedOnRole(state.Role);
            }

            var user = await _userManager.FindByIdAsync(state.UserId);
            if (user == null)
                return RedirectToAction(nameof(Login));

            await _signInManager.SignInAsync(user, state.RememberMe);
            var loginIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _logService.LogAsync("LoginSuccess", $"User {user.Email} logged in", "Info", user.Id, loginIp);

            if (!string.IsNullOrEmpty(state.ReturnUrl) && Url.IsLocalUrl(state.ReturnUrl))
                return Redirect(state.ReturnUrl);

            var roles = await _userManager.GetRolesAsync(user);
            return RedirectBasedOnRole(roles.FirstOrDefault() ?? "User");
        }

        // ─── ResendCode ──────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode()
        {
            var json = HttpContext.Session.GetString(SessionKey);
            if (json == null)
                return RedirectToAction(nameof(Login));

            var state = JsonSerializer.Deserialize<TwoFactorState>(json)!;

            // Enforce cooldown
            if ((DateTime.UtcNow - state.SentAt).TotalSeconds < ResendCooldownSecs)
            {
                TempData["ResendTooSoon"] = true;
                return RedirectToAction(nameof(VerifyCode));
            }

            var user = await _userManager.FindByIdAsync(state.UserId);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var newCode   = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            state.Code      = newCode;
            state.ExpiresAt = DateTime.UtcNow.AddMinutes(CodeExpiryMinutes);
            state.SentAt    = DateTime.UtcNow;
            state.Attempts  = 0;
            HttpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(state));

            await _emailService.Send2faCodeAsync(user.Email!, newCode);

            TempData["CodeResent"] = true;
            return RedirectToAction(nameof(VerifyCode));
        }

        // ─── Logout / AccessDenied ───────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            var user = await _userManager.GetUserAsync(User);
            var logoutIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _logService.LogAsync("Logout", $"User {user?.Email} logged out", "Info", user?.Id, logoutIp);
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied() => View();

        // ─── Helpers ─────────────────────────────────────────────────────────

        private void PopulateVerifyViewData(TwoFactorState state)
        {
            ViewData["MaskedEmail"]    = MaskEmail(state.Email);
            ViewData["ExpiresAt"]      = state.ExpiresAt.ToString("o");
            ViewData["SentAt"]         = state.SentAt.ToString("o");
            ViewData["CodeResent"]     = TempData["CodeResent"];
            ViewData["ResendTooSoon"]  = TempData["ResendTooSoon"];
            ViewData["IsRegistration"] = state.IsRegistration;
        }

        private IActionResult RedirectBasedOnRole(string role) => role switch
        {
            "Admin"   => RedirectToAction("Index",     "Admin"),
            "Caterer" => RedirectToAction("Dashboard", "Caterer"),
            _         => RedirectToAction("Index",     "Home")
        };

        private static string MaskEmail(string email)
        {
            var at = email.IndexOf('@');
            if (at <= 1) return email;
            return email[0] + "***" + email[at..];
        }
    }
}

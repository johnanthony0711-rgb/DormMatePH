
using System.Text;
using DormMatePH.Models;
using DormMatePH.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Cryptography;

namespace DormMatePH.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AccountController> _logger;
        private const string OtpEmailKey = "PasswordResetOtpEmail";
        private const string OtpHashKey = "PasswordResetOtpHash";
        private const string OtpExpiryKey = "PasswordResetOtpExpiry";
        private const string OtpAttemptsKey = "PasswordResetOtpAttempts";
        private const string ResetTokenKey = "PasswordResetIdentityToken";
        private const string OtpVerifiedKey = "PasswordResetOtpVerified";

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _logger = logger;
        }

        // REGISTER

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();

            var user = new User
            {
                FullName = model.FullName.Trim(),
                Email = email,
                UserName = email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Registration successful! You can now log in.";

                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }

        // LOGIN

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email.Trim(),
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password. Please try again.");
            }

            return View(model);
        }

        // FORGOT PASSWORD


        // FORGOT PASSWORD - SEND OTP

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            // Keep the same response whether an account exists or not.
            if (user != null)
            {
                try
                {
                    var otp = RandomNumberGenerator
                        .GetInt32(100000, 1000000)
                        .ToString();

                    var otpHash = Convert.ToHexString(
                        SHA256.HashData(
                            Encoding.UTF8.GetBytes(otp)));

                    var identityToken =
                        await _userManager.GeneratePasswordResetTokenAsync(user);

                    HttpContext.Session.SetString(OtpEmailKey, user.Email!);
                    HttpContext.Session.SetString(OtpHashKey, otpHash);
                    HttpContext.Session.SetString(
                        OtpExpiryKey,
                        DateTimeOffset.UtcNow.AddMinutes(10).ToString("O"));

                    HttpContext.Session.SetInt32(OtpAttemptsKey, 0);
                    HttpContext.Session.SetString(ResetTokenKey, identityToken);
                    HttpContext.Session.Remove(OtpVerifiedKey);

                    await _emailSender.SendEmailAsync(
                        user.Email!,
                        "DormMate PH - Password Reset OTP",
                        $@"
                            <div style='font-family:Arial,sans-serif'>
                                <h2>DormMate PH Password Reset</h2>
                                <p>Your password reset verification code is:</p>
                                <h1 style='letter-spacing:6px'>{otp}</h1>
                                <p>This code expires in <strong>10 minutes</strong>.</p>
                                <p>You have a maximum of 5 attempts.</p>
                                <p>If you did not request a password reset, ignore this email.</p>
                            </div>
                        ");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send password reset OTP.");
                }
            }

            return RedirectToAction(nameof(VerifyResetOtp));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult VerifyResetOtp()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyResetOtp(
            VerifyResetOtpViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var storedEmail =
                HttpContext.Session.GetString(OtpEmailKey);

            var storedHash =
                HttpContext.Session.GetString(OtpHashKey);

            var expiryText =
                HttpContext.Session.GetString(OtpExpiryKey);

            var attempts =
                HttpContext.Session.GetInt32(OtpAttemptsKey) ?? 0;

            if (storedEmail == null ||
                storedHash == null ||
                expiryText == null ||
                !DateTimeOffset.TryParse(expiryText, out var expiry))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No valid OTP request was found. Please request a new code.");

                return View(model);
            }

            if (DateTimeOffset.UtcNow >= expiry)
            {
                ClearOtpSession();

                ModelState.AddModelError(
                    string.Empty,
                    "The OTP has expired. Please request a new code.");

                return View(model);
            }

            if (!string.Equals(
                    storedEmail,
                    model.Email.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The email does not match the OTP request.");

                return View(model);
            }

            if (attempts >= 5)
            {
                ClearOtpSession();

                ModelState.AddModelError(
                    string.Empty,
                    "Too many incorrect attempts. Please request a new OTP.");

                return View(model);
            }

            var enteredHash = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(model.Code)));

            var storedBytes = Convert.FromHexString(storedHash);
            var enteredBytes = Convert.FromHexString(enteredHash);

            if (!CryptographicOperations.FixedTimeEquals(
                    storedBytes,
                    enteredBytes))
            {
                attempts++;

                HttpContext.Session.SetInt32(
                    OtpAttemptsKey,
                    attempts);

                ModelState.AddModelError(
                    string.Empty,
                    $"Incorrect OTP. Attempts remaining: {5 - attempts}");

                return View(model);
            }

            HttpContext.Session.SetString(OtpVerifiedKey, "true");

            return RedirectToAction(nameof(ResetPassword));
        }

        private void ClearOtpSession()
        {
            HttpContext.Session.Remove(OtpEmailKey);
            HttpContext.Session.Remove(OtpHashKey);
            HttpContext.Session.Remove(OtpExpiryKey);
            HttpContext.Session.Remove(OtpAttemptsKey);
            HttpContext.Session.Remove(ResetTokenKey);
            HttpContext.Session.Remove(OtpVerifiedKey);
        }


        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // RESET PASSWORD


        // RESET PASSWORD - OTP MUST BE VERIFIED FIRST

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (HttpContext.Session.GetString(OtpVerifiedKey) != "true")
                return RedirectToAction(nameof(ForgotPassword));

            var email = HttpContext.Session.GetString(OtpEmailKey);
            var token = HttpContext.Session.GetString(ResetTokenKey);

            if (email == null || token == null)
                return RedirectToAction(nameof(ForgotPassword));

            return View(new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            if (HttpContext.Session.GetString(OtpVerifiedKey) != "true")
                return RedirectToAction(nameof(ForgotPassword));

            var email = HttpContext.Session.GetString(OtpEmailKey);
            var token = HttpContext.Session.GetString(ResetTokenKey);

            if (email == null || token == null ||
                !string.Equals(email, model.Email,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(token, model.Token, StringComparison.Ordinal))
            {
                ClearOtpSession();
                return RedirectToAction(nameof(ForgotPassword));
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                ClearOtpSession();
                return RedirectToAction(nameof(ForgotPassword));
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                token,
                model.Password);

            if (result.Succeeded)
            {
                ClearOtpSession();

                return RedirectToAction(
                    nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }


        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // OPTIONAL EMAIL CONFIRMATION
        // These actions remain available for compatibility,
        // but email confirmation is no longer required for login.

        [AllowAnonymous]
        [HttpGet]
        public IActionResult RegisterConfirmation()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(
            string? userId,
            string? token)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(token))
            {
                return View("ConfirmEmailError");
            }

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return View("ConfirmEmailError");
            }

            try
            {
                var decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(token));

                var result = await _userManager.ConfirmEmailAsync(
                    user,
                    decodedToken);

                if (result.Succeeded)
                {
                    return View("ConfirmEmailSuccess");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Email confirmation failed.");
            }

            return View("ConfirmEmailError");
        }

        // RESEND CONFIRMATION
        // No longer necessary for login, but kept for compatibility.

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResendConfirmation()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResendConfirmation(
            ResendConfirmationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            return RedirectToAction(
                nameof(ResendConfirmationConfirmation));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResendConfirmationConfirmation()
        {
            return View();
        }

        // LOGOUT

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        // ACCESS DENIED

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}

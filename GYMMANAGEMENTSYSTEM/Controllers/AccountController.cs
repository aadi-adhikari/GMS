using GYMMANAGEMENTSYSTEM.Models;
using GYMMANAGEMENTSYSTEM.Services;
using GYMMANAGEMENTSYSTEM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GYMMANAGEMENTSYSTEM.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<Users> signInManager;
        private readonly UserManager<Users> userManager;

        private readonly RoleManager<IdentityRole> roleManager;

        private readonly IEmailService emailService;

        private readonly IWebHostEnvironment webHostEnvironment;

        public AccountController(SignInManager<Users> signInManager, UserManager<Users> userManager, RoleManager<IdentityRole> roleManager, IEmailService emailService, IWebHostEnvironment webHostEnvironment)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.roleManager = roleManager;
            this.emailService = emailService;
            this.webHostEnvironment = webHostEnvironment;

        }
        [HttpGet]

        public IActionResult Login()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var result = await signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false
               );
            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }
            ModelState.AddModelError(string.Empty, "Invalid Login Attempt");
            return View(model);
        }
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new Users
            {
                FullName = model.Name,
                UserName = model.Email,
                NormalizedUserName = model.Email.ToUpper(),
                Email = model.Email,
            };

            var result = await userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                var roleExist = await roleManager.RoleExistsAsync("User");

                if (!roleExist)
                {
                    var role = new IdentityRole("User");
                    var roleResult = await roleManager.CreateAsync(role);

                    if (!roleResult.Succeeded)
                    {
                        foreach (var error in roleResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }

                        return View(model);
                    }
                }

                var addToRoleResult = await userManager.AddToRoleAsync(user, "User");

                if (!addToRoleResult.Succeeded)
                {
                    foreach (var error in addToRoleResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }

                    return View(model);
                }

                await signInManager.SignInAsync(user, isPersistent: false);

                return RedirectToAction("Login", "Account");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }
        [HttpGet]
        public IActionResult VerifyEmail()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await userManager.FindByEmailAsync(model.Email);

            if(user == null)
            {
                ModelState.AddModelError("", "User not found!");
                return View(model);
            }
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var resetLink = Url.Action("ChangePassword", "Account", new { email = model.Email, token = resetToken }, Request.Scheme);

            var subject = "ResetPassword";
            var body = $"Please reset your password by clicking here: <a href='{resetLink}'> Reset Password</a>";


            await emailService.SendEmailAsync(model.Email, subject, body);

            return RedirectToAction("EmailSent", "Account");
            
        }
        [HttpGet]
        public IActionResult ChangePassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                return RedirectToAction("VerifyEmail", "Account");
            }
            var model = new ChangePasswordViewModel
            {
                Email = email,
                Token = token,
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ModelState.AddModelError("", "Something went wrong");
                return View(model);
            }
            var user = await userManager.FindByEmailAsync(model.Email);
            if(user == null)
            {
                ModelState.AddModelError("", "User not Found");
                return View(model);
            }
            var resetResult = await userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

            if (!resetResult.Succeeded)
            {
                foreach(var error in resetResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            else
            {
                return RedirectToAction("Login", "Account");
            }
            return View(model);
           
        }
        [HttpGet]
        public IActionResult EmailSent()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UpdateProfile(ProfileViewModel model, string? returnUrl)
        {
            var user = await userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            if (model.ProfilePicture is { Length: > 5 * 1024 * 1024 } || !IsSupportedImage(model.ProfilePicture))
            {
                ModelState.AddModelError(nameof(model.ProfilePicture), "Choose a PNG, JPEG, GIF, or WebP image smaller than 5 MB.");
            }

            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] = string.Join(" ", ModelState.Values
                    .SelectMany(value => value.Errors)
                    .Select(error => error.ErrorMessage));
                return RedirectToLocal(returnUrl);
            }

            var emailOwner = await userManager.FindByEmailAsync(model.Email);
            if (emailOwner != null && emailOwner.Id != user.Id)
            {
                TempData["ProfileError"] = "That email address is already in use.";
                return RedirectToLocal(returnUrl);
            }

            string? uploadedPicturePath = null;
            if (model.ProfilePicture != null)
            {
                var extension = await GetImageExtensionAsync(model.ProfilePicture);
                if (extension == null)
                {
                    TempData["ProfileError"] = "The selected file is not a supported image.";
                    return RedirectToLocal(returnUrl);
                }

                var webRootPath = webHostEnvironment.WebRootPath ?? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot");
                var uploadDirectory = Path.Combine(webRootPath, "uploads", "profiles");
                Directory.CreateDirectory(uploadDirectory);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(uploadDirectory, fileName);
                await using (var stream = System.IO.File.Create(filePath))
                {
                    await model.ProfilePicture.CopyToAsync(stream);
                }
                uploadedPicturePath = $"/uploads/profiles/{fileName}";
            }

            var previousPicturePath = user.ProfilePictureUrl;
            user.FullName = model.FullName.Trim();
            user.Email = model.Email.Trim();
            user.UserName = model.Email.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
            user.Gender = string.IsNullOrWhiteSpace(model.Gender) ? null : model.Gender.Trim();
            user.DateOfBirth = model.DateOfBirth;
            user.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();

            if (model.RemoveProfilePicture || uploadedPicturePath != null)
            {
                user.ProfilePictureUrl = uploadedPicturePath;
            }

            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                if (uploadedPicturePath != null)
                {
                    DeleteProfilePicture(uploadedPicturePath);
                }

                TempData["ProfileError"] = string.Join(" ", updateResult.Errors.Select(error => error.Description));
                return RedirectToLocal(returnUrl);
            }

            await signInManager.RefreshSignInAsync(user);

            if (previousPicturePath != user.ProfilePictureUrl)
            {
                DeleteProfilePicture(previousPicturePath);
            }

            TempData["ProfileMessage"] = "Your profile has been updated.";
            return RedirectToLocal(returnUrl);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? (IActionResult)Redirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }

        private static bool IsSupportedImage(IFormFile? file)
        {
            if (file == null)
            {
                return true;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return file.Length > 0 && file.Length <= 5 * 1024 * 1024
                && extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp";
        }

        private static async Task<string?> GetImageExtensionAsync(IFormFile file)
        {
            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            var bytesRead = await stream.ReadAsync(header);

            if (bytesRead >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ".png";
            if (bytesRead >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255) return ".jpg";
            if (bytesRead >= 6 && (System.Text.Encoding.ASCII.GetString(header, 0, 6) is "GIF87a" or "GIF89a")) return ".gif";
            if (bytesRead >= 12 && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP") return ".webp";
            return null;
        }

        private void DeleteProfilePicture(string? pictureUrl)
        {
            const string uploadPrefix = "/uploads/profiles/";
            if (pictureUrl?.StartsWith(uploadPrefix, StringComparison.Ordinal) != true)
            {
                return;
            }

            var webRootPath = webHostEnvironment.WebRootPath ?? Path.Combine(webHostEnvironment.ContentRootPath, "wwwroot");
            var fileName = Path.GetFileName(pictureUrl[uploadPrefix.Length..]);
            var filePath = Path.Combine(webRootPath, "uploads", "profiles", fileName);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
    }
}

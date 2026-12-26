using System;
using System.Threading.Tasks;
using Blazored.Modal.Services;
using EDI.ApplicationCore.Interfaces;
using EDI.ApplicationCore.Models;
using EDI.Infrastructure.Data;
using EDI.Infrastructure.Identity;
using EDI.Web.Extensions;
using EDI.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Linq;
using Microsoft.AspNetCore.Components.Authorization;
using EDI.Web.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Linq.Dynamic.Core;
using Microsoft.EntityFrameworkCore;
using EDI.Web.Shared;
using Microsoft.Extensions.Caching.Memory;

namespace Web.Controllers
{
    public class SignInController : Controller
    {
        private readonly UserManager<EDIApplicationUser> _userManager;
        private readonly SignInManager<EDIApplicationUser> _signInManager;
        private IModalService _modal;
        private readonly IEmailSender _emailSender;
        private EDIAppSettings EDIAppSettings { get; set; }
        private readonly ServiceContext _dbContext;
        private readonly AppIdentityDbContext _identityContext;
        private readonly ISharedService _sharedService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ICurrentYearService _currentYearService;

        public SignInController(
            UserManager<EDIApplicationUser> userManager,
            SignInManager<EDIApplicationUser> signInManager,
            IEmailSender emailSender,
            ISharedService sharedService,
            IOptions<EDIAppSettings> settings,
            ServiceContext dbContext,
            AppIdentityDbContext identityContext,
            IHttpContextAccessor httpContextAccessor,
            IModalService modal,
            ICurrentYearService currentYearService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _modal = modal;
            _emailSender = emailSender;
            EDIAppSettings = settings.Value;
            _dbContext = dbContext;
            _identityContext = identityContext;
            _sharedService = sharedService;
            _httpContextAccessor = httpContextAccessor;
            _currentYearService = currentYearService;
        }

        [HttpPost("/signin")]
        public async Task<IActionResult> Login([FromForm] string username, [FromForm] string password)
        {
            try
            {
                // 1) Load the user ONCE (fast path using normalized username under the hood)
                var user = await _userManager.FindByNameAsync(username);
                if (user == null)
                {
                    return Redirect("/LoginError/Invalid Credentials.");
                }

                // 2) Check password without re-querying the user again
                var check = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: false);
                if (!check.Succeeded)
                {
                    return Redirect("/LoginError/Invalid Credentials.");
                }

                // 3) Issue auth cookie (sign in)
                await _signInManager.SignInAsync(user, isPersistent: false);

                // 4) Enforce EXACTLY ONE ROLE
                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Count != 1)
                {
                    await _signInManager.SignOutAsync();
                    return Redirect("/LoginError/Account role configuration error. Please contact support.");
                }

                var roleName = roles[0];

                // 5) Get the current year value and caches it for 120 minutes
                var yearId = await _currentYearService.GetCurrentYearIdAsync();

                // 6) If Teacher, validate teacher record exists for this year
                if (roleName == "Teacher")
                {
                    var teacher = await _dbContext.Teachers
                        .AsNoTracking()
                        .FirstOrDefaultAsync(t => t.UserId == user.Id && t.YearId == yearId);

                    if (teacher == null)
                    {
                        await _signInManager.SignOutAsync();
                        return Redirect("./LoginError/This teacher account doesnt exist.");
                    }
                }

                // 7) Continue as before
                return Redirect("./Dashboard/index");
            }
            catch (Exception ex)
            {
                return Redirect("./LoginError/" + ex.Message);
            }         
        }


        [HttpPost("/signout")]
        public async Task<IActionResult> Logout()
        {
            //var username = _httpContextAccessor.HttpContext.User.Identity.Name;
            //if (!string.IsNullOrEmpty(username))
            //{
            //    var user = _identityContext.Users.Where(p => p.UserName == username).FirstOrDefault();
            //    await _sharedService.DeleteUserSessions(user.Id);
            //}

            await _signInManager.SignOutAsync();
            return Redirect("./");
        }

        [HttpPost("/forgotpassword")]
        public async Task<IActionResult> ForgotPassword([FromForm] string email)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (user == null)
                {
                    return Redirect("/");
                }
                else
                {
                    var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var callbackUrl = EDIAppSettings.Host + "Accounts/ResetPassword/resetpassword";
                    string useremail = !string.IsNullOrEmpty(user.UserName) ? user.UserName : user.Email;
                    EmailModel emailmodel = new EmailModel();
                    emailmodel.From = EDIAppSettings.EmailFrom;
                    emailmodel.To = useremail;
                    emailmodel.Subject = "e-EDI Account Information";
                    emailmodel.Body = $"Please click <a href='{callbackUrl}'>here</a> to reset your password.";
                     await _emailSender.SendEmailAsync(emailmodel);

                    return Redirect("./Login");
                }
            }
            catch (Exception ex)
            {
                //_modal.Show<FA.Web.Shared.ErrorWindow>("Error");
                return Redirect("./LoginError/" + ex.Message);
            }
        }


        [HttpPost("/resetpassword")]
        public async Task<IActionResult> ResetPassword([FromForm] string username, [FromForm] string password, [FromForm] string confirmpassword)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(username);

                var message = string.Empty;

                if (user == null)
                {
                    message = "Email is invalid.";
                    return Redirect("/Accounts/ResetPassword/"+ message);
                }
                else
                {
                    //var userrole = _identityContext.UserRoles.Where(p => p.UserId == user.Id).FirstOrDefault();

                    //var role = _identityContext.Roles.Where(p => p.Id == userrole.RoleId).FirstOrDefault();

                    var roles = await _userManager.GetRolesAsync(user);
                    if (!roles.Contains("Administrator"))
                    {
                        return Redirect("./LoginError/You do not have the permission.");
                    }
                    var roleName = roles[0];

                    if (roleName != "Administrator")
                    {
                        return Redirect("./LoginError/You do not have the permission.");
                    }
                    else
                    {


                        if (string.IsNullOrEmpty(password))
                        {
                            message = "Password is invalid.";
                            return Redirect("/Accounts/ResetPassword/" + message);
                        }
                        else if (string.IsNullOrEmpty(confirmpassword))
                        {
                            message = "Confirm Password is invalid.";
                            return Redirect("/Accounts/ResetPassword/" + message);
                        }
                        else if (!password.Equals(confirmpassword))
                        {
                            message = "The password and confirmation password do not match.";
                            return Redirect("/Accounts/ResetPassword/" + message);
                        }
                        else if (!ValidateExtension.IsPasswordValid(password))
                        {
                            message = "Password Rules: Minimum eight characters, at least one uppercase letter, one lowercase letter, one number and one special character.";
                            return Redirect("/Accounts/ResetPassword/" + message);
                        }
                        else
                        {
                            var newPassword = _userManager.PasswordHasher.HashPassword(user, password);
                            user.PasswordHash = newPassword;
                            var result = await _userManager.UpdateAsync(user);

                            if (result.Succeeded)
                            {
                                return Redirect("/Login");
                            }
                            else
                            {
                                message = "Internal Error. Please contact administrator.";
                                return Redirect("/Accounts/ResetPassword/" + message);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //_modal.Show<FA.Web.Shared.ErrorWindow>("Error");
                return Redirect("./Accounts/ResetPassword/" + ex.Message);
            }
        }
    }
}
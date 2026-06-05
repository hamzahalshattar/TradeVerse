// File: Areas/Identity/Pages/Account/Register.cshtml.cs
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly ApplicationDbContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "الاسم الأول مطلوب.")]
            [Display(Name = "الاسم الأول")]
            public string FirstName { get; set; }

            [Required(ErrorMessage = "اسم العائلة مطلوب.")]
            [Display(Name = "اسم العائلة")]
            public string LastName { get; set; }

            [Required(ErrorMessage = "يرجى اختيار نوع الحساب.")]
            [Display(Name = "التسجيل كـ")]
            public string UserType { get; set; }

            [Display(Name = "اسم الشركة")]
            public string CompanyName { get; set; }

            [Display(Name = "المناطق المغطاة")]
            public string CoveredRegions { get; set; }

            [Required(ErrorMessage = "البريد الإلكتروني مطلوب.")]
            [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
            [Display(Name = "البريد الإلكتروني")]
            public string Email { get; set; }

            [Required(ErrorMessage = "العنوان مطلوب.")]
            [Display(Name = "العنوان")]
            public string Address { get; set; }

            [Required(ErrorMessage = "المدينة مطلوبة.")]
            [Display(Name = "المدينة")]
            public string City { get; set; }

            [Required(ErrorMessage = "الرمز البريدي مطلوب.")]
            [Display(Name = "الرمز البريدي")]
            public string PostalCode { get; set; }

            [Required(ErrorMessage = "كلمة المرور مطلوبة.")]
            [StringLength(100, ErrorMessage = "يجب أن تكون {0} بين {2} و {1} حرفاً.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "كلمة المرور")]
            public string Password { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "تأكيد كلمة المرور")]
            [Compare("Password", ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين.")]
            public string ConfirmPassword { get; set; }
        }


        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            if (Input.UserType == "Shipper")
            {
                if (string.IsNullOrWhiteSpace(Input.CompanyName))
                {
                    ModelState.AddModelError("Input.CompanyName", "اسم الشركة مطلوب لشركات الشحن.");
                }
                if (string.IsNullOrWhiteSpace(Input.CoveredRegions))
                {
                    ModelState.AddModelError("Input.CoveredRegions", "المناطق المغطاة مطلوبة لشركات الشحن.");
                }
            }

            if (ModelState.IsValid)
            {
                var user = CreateUser();

                user.FirstName = Input.FirstName;
                user.LastName = Input.LastName;
                user.UserType = Input.UserType;
                user.Address = Input.Address;
                user.City = Input.City;
                user.PostalCode = Input.PostalCode;

                await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");

                    await _userManager.AddToRoleAsync(user, Input.UserType);
                    await _userManager.AddClaimAsync(user, new Claim("UserType", Input.UserType));

                    if (Input.UserType == "Shipper")
                    {
                        var shippingCompany = new ShippingCompany
                        {
                            UserId = user.Id,
                            CompanyName = Input.CompanyName,
                            CoveredRegions = Input.CoveredRegions,
                            IsApproved = false
                        };
                        _context.ShippingCompanies.Add(shippingCompany);
                        await _context.SaveChangesAsync();
                    }

                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {
                        return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = returnUrl });
                    }
                    else
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(returnUrl);
                    }
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return Page();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}

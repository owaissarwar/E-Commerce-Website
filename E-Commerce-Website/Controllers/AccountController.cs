using E_Commerce_Website.DTO;
using E_Commerce_Website.Helpers;
using E_Commerce_Website.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Website.Controllers
{
    public class AccountController : Controller
    {
        private readonly MyDbContext Context;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly EmailService _emailService;

        public AccountController(MyDbContext context, IWebHostEnvironment webHostEnvironment, EmailService emailService)
        {
            Context = context;
            this.webHostEnvironment = webHostEnvironment;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult Signup()
        {
            var role = HttpContext.Session.GetString("Role");
            if (!string.IsNullOrEmpty(role))
            {
                if (role == "Admin")
                {
                    return RedirectToAction("AdminPage", "Admin");
                }
                else if (role == "Customer")
                {
                    return RedirectToAction("Index", "Home");
                }
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Signup(CustomerDto Customerdto)
        {
            if (string.IsNullOrEmpty(Customerdto.CustomerRole))
            {
                Customerdto.CustomerRole = "Customer";
            }

            if (!ModelState.IsValid)
            {
                return View(Customerdto);
            }

            string imageName = "default.png";
            if (Customerdto.CustomerIFormImage != null)
            {
                var firstpath = Path.Combine(webHostEnvironment.WebRootPath, "Upload");
                if (!Directory.Exists(firstpath))
                {
                    Directory.CreateDirectory(firstpath);
                }

                imageName = Guid.NewGuid().ToString() + Path.GetExtension(Customerdto.CustomerIFormImage.FileName);
                var combinepath = Path.Combine(firstpath, imageName);

                using (FileStream stream = new FileStream(combinepath, FileMode.Create))
                {
                    await Customerdto.CustomerIFormImage.CopyToAsync(stream);
                }
            }

            Customer customer = new Customer()
            {
                CustomerId = Guid.NewGuid(),
                CustomerName = Customerdto.CustomerName,
                CustomerEmail = Customerdto.CustomerEmail,
                CustomerPassword = BCrypt.Net.BCrypt.HashPassword(Customerdto.CustomerHashPassword),
                CustomerAddress = Customerdto.CustomerAddress,
                CustomerCity = Customerdto.CustomerCity,
                CustomerGender = Customerdto.CustomerGender,
                CustomerRole = Customerdto.CustomerRole,
                CustomerImage = imageName
            };

            await Context.tbl_customer.AddAsync(customer);
            await Context.SaveChangesAsync();

            TempData["Signup"] = "Signup Successfully! Please login now.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            var role = HttpContext.Session.GetString("Role");

            if (!string.IsNullOrEmpty(role))
            {
                if (role == "Admin")
                {
                    return RedirectToAction("AdminPage", "Admin");
                }
                else if (role == "Customer")
                {
                    return RedirectToAction("Index", "Home");
                }
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string CustomerEmail, string CustomerHashPassword, string? returnUrl = null)
        {
            var customer = await Context.tbl_customer
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.CustomerEmail == CustomerEmail);

            if (customer != null && BCrypt.Net.BCrypt.Verify(CustomerHashPassword, customer.CustomerPassword))
            {
                HttpContext.Session.SetString("CustomerName", customer.CustomerName);
                HttpContext.Session.SetString("CustomerId", customer.CustomerId.ToString());
                HttpContext.Session.SetString("Role", customer.CustomerRole);
                HttpContext.Session.SetString("CustomerImage", customer.CustomerImage ?? "default.png");

                TempData["Login"] = "Login Successfully!";

                if (string.Equals(customer.CustomerRole?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction("AdminPage", "Admin");
                }
                else if (string.Equals(customer.CustomerRole?.Trim(), "Customer", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    var pendingProductId = HttpContext.Session.GetString("PendingProductId");
                    if (!string.IsNullOrEmpty(pendingProductId))
                    {
                        HttpContext.Session.Remove("PendingProductId");
                        return RedirectToAction("Checkout", "Product", new { id = Guid.Parse(pendingProductId) });
                    }

                    return RedirectToAction("Index", "Home");
                }
            }

            ViewBag.ReturnUrl = returnUrl;
            ModelState.AddModelError(string.Empty, "Invalid Email or Password!");
            return View();
        }

        // ==================== FORGOT PASSWORD (OTP-BASED) ====================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string CustomerEmail)
        {
            if (string.IsNullOrWhiteSpace(CustomerEmail))
            {
                ViewBag.Error = "Please enter your email address.";
                return View();
            }

            var customer = await Context.tbl_customer
                .FirstOrDefaultAsync(x => x.CustomerEmail == CustomerEmail.Trim());

            if (customer == null)
            {
                ViewBag.Error = "Is email se koi account registered nahi hai.";
                return View();
            }

            var otp = new Random().Next(100000, 999999).ToString();

            HttpContext.Session.SetString("ResetEmail", customer.CustomerEmail);
            HttpContext.Session.SetString("ResetOtp", otp);
            HttpContext.Session.SetString("ResetOtpExpiry", DateTime.UtcNow.AddMinutes(10).ToString("O"));
            HttpContext.Session.Remove("ResetOtpVerified");

            try
            {
                var body = $@"
                    <h3>Assalam-o-Alaikum {customer.CustomerName},</h3>
                    <p>Aapke password reset karne ka OTP code neeche hai:</p>
                    <h2 style='letter-spacing: 4px; color: #0d6efd;'>{otp}</h2>
                    <p>Yeh OTP <strong>10 minutes</strong> tak valid hai. Agar aapne yeh request nahi ki toh is email ko ignore karein.</p>";

                await _emailService.SendEmailAsync(customer.CustomerEmail, "Password Reset OTP", body);
            }
            catch
            {
                ViewBag.Error = "Email bhejne mein masla aaya. Thodi der baad dobara koshish karein.";
                return View();
            }

            TempData["OtpMessage"] = "Aapki email par 6-digit OTP bhej diya gaya hai.";
            return RedirectToAction(nameof(VerifyOtp));
        }

        [HttpGet]
        public IActionResult VerifyOtp()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            ViewBag.Email = email;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(string otp)
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            var savedOtp = HttpContext.Session.GetString("ResetOtp");
            var expiryStr = HttpContext.Session.GetString("ResetOtpExpiry");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(savedOtp) || string.IsNullOrEmpty(expiryStr))
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            ViewBag.Email = email;

            if (!DateTime.TryParse(expiryStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime expiry) || DateTime.UtcNow > expiry)
            {
                ViewBag.Error = "OTP expire ho gaya hai. Dobara naya OTP request karein.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(otp) || otp.Trim() != savedOtp)
            {
                ViewBag.Error = "Galat OTP! Dobara check karke darj karein.";
                return View();
            }

            HttpContext.Session.SetString("ResetOtpVerified", "true");
            return RedirectToAction(nameof(ResetPassword));
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            var verified = HttpContext.Session.GetString("ResetOtpVerified");

            if (string.IsNullOrEmpty(email) || verified != "true")
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string newPassword, string confirmPassword)
        {
            var email = HttpContext.Session.GetString("ResetEmail");
            var verified = HttpContext.Session.GetString("ResetOtpVerified");

            if (string.IsNullOrEmpty(email) || verified != "true")
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                ViewBag.Error = "Password kam az kam 6 characters ka hona chahiye.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "New Password aur Confirm Password match nahi kar rahe.";
                return View();
            }

            var customer = await Context.tbl_customer.FirstOrDefaultAsync(x => x.CustomerEmail == email);
            if (customer == null)
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            customer.CustomerPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await Context.SaveChangesAsync();

            HttpContext.Session.Remove("ResetEmail");
            HttpContext.Session.Remove("ResetOtp");
            HttpContext.Session.Remove("ResetOtpExpiry");
            HttpContext.Session.Remove("ResetOtpVerified");

            TempData["Signup"] = "Password successfully reset ho gaya! Ab naye password se login karein.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace portfolio.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _configuration;

        public AccountController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string username,
            string password)
        {
            var editorUsername =
                _configuration["EditorAccount:Username"];

            var editorPassword =
                _configuration["EditorAccount:Password"];

            if (string.IsNullOrWhiteSpace(editorUsername) ||
                string.IsNullOrWhiteSpace(editorPassword))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Editor account is not configured."
                );

                return View();
            }

            if (username != editorUsername ||
                password != editorPassword)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid username or password."
                );

                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, editorUsername),
                new Claim(ClaimTypes.Role, "Editor")
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal
            );

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Index", "Home");
        }
    }
}

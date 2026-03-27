// Controllers/AccountController.cs
using ContainerManager.Web.Models.ViewModels;
using ContainerManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContainerManager.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _authService;
        private readonly DbHelper _dbHelper;

        public AccountController(AuthService authService, DbHelper dbHelper)
        {
            _authService = authService;
            _dbHelper = dbHelper;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (_authService.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _authService.LoginAsync(model);
            if (result)
            {
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Неверный email или пароль");
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (_authService.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (_dbHelper.IsEmailExists(model.Email))
            {
                ModelState.AddModelError("Email", "Пользователь с таким Email уже зарегистрирован");
                return View(model);
            }

            bool result = _dbHelper.CreateUser(model.FullName, model.Email, model.Password, model.Role);

            if (result)
            {
                TempData["SuccessMessage"] = "Регистрация успешна! Теперь вы можете войти.";
                return RedirectToAction("Login");
            }

            ModelState.AddModelError("", "Ошибка при регистрации");
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
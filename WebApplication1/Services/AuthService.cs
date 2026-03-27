// Services/AuthService.cs
using ContainerManager.Web.Models;
using ContainerManager.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace ContainerManager.Web.Services
{
    public class AuthService
    {
        private readonly DbHelper _dbHelper;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(DbHelper dbHelper, IHttpContextAccessor httpContextAccessor)
        {
            _dbHelper = dbHelper;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> LoginAsync(LoginViewModel model)
        {
            var user = _dbHelper.AuthenticateUser(model.Email, model.Password);
            if (user == null) return false;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, "Cookies");
            var principal = new ClaimsPrincipal(identity);

            await _httpContextAccessor.HttpContext!.SignInAsync("Cookies", principal);
            return true;
        }

        public async Task LogoutAsync()
        {
            await _httpContextAccessor.HttpContext!.SignOutAsync("Cookies");
        }

        public User? GetCurrentUser()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true) return null;

            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return null;

            return _dbHelper.GetUserById(int.Parse(userIdClaim.Value));
        }

        public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
        public bool IsOperator => GetCurrentUser()?.IsOperator ?? false;
        public int? CurrentUserId => int.TryParse(_httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int id) ? id : null;
    }
}
// Models/User.cs
namespace ContainerManager.Web.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Role { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";

        public bool IsOperator => Role == "оператор";
    }
}
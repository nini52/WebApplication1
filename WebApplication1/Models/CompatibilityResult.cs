// Models/CompatibilityResult.cs
namespace ContainerManager.Web.Models
{
    public class CompatibilityResult
    {
        public bool IsCompatible { get; set; }
        public bool StrictCompatibility { get; set; }
        public string Message { get; set; } = "";
        public bool Warning { get; set; }
    }
}
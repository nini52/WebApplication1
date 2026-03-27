// Models/Cargo.cs
namespace ContainerManager.Web.Models
{
    public class Cargo
    {
        public int Id { get; set; }
        public string CargoName { get; set; } = "";
        public string CargoCategory { get; set; } = "";
        public string? CargoSubCategory { get; set; }
        public decimal? Density { get; set; }
        public bool MoistureSensitivity { get; set; }
        public bool RequiresVentilation { get; set; }
        public string? RecommendedContainerType { get; set; }

        public string DisplayName => $"{CargoName} ({CargoCategory})";
    }
}
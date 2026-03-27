// Models/ContainerLoading.cs
namespace ContainerManager.Web.Models
{
    public class ContainerLoading
    {
        public int Id { get; set; }
        public int ContainerId { get; set; }
        public int CargoId { get; set; }
        public DateTime LoadingDate { get; set; }
        public decimal CargoWeight { get; set; }
        public decimal OccupiedVolume { get; set; }
        public decimal UtilizationPercent { get; set; }
        public string Status { get; set; } = "Загружен";
        public int OperatorId { get; set; }
        public string? Notes { get; set; }

        public Container? Container { get; set; }
        public Cargo? Cargo { get; set; }
        public User? Operator { get; set; }

        public bool IsActive => Status == "Загружен";
    }
}
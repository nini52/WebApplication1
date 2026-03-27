// Models/ContainerOrder.cs
namespace ContainerManager.Web.Models
{
    public class ContainerOrder
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ContainerId { get; set; }
        public int? CargoId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = "Ожидает";
        public string? Notes { get; set; }
        public decimal? RequestedWeight { get; set; }
        public decimal? RequestedVolume { get; set; }
        public DateTime? ProcessedDate { get; set; }
        public string? ProcessedBy { get; set; }
        public string? RejectionReason { get; set; }

        public User? User { get; set; }
        public Container? Container { get; set; }
        public Cargo? Cargo { get; set; }
    }
}
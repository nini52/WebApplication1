using System.ComponentModel.DataAnnotations;

namespace ContainerManager.Web.Models.ViewModels
{
    public class CreateOrderViewModel
    {
        public int ContainerId { get; set; }

        public int? CargoId { get; set; }

        [Display(Name = "Вес груза (кг)")]
        public decimal? RequestedWeight { get; set; }

        [Display(Name = "Объем груза (м³)")]
        public decimal? RequestedVolume { get; set; }

        [Display(Name = "Примечания")]
        public string? Notes { get; set; }

        public List<Cargo> AvailableCargos { get; set; } = new();
        public Container? Container { get; set; }
    }
}
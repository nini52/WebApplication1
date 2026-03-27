// Models/ViewModels/CreateLoadingViewModel.cs
using System.ComponentModel.DataAnnotations;

namespace ContainerManager.Web.Models.ViewModels
{
    public class CreateLoadingViewModel
    {
        public int ContainerId { get; set; }
        public int CargoId { get; set; }

        [Required(ErrorMessage = "Введите вес груза")]
        [Range(1, double.MaxValue, ErrorMessage = "Вес должен быть больше 0")]
        [Display(Name = "Вес груза (кг)")]
        public decimal Weight { get; set; }

        [Required(ErrorMessage = "Введите занимаемый объем")]
        [Range(0.1, double.MaxValue, ErrorMessage = "Объем должен быть больше 0")]
        [Display(Name = "Объем груза (м³)")]
        public decimal Volume { get; set; }

        [Display(Name = "Примечания")]
        public string? Notes { get; set; }

        public Container? Container { get; set; }
        public Cargo? Cargo { get; set; }
    }
}
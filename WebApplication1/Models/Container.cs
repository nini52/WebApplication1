// Models/Container.cs
namespace ContainerManager.Web.Models
{
    public class Container
    {
        public int IdContainer { get; set; }
        public string ContainerNumber { get; set; } = "";
        public string ContainerType { get; set; } = "";
        public string? SizeDescription { get; set; }
        public decimal LengthInside { get; set; }
        public decimal WidthInside { get; set; }
        public decimal HeightInside { get; set; }
        public decimal TareWeight { get; set; }
        public decimal? DoorWidth { get; set; }
        public decimal MaxPayload { get; set; }
        public bool IsAvailable { get; set; } = true;
        public string? ImagePath { get; set; }

        public decimal Volume => LengthInside * WidthInside * HeightInside;
        public string DisplayName => $"{ContainerNumber} - {ContainerType}";
        public string StatusText => IsAvailable ? "Доступен" : "Занят";
        public string StatusClass => IsAvailable ? "available" : "occupied";
    }
}
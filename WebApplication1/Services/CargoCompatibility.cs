// Services/CargoCompatibility.cs
using ContainerManager.Web.Models;

namespace ContainerManager.Web.Services
{
    public static class CargoCompatibility
    {
        private static readonly Dictionary<string, List<string>> _incompatibleCargos = new()
        {
            ["Наливные"] = new List<string> { "Стандартный", "Open Top", "Flat Rack", "Platform", "Half Height", "Pallet Wide", "High-Cube" },
            ["Скоропортящиеся"] = new List<string> { "Open Top", "Flat Rack", "Platform", "Half Height", "Bulk", "Tank" },
            ["Сыпучие"] = new List<string> { "Рефрижератор", "Tank", "Flat Rack", "Platform", "Pallet Wide" },
            ["Негабаритные"] = new List<string> { "Рефрижератор", "Tank", "Half Height", "Bulk" },
            ["Химические"] = new List<string> { "Рефрижератор", "Стандартный", "Open Top", "Pallet Wide" },
            ["Генеральные грузы"] = new List<string> { "Tank", "Bulk" }
        };

        private static readonly Dictionary<string, ContainerRequirement> _requiredContainerTypes = new()
        {
            ["Зерно (пшеница)"] = new ContainerRequirement
            {
                RequiredTypes = new List<string> { "Half Height", "Bulk" },
                RequiresVentilation = true,
                MoistureProof = true,
                Reason = "Зерно требует вентиляции и защиты от влаги"
            },
            ["Уголь каменный"] = new ContainerRequirement
            {
                RequiredTypes = new List<string> { "Half Height", "Open Top" },
                RequiresVentilation = false,
                MoistureProof = false,
                Reason = "Уголь удобно загружать через открытый верх"
            },
            ["Цемент"] = new ContainerRequirement
            {
                RequiredTypes = new List<string> { "Half Height", "Bulk" },
                RequiresVentilation = true,
                MoistureProof = true,
                Reason = "Цемент боится влаги и требует вентиляции"
            },
            ["Овощи/Фрукты"] = new ContainerRequirement
            {
                RequiredTypes = new List<string> { "Рефрижератор" },
                RequiresVentilation = true,
                MoistureProof = true,
                Reason = "Овощи и фрукты требуют охлаждения"
            },
            ["Металлопрокат"] = new ContainerRequirement
            {
                RequiredTypes = new List<string> { "Open Top", "Flat Rack", "Platform" },
                RequiresVentilation = false,
                MoistureProof = false,
                Reason = "Металлопрокат удобно загружать сверху"
            }
        };

        public static CompatibilityResult CheckStrictCompatibility(Cargo cargo, Container container)
        {
            if (cargo == null || container == null)
                return new CompatibilityResult
                {
                    IsCompatible = false,
                    StrictCompatibility = false,
                    Message = "Ошибка: не указан груз или контейнер"
                };

            var result = new CompatibilityResult
            {
                IsCompatible = true,
                StrictCompatibility = true,
                Message = "Груз совместим с контейнером"
            };

            if (_requiredContainerTypes.ContainsKey(cargo.CargoName))
            {
                var requirement = _requiredContainerTypes[cargo.CargoName];

                bool typeMatches = requirement.RequiredTypes.Any(t =>
                    container.ContainerType.Contains(t) || t.Contains(container.ContainerType));

                if (!typeMatches)
                {
                    result.IsCompatible = false;
                    result.StrictCompatibility = false;
                    result.Message = $"❌ Груз '{cargo.CargoName}' можно перевозить ТОЛЬКО в контейнерах типа: {string.Join(", ", requirement.RequiredTypes)}";
                    return result;
                }

                if (requirement.RequiresVentilation && !DoesContainerSupportVentilation(container))
                {
                    result.IsCompatible = false;
                    result.StrictCompatibility = false;
                    result.Message = $"❌ Груз '{cargo.CargoName}' требует вентиляции, но контейнер '{container.ContainerType}' не подходит";
                    return result;
                }

                if (requirement.MoistureProof && !IsContainerMoistureProof(container))
                {
                    result.IsCompatible = false;
                    result.StrictCompatibility = false;
                    result.Message = $"❌ Груз '{cargo.CargoName}' требует защиты от влаги, но контейнер '{container.ContainerType}' не подходит";
                    return result;
                }

                result.Message = $"✓ Груз '{cargo.CargoName}' совместим с контейнером '{container.ContainerType}'";
                return result;
            }

            if (_incompatibleCargos.ContainsKey(cargo.CargoCategory))
            {
                var incompatibleTypes = _incompatibleCargos[cargo.CargoCategory];
                if (incompatibleTypes.Any(t => container.ContainerType.Contains(t)))
                {
                    result.IsCompatible = false;
                    result.StrictCompatibility = false;
                    result.Message = $"❌ Груз категории '{cargo.CargoCategory}' НЕЛЬЗЯ загружать в контейнер типа '{container.ContainerType}'";
                    return result;
                }
            }

            if (!string.IsNullOrEmpty(cargo.RecommendedContainerType))
            {
                if (!container.ContainerType.Contains(cargo.RecommendedContainerType) &&
                    !cargo.RecommendedContainerType.Contains(container.ContainerType))
                {
                    result.IsCompatible = false;
                    result.StrictCompatibility = false;
                    result.Message = $"❌ Груз '{cargo.CargoName}' рекомендуется загружать в контейнер типа '{cargo.RecommendedContainerType}'";
                    return result;
                }
            }

            return result;
        }

        private static bool DoesContainerSupportVentilation(Container container)
        {
            var ventilatedTypes = new[] { "Open Top", "Half Height", "Platform", "Flat Rack" };
            return ventilatedTypes.Any(t => container.ContainerType.Contains(t));
        }

        private static bool IsContainerMoistureProof(Container container)
        {
            var sealedTypes = new[] { "Стандартный", "Рефрижератор", "Tank", "High-Cube", "Pallet Wide" };
            return sealedTypes.Any(t => container.ContainerType.Contains(t));
        }

        public static List<Cargo> GetStrictlyCompatibleCargos(Container container, List<Cargo> allCargos)
        {
            return allCargos
                .Where(c => CheckStrictCompatibility(c, container).StrictCompatibility)
                .ToList();
        }
    }

    public class ContainerRequirement
    {
        public List<string> RequiredTypes { get; set; } = new();
        public bool RequiresVentilation { get; set; }
        public bool MoistureProof { get; set; }
        public string Reason { get; set; } = "";
    }
}
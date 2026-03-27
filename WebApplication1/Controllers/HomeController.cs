// Controllers/HomeController.cs
using ContainerManager.Web.Models;
using ContainerManager.Web.Models.ViewModels;
using ContainerManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ContainerManager.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly DbHelper _dbHelper;
        private readonly AuthService _authService;

        public HomeController(DbHelper dbHelper, AuthService authService)
        {
            _dbHelper = dbHelper;
            _authService = authService;
        }

        public IActionResult Index()
        {
            // Получаем данные для статистики
            var containers = _dbHelper.GetAllContainers();
            var cargos = _dbHelper.GetAllCargos();
            var loadings = _dbHelper.GetAllLoadings();

            // Устанавливаем данные в ViewBag для отображения на главной странице
            ViewBag.ContainersCount = containers.Count;
            ViewBag.CargosCount = cargos.Count;
            ViewBag.ActiveLoadingsCount = loadings.Count(l => l.Status == "Загружен");
            ViewBag.AvailableContainersCount = containers.Count(c => c.IsAvailable);

            // Данные для авторизации
            ViewBag.IsAuthenticated = _authService.IsAuthenticated;
            ViewBag.IsOperator = _authService.IsOperator;
            ViewBag.User = _authService.GetCurrentUser();

            return View();
        }

        public IActionResult Containers()
        {
            var containers = _dbHelper.GetAllContainers();
            ViewBag.IsAuthenticated = _authService.IsAuthenticated;
            ViewBag.IsOperator = _authService.IsOperator;
            ViewBag.User = _authService.GetCurrentUser();
            return View(containers);
        }

        public IActionResult ContainerDetails(int id)
        {
            var container = _dbHelper.GetContainerById(id);
            if (container == null)
            {
                return NotFound();
            }

            var loadings = _dbHelper.GetAllLoadings()
                .Where(l => l.ContainerId == id)
                .OrderByDescending(l => l.LoadingDate)
                .ToList();

            var compatibleCargos = CargoCompatibility.GetStrictlyCompatibleCargos(container, _dbHelper.GetAllCargos());

            ViewBag.Loadings = loadings;
            ViewBag.CompatibleCargos = compatibleCargos;
            ViewBag.IsAuthenticated = _authService.IsAuthenticated;
            ViewBag.IsOperator = _authService.IsOperator;
            ViewBag.User = _authService.GetCurrentUser();

            return View(container);
        }

        public IActionResult Cargos(string category = "", string search = "")
        {
            var cargos = _dbHelper.GetAllCargos();

            if (!string.IsNullOrEmpty(category))
            {
                cargos = cargos.Where(c => c.CargoCategory == category).ToList();
            }

            if (!string.IsNullOrEmpty(search))
            {
                cargos = cargos.Where(c => c.CargoName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                           (c.CargoSubCategory?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
            }

            var categories = _dbHelper.GetCargoCategories();

            ViewBag.Categories = categories;
            ViewBag.SelectedCategory = category;
            ViewBag.Search = search;
            ViewBag.IsAuthenticated = _authService.IsAuthenticated;
            ViewBag.IsOperator = _authService.IsOperator;
            ViewBag.User = _authService.GetCurrentUser();

            return View(cargos);
        }

        public IActionResult CargoDetails(int id)
        {
            var cargo = _dbHelper.GetCargoById(id);
            if (cargo == null)
            {
                return NotFound();
            }

            var loadings = _dbHelper.GetAllLoadings()
                .Where(l => l.CargoId == id)
                .OrderByDescending(l => l.LoadingDate)
                .ToList();

            ViewBag.Loadings = loadings;
            ViewBag.IsAuthenticated = _authService.IsAuthenticated;
            ViewBag.IsOperator = _authService.IsOperator;
            ViewBag.User = _authService.GetCurrentUser();

            return View(cargo);
        }

        [Authorize]
        public IActionResult Orders()
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var orders = user.IsOperator
                ? _dbHelper.GetAllOrders()
                : _dbHelper.GetOrdersByUserId(user.Id);

            ViewBag.IsOperator = user.IsOperator;
            ViewBag.User = user;

            return View(orders);
        }

        [HttpGet]
        [Authorize]
        [Route("Home/CreateOrder/{id}")]
        public IActionResult CreateOrder(int id)
        {
            try
            {
                var container = _dbHelper.GetContainerById(id);
                if (container == null)
                {
                    TempData["Error"] = "Контейнер не найден";
                    return RedirectToAction("Containers");
                }

                if (!container.IsAvailable)
                {
                    TempData["Error"] = "Этот контейнер уже занят";
                    return RedirectToAction("ContainerDetails", new { id = id });
                }

                var allCargos = _dbHelper.GetAllCargos();
                var compatibleCargos = CargoCompatibility.GetStrictlyCompatibleCargos(container, allCargos);

                var viewModel = new CreateOrderViewModel
                {
                    ContainerId = id,
                    Container = container,
                    AvailableCargos = compatibleCargos
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Ошибка: {ex.Message}";
                return RedirectToAction("Containers");
            }
        }

        [HttpPost]
[Authorize]
[ValidateAntiForgeryToken]
public IActionResult CreateOrder(CreateOrderViewModel model)
{
    try
    {
        var container = _dbHelper.GetContainerById(model.ContainerId);
        if (container == null || !container.IsAvailable)
        {
            TempData["Error"] = "Контейнер недоступен";
            return RedirectToAction("Containers");
        }

        var user = _authService.GetCurrentUser();
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        // Проверка веса и объема
        if (model.RequestedWeight.HasValue && model.RequestedWeight > container.MaxPayload)
        {
            TempData["Error"] = $"Вес груза превышает грузоподъемность контейнера (макс: {container.MaxPayload:F0} кг)";
            return RedirectToAction("ContainerDetails", new { id = model.ContainerId });
        }

        if (model.RequestedVolume.HasValue && model.RequestedVolume > container.Volume)
        {
            TempData["Error"] = $"Объем груза превышает объем контейнера (макс: {container.Volume:F2} м³)";
            return RedirectToAction("ContainerDetails", new { id = model.ContainerId });
        }

        var order = new ContainerOrder
        {
            UserId = user.Id,
            ContainerId = model.ContainerId,
            CargoId = model.CargoId,
            OrderDate = DateTime.Now,
            Status = "Ожидает",
            Notes = model.Notes,
            RequestedWeight = model.RequestedWeight,
            RequestedVolume = model.RequestedVolume
        };

        if (_dbHelper.CreateOrder(order))
        {
            TempData["Success"] = $"✅ Заказ #{order.Id} успешно создан! Ожидайте подтверждения оператора.";
            return RedirectToAction("Orders");
        }
        else
        {
            TempData["Error"] = "❌ Ошибка при создании заказа";
            model.Container = container;
            model.AvailableCargos = CargoCompatibility.GetStrictlyCompatibleCargos(container, _dbHelper.GetAllCargos());
            return View(model);
        }
    }
    catch (Exception ex)
    {
        TempData["Error"] = $"Ошибка: {ex.Message}";
        return RedirectToAction("Containers");
    }
}

        [Authorize]
        public IActionResult CancelOrder(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _dbHelper.GetAllOrders().FirstOrDefault(o => o.Id == id);
            if (order == null)
            {
                return NotFound();
            }

            if (!user.IsOperator && order.UserId != user.Id)
            {
                return Forbid();
            }

            if (order.Status != "Ожидает")
            {
                TempData["Error"] = "Можно отменить только ожидающие заказы";
                return RedirectToAction("Orders");
            }

            if (_dbHelper.CancelOrder(id))
            {
                TempData["Success"] = $"✅ Заказ #{id} отменен";
            }
            else
            {
                TempData["Error"] = "❌ Ошибка при отмене заказа";
            }

            return RedirectToAction("Orders");
        }

        [Authorize]
        public IActionResult Loadings()
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            var loadings = _dbHelper.GetAllLoadings();
            ViewBag.User = user;

            return View(loadings);
        }

        [Authorize]
        public IActionResult CreateLoading(int containerId, int cargoId)
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            var container = _dbHelper.GetContainerById(containerId);
            var cargo = _dbHelper.GetCargoById(cargoId);

            if (container == null || cargo == null)
            {
                return NotFound();
            }

            var compatibility = CargoCompatibility.CheckStrictCompatibility(cargo, container);
            if (!compatibility.StrictCompatibility)
            {
                TempData["Error"] = compatibility.Message;
                return RedirectToAction("ContainerDetails", new { id = containerId });
            }

            var viewModel = new Models.ViewModels.CreateLoadingViewModel
            {
                ContainerId = containerId,
                CargoId = cargoId,
                Container = container,
                Cargo = cargo
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult CreateLoading(Models.ViewModels.CreateLoadingViewModel model)
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            var container = _dbHelper.GetContainerById(model.ContainerId);
            var cargo = _dbHelper.GetCargoById(model.CargoId);

            if (container == null || cargo == null)
            {
                return NotFound();
            }

            if (!container.IsAvailable)
            {
                TempData["Error"] = "Контейнер уже занят";
                return RedirectToAction("ContainerDetails", new { id = model.ContainerId });
            }

            var compatibility = CargoCompatibility.CheckStrictCompatibility(cargo, container);
            if (!compatibility.StrictCompatibility)
            {
                TempData["Error"] = compatibility.Message;
                return RedirectToAction("ContainerDetails", new { id = model.ContainerId });
            }

            if (model.Weight > container.MaxPayload)
            {
                TempData["Error"] = $"Вес груза превышает грузоподъемность контейнера (макс: {container.MaxPayload:F0} кг)";
                return View(model);
            }

            if (model.Volume > container.Volume)
            {
                TempData["Error"] = $"Объем груза превышает объем контейнера (макс: {container.Volume:F2} м³)";
                return View(model);
            }

            var loading = new ContainerLoading
            {
                ContainerId = model.ContainerId,
                CargoId = model.CargoId,
                LoadingDate = DateTime.Now,
                CargoWeight = model.Weight,
                OccupiedVolume = model.Volume,
                UtilizationPercent = model.Volume / container.Volume * 100,
                Status = "Загружен",
                OperatorId = user.Id,
                Notes = model.Notes
            };

            try
            {
                if (_dbHelper.AddLoading(loading))
                {
                    TempData["Success"] = "Загрузка успешно выполнена!";
                    return RedirectToAction("ContainerDetails", new { id = model.ContainerId });
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return View(model);
        }

        [Authorize]
        public IActionResult CompleteLoading(int id)
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (_dbHelper.CompleteLoading(id))
                {
                    TempData["Success"] = "Загрузка завершена, контейнер освобожден";
                }
                else
                {
                    TempData["Error"] = "Ошибка при завершении загрузки";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Loadings");
        }

        [Authorize]
        public IActionResult ApproveOrder(int id)
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            try
            {
                if (_dbHelper.ApproveOrder(id, user.Id))
                {
                    TempData["Success"] = $"Заказ #{id} подтвержден";
                }
                else
                {
                    TempData["Error"] = "Ошибка при подтверждении заказа";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Orders");
        }

        [Authorize]
        public IActionResult RejectOrder(int id, string reason)
        {
            var user = _authService.GetCurrentUser();
            if (!user?.IsOperator ?? true)
            {
                return RedirectToAction("Index", "Home");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Укажите причину отклонения";
                return RedirectToAction("Orders");
            }

            if (_dbHelper.RejectOrder(id, user.Id, reason))
            {
                TempData["Success"] = $"Заказ #{id} отклонен";
            }
            else
            {
                TempData["Error"] = "Ошибка при отклонении заказа";
            }

            return RedirectToAction("Orders");
        }

        public IActionResult Guest()
        {
            var containers = _dbHelper.GetAllContainers();
            var cargos = _dbHelper.GetAllCargos();
            ViewBag.Containers = containers;
            ViewBag.Cargos = cargos;
            return View();
        }
    }
}
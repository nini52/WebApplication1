// Services/DbHelper.cs
using ContainerManager.Web.Models;
using Microsoft.Data.SqlClient;

namespace ContainerManager.Web.Services
{
    public class DbHelper
    {
        private readonly string _connectionString;

        public DbHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        public SqlConnection GetConnection() => new SqlConnection(_connectionString);

        // Users
        public User? AuthenticateUser(string email, string password)
        {
            string query = "SELECT * FROM Users WHERE Email = @Email AND PasswordHash = @Password";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@Password", password);

                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapUser(reader);
                    }
                }
            }
            return null;
        }

        public User? GetUserById(int id)
        {
            string query = "SELECT * FROM Users WHERE Id = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                con.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapUser(reader);
                    }
                }
            }
            return null;
        }

        public bool CreateUser(string fullName, string email, string password, string role)
        {
            string query = @"
                INSERT INTO Users (Role, FullName, Email, PasswordHash)
                VALUES (@Role, @FullName, @Email, @PasswordHash)";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Role", role);
                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@PasswordHash", password);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public bool IsEmailExists(string email)
        {
            string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Email", email);
                con.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        // Containers
        public List<Container> GetAllContainers()
        {
            var containers = new List<Container>();
            string query = "SELECT * FROM Containers ORDER BY ContainerNumber";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        containers.Add(MapContainer(reader));
                    }
                }
            }
            return containers;
        }

        public List<Container> GetAvailableContainers()
        {
            var containers = new List<Container>();
            string query = "SELECT * FROM Containers WHERE IsAvailable = 1 ORDER BY ContainerNumber";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        containers.Add(MapContainer(reader));
                    }
                }
            }
            return containers;
        }

        public Container? GetContainerById(int id)
        {
            string query = "SELECT * FROM Containers WHERE IdContainer = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                con.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapContainer(reader);
                    }
                }
            }
            return null;
        }

        public bool UpdateContainerImage(int containerId, string? imagePath)
        {
            string query = "UPDATE Containers SET ImagePath = @ImagePath WHERE IdContainer = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@ImagePath", (object?)imagePath ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Id", containerId);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // Cargos
        public List<Cargo> GetAllCargos()
        {
            var cargos = new List<Cargo>();
            string query = "SELECT * FROM CargoTypes ORDER BY CargoCategory, CargoName";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        cargos.Add(MapCargo(reader));
                    }
                }
            }
            return cargos;
        }

        public Cargo? GetCargoById(int id)
        {
            string query = "SELECT * FROM CargoTypes WHERE Id = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                con.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return MapCargo(reader);
                    }
                }
            }
            return null;
        }

        public List<string> GetCargoCategories()
        {
            var categories = new List<string>();
            string query = "SELECT DISTINCT CargoCategory FROM CargoTypes WHERE CargoCategory IS NOT NULL ORDER BY CargoCategory";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        categories.Add(reader[0].ToString() ?? "");
                    }
                }
            }
            return categories;
        }

        // Loadings
        public List<ContainerLoading> GetAllLoadings()
        {
            var loadings = new List<ContainerLoading>();
            string query = @"
                SELECT cl.*, c.*, ct.*, u.*
                FROM ContainerLoadings cl
                JOIN Containers c ON cl.ContainerId = c.IdContainer
                JOIN CargoTypes ct ON cl.CargoId = ct.Id
                JOIN Users u ON cl.OperatorId = u.Id
                ORDER BY cl.LoadingDate DESC";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        loadings.Add(MapLoading(reader));
                    }
                }
            }
            return loadings;
        }

        public bool AddLoading(ContainerLoading loading)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Check compatibility
                        string getInfo = @"
                            SELECT c.*, ct.* 
                            FROM Containers c, CargoTypes ct 
                            WHERE c.IdContainer = @ContainerId AND ct.Id = @CargoId";

                        Container? container = null;
                        Cargo? cargo = null;

                        using (var cmd = new SqlCommand(getInfo, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", loading.ContainerId);
                            cmd.Parameters.AddWithValue("@CargoId", loading.CargoId);

                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    container = MapContainer(reader);
                                    cargo = MapCargo(reader);
                                }
                            }
                        }

                        if (container != null && cargo != null)
                        {
                            var compatibility = CargoCompatibility.CheckStrictCompatibility(cargo, container);
                            if (!compatibility.StrictCompatibility)
                            {
                                throw new Exception(compatibility.Message);
                            }
                        }

                        // Check container availability
                        string checkContainer = "SELECT IsAvailable FROM Containers WHERE IdContainer = @ContainerId";
                        using (var cmd = new SqlCommand(checkContainer, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", loading.ContainerId);
                            var result = cmd.ExecuteScalar();

                            if (result == null || result == DBNull.Value)
                                throw new Exception("Контейнер не найден");

                            bool isAvailable = Convert.ToBoolean(result);
                            if (!isAvailable)
                                throw new Exception("Контейнер уже занят");
                        }

                        // Insert loading
                        string query = @"
                            INSERT INTO ContainerLoadings 
                            (ContainerId, CargoId, LoadingDate, CargoWeight, OccupiedVolume, UtilizationPercent, Status, OperatorId, Notes)
                            VALUES 
                            (@ContainerId, @CargoId, @LoadingDate, @CargoWeight, @OccupiedVolume, @UtilizationPercent, @Status, @OperatorId, @Notes);
                            SELECT SCOPE_IDENTITY();";

                        using (var cmd = new SqlCommand(query, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", loading.ContainerId);
                            cmd.Parameters.AddWithValue("@CargoId", loading.CargoId);
                            cmd.Parameters.AddWithValue("@LoadingDate", loading.LoadingDate);
                            cmd.Parameters.AddWithValue("@CargoWeight", loading.CargoWeight);
                            cmd.Parameters.AddWithValue("@OccupiedVolume", loading.OccupiedVolume);
                            cmd.Parameters.AddWithValue("@UtilizationPercent", loading.UtilizationPercent);
                            cmd.Parameters.AddWithValue("@Status", loading.Status);
                            cmd.Parameters.AddWithValue("@OperatorId", loading.OperatorId);
                            cmd.Parameters.AddWithValue("@Notes", (object?)loading.Notes ?? DBNull.Value);

                            var result = cmd.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                                loading.Id = Convert.ToInt32(result);
                        }

                        // Update container status
                        string updateContainer = "UPDATE Containers SET IsAvailable = 0 WHERE IdContainer = @ContainerId";
                        using (var cmd = new SqlCommand(updateContainer, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", loading.ContainerId);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public bool CompleteLoading(int loadingId)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Get container ID
                        string getLoading = "SELECT ContainerId, Status FROM ContainerLoadings WHERE Id = @Id";
                        int containerId = 0;
                        string status = "";

                        using (var cmd = new SqlCommand(getLoading, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", loadingId);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    containerId = reader.GetInt32(0);
                                    status = reader["Status"]?.ToString() ?? "";
                                }
                                else
                                {
                                    throw new Exception("Загрузка не найдена");
                                }
                            }
                        }

                        if (status != "Загружен")
                            throw new Exception($"Загрузка уже завершена (статус: {status})");

                        // Update loading status
                        string update = "UPDATE ContainerLoadings SET Status = 'Выгружен' WHERE Id = @Id";
                        using (var cmd = new SqlCommand(update, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", loadingId);
                            cmd.ExecuteNonQuery();
                        }

                        // Free container
                        string freeContainer = "UPDATE Containers SET IsAvailable = 1 WHERE IdContainer = @ContainerId";
                        using (var cmd = new SqlCommand(freeContainer, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", containerId);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // Orders
        public List<ContainerOrder> GetOrdersByStatus(string status)
        {
            var orders = new List<ContainerOrder>();
            string query = @"
                SELECT * FROM ContainerOrders
                WHERE Status = @Status
                ORDER BY OrderDate DESC";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Status", status);
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orders.Add(MapOrder(reader));
                    }
                }
            }
            return orders;
        }

        public List<ContainerOrder> GetOrdersByUserId(int userId)
        {
            var orders = new List<ContainerOrder>();
            string query = @"
                SELECT * FROM ContainerOrders
                WHERE UserId = @UserId
                ORDER BY OrderDate DESC";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orders.Add(MapOrder(reader));
                    }
                }
            }
            return orders;
        }

        public List<ContainerOrder> GetAllOrders()
        {
            var orders = new List<ContainerOrder>();
            string query = @"
                SELECT * FROM ContainerOrders
                ORDER BY OrderDate DESC";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orders.Add(MapOrder(reader));
                    }
                }
            }
            return orders;
        }

        public bool CreateOrder(ContainerOrder order)
        {
            string query = @"
        INSERT INTO ContainerOrders 
        (UserId, ContainerId, CargoId, OrderDate, Status, Notes, RequestedWeight, RequestedVolume)
        VALUES 
        (@UserId, @ContainerId, @CargoId, @OrderDate, @Status, @Notes, @RequestedWeight, @RequestedVolume);
        SELECT SCOPE_IDENTITY();";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@UserId", order.UserId);
                cmd.Parameters.AddWithValue("@ContainerId", order.ContainerId);
                cmd.Parameters.AddWithValue("@CargoId", (object?)order.CargoId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@OrderDate", order.OrderDate);
                cmd.Parameters.AddWithValue("@Status", order.Status);
                cmd.Parameters.AddWithValue("@Notes", (object?)order.Notes ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@RequestedWeight", (object?)order.RequestedWeight ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@RequestedVolume", (object?)order.RequestedVolume ?? DBNull.Value);

                con.Open();
                var result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    order.Id = Convert.ToInt32(result);
                    return true;
                }
                return false;
            }
        }

        public bool ApproveOrder(int orderId, int operatorId)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Get order details
                        string getOrder = "SELECT * FROM ContainerOrders WHERE Id = @Id";
                        ContainerOrder? order = null;

                        using (var cmd = new SqlCommand(getOrder, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@Id", orderId);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    order = MapOrder(reader);
                                }
                            }
                        }

                        if (order == null)
                            throw new Exception("Заказ не найден");

                        if (order.Status != "Ожидает")
                            throw new Exception($"Заказ уже обработан (статус: {order.Status})");

                        // Check container availability
                        string checkContainer = "SELECT IsAvailable FROM Containers WHERE IdContainer = @ContainerId";
                        bool isAvailable = false;
                        using (var cmd = new SqlCommand(checkContainer, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ContainerId", order.ContainerId);
                            var result = cmd.ExecuteScalar();
                            if (result != null && result != DBNull.Value)
                                isAvailable = Convert.ToBoolean(result);
                        }

                        if (!isAvailable)
                            throw new Exception("Контейнер уже занят");

                        // Create loading if cargo is specified
                        if (order.CargoId.HasValue && order.RequestedWeight.HasValue && order.RequestedVolume.HasValue)
                        {
                            var container = GetContainerById(order.ContainerId);
                            var cargo = GetCargoById(order.CargoId.Value);

                            if (container != null && cargo != null)
                            {
                                var compatibility = CargoCompatibility.CheckStrictCompatibility(cargo, container);
                                if (!compatibility.StrictCompatibility)
                                {
                                    throw new Exception($"Несовместимость: {compatibility.Message}");
                                }

                                var loading = new ContainerLoading
                                {
                                    ContainerId = order.ContainerId,
                                    CargoId = order.CargoId.Value,
                                    LoadingDate = DateTime.Now,
                                    CargoWeight = order.RequestedWeight.Value,
                                    OccupiedVolume = order.RequestedVolume.Value,
                                    UtilizationPercent = order.RequestedVolume.Value / container.Volume * 100,
                                    Status = "Загружен",
                                    OperatorId = operatorId,
                                    Notes = $"Создано из заказа #{orderId}. {order.Notes}"
                                };

                                AddLoading(loading);
                            }
                        }

                        // Update order status
                        string updateOrder = @"
                    UPDATE ContainerOrders 
                    SET Status = 'Подтвержден', ProcessedDate = @ProcessedDate, ProcessedBy = @ProcessedBy 
                    WHERE Id = @Id";

                        using (var cmd = new SqlCommand(updateOrder, con, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ProcessedDate", DateTime.Now);
                            cmd.Parameters.AddWithValue("@ProcessedBy", operatorId.ToString());
                            cmd.Parameters.AddWithValue("@Id", orderId);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public bool RejectOrder(int orderId, int operatorId, string reason)
        {
            string query = @"
                UPDATE ContainerOrders 
                SET Status = 'Отклонен', ProcessedDate = @ProcessedDate, ProcessedBy = @ProcessedBy, RejectionReason = @Reason
                WHERE Id = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@ProcessedDate", DateTime.Now);
                cmd.Parameters.AddWithValue("@ProcessedBy", operatorId.ToString());
                cmd.Parameters.AddWithValue("@Reason", reason);
                cmd.Parameters.AddWithValue("@Id", orderId);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        public bool CancelOrder(int orderId)
        {
            string query = "DELETE FROM ContainerOrders WHERE Id = @Id";

            using (var con = GetConnection())
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // Mapping methods
        private User MapUser(SqlDataReader reader)
        {
            return new User
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Role = reader["Role"]?.ToString() ?? "",
                FullName = reader["FullName"]?.ToString() ?? "",
                Email = reader["Email"]?.ToString() ?? "",
                PasswordHash = reader["PasswordHash"]?.ToString() ?? ""
            };
        }

        private Container MapContainer(SqlDataReader reader)
        {
            return new Container
            {
                IdContainer = reader.GetInt32(reader.GetOrdinal("IdContainer")),
                ContainerNumber = reader["ContainerNumber"]?.ToString() ?? "",
                ContainerType = reader["ContainerType"]?.ToString() ?? "",
                SizeDescription = reader["SizeDescription"]?.ToString(),
                LengthInside = reader.GetDecimal(reader.GetOrdinal("LengthInside")),
                WidthInside = reader.GetDecimal(reader.GetOrdinal("WidthInside")),
                HeightInside = reader.GetDecimal(reader.GetOrdinal("HeightInside")),
                TareWeight = reader.GetDecimal(reader.GetOrdinal("TareWeight")),
                DoorWidth = reader["DoorWidth"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("DoorWidth")) : null,
                MaxPayload = reader.GetDecimal(reader.GetOrdinal("MaxPayload")),
                IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                ImagePath = reader["ImagePath"]?.ToString()
            };
        }

        private Cargo MapCargo(SqlDataReader reader)
        {
            return new Cargo
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                CargoName = reader["CargoName"]?.ToString() ?? "",
                CargoCategory = reader["CargoCategory"]?.ToString() ?? "",
                CargoSubCategory = reader["CargoSubCategory"]?.ToString(),
                Density = reader["Density"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Density")) : null,
                MoistureSensitivity = reader.GetBoolean(reader.GetOrdinal("MoistureSensitivity")),
                RequiresVentilation = reader.GetBoolean(reader.GetOrdinal("RequiresVentilation")),
                RecommendedContainerType = reader["RecommendedContainerType"]?.ToString()
            };
        }

        private ContainerLoading MapLoading(SqlDataReader reader)
        {
            var loading = new ContainerLoading
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                ContainerId = reader.GetInt32(reader.GetOrdinal("ContainerId")),
                CargoId = reader.GetInt32(reader.GetOrdinal("CargoId")),
                LoadingDate = reader.GetDateTime(reader.GetOrdinal("LoadingDate")),
                CargoWeight = reader.GetDecimal(reader.GetOrdinal("CargoWeight")),
                OccupiedVolume = reader.GetDecimal(reader.GetOrdinal("OccupiedVolume")),
                UtilizationPercent = reader.GetDecimal(reader.GetOrdinal("UtilizationPercent")),
                Status = reader["Status"]?.ToString() ?? "",
                OperatorId = reader.GetInt32(reader.GetOrdinal("OperatorId")),
                Notes = reader["Notes"]?.ToString()
            };

            loading.Container = MapContainer(reader);
            loading.Cargo = MapCargo(reader);
            loading.Operator = MapUser(reader);

            return loading;
        }

        private ContainerOrder MapOrder(SqlDataReader reader)
        {
            var order = new ContainerOrder
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                ContainerId = reader.GetInt32(reader.GetOrdinal("ContainerId")),
                OrderDate = reader.GetDateTime(reader.GetOrdinal("OrderDate")),
                Status = reader["Status"]?.ToString() ?? "Ожидает",
                Notes = reader["Notes"]?.ToString()
            };

            if (reader["CargoId"] != DBNull.Value)
                order.CargoId = reader.GetInt32(reader.GetOrdinal("CargoId"));
            if (reader["RequestedWeight"] != DBNull.Value)
                order.RequestedWeight = reader.GetDecimal(reader.GetOrdinal("RequestedWeight"));
            if (reader["RequestedVolume"] != DBNull.Value)
                order.RequestedVolume = reader.GetDecimal(reader.GetOrdinal("RequestedVolume"));
            if (reader["ProcessedDate"] != DBNull.Value)
                order.ProcessedDate = reader.GetDateTime(reader.GetOrdinal("ProcessedDate"));
            if (reader["ProcessedBy"] != DBNull.Value)
                order.ProcessedBy = reader["ProcessedBy"]?.ToString();
            if (reader["RejectionReason"] != DBNull.Value)
                order.RejectionReason = reader["RejectionReason"]?.ToString();

            order.Container = GetContainerById(order.ContainerId);
            order.User = GetUserById(order.UserId);
            if (order.CargoId.HasValue)
                order.Cargo = GetCargoById(order.CargoId.Value);

            return order;
        }
    }
}
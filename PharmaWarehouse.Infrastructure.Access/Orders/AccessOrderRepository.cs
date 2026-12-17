using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Orders;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Infrastructure.Access.Orders
{
    /// <summary>Сохраняет заказы и распределение по складским партиям в Access.</summary>
    public sealed class AccessOrderRepository : IOrderRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessOrderRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public IList<OrderCustomerOption> GetCustomers()
        {
            using (OleDbConnection connection = connections.Open())
            {
                DataTable customers = QueryOn(connection, null,
                    "SELECT UserID, FullName FROM Users WHERE UserRole = ? ORDER BY FullName", new object[] { "user" });
                List<OrderCustomerOption> result = new List<OrderCustomerOption>();
                foreach (DataRow customer in customers.Rows)
                    result.Add(new OrderCustomerOption(Convert.ToInt32(customer["UserID"]), Convert.ToString(customer["FullName"])));
                return result;
            }
        }

        public IList<OrderMedicineOption> GetMedicines()
        {
            using (OleDbConnection connection = connections.Open())
            {
                DataTable medicines = QueryOn(connection, null,
                    "SELECT MedicineID, MedicineName, Price FROM Medicines ORDER BY MedicineName", null);
                List<OrderMedicineOption> result = new List<OrderMedicineOption>();
                foreach (DataRow medicine in medicines.Rows)
                    result.Add(new OrderMedicineOption(Convert.ToInt32(medicine["MedicineID"]),
                        Convert.ToString(medicine["MedicineName"]), Convert.ToDecimal(medicine["Price"])));
                return result;
            }
        }

        public IList<OrderSummary> GetOrders(int? customerId)
        {
            string sql = "SELECT t.OrderID, t.UserID, t.OrderDate, u.FullName, u.Organization, t.OrderStatus, t.OrderTotal " +
                "FROM vOrderTotals AS t INNER JOIN Users AS u ON u.UserID = t.UserID";
            object[] parameters = null;
            if (customerId.HasValue)
            {
                sql += " WHERE t.UserID = ?";
                parameters = new object[] { customerId.Value };
            }
            sql += " ORDER BY t.OrderID DESC";

            using (OleDbConnection connection = connections.Open())
            {
                DataTable orders = QueryOn(connection, null, sql, parameters);
                List<OrderSummary> result = new List<OrderSummary>();
                foreach (DataRow order in orders.Rows)
                    result.Add(new OrderSummary(Convert.ToInt32(order["OrderID"]), Convert.ToInt32(order["UserID"]),
                        Convert.ToDateTime(order["OrderDate"]), Convert.ToString(order["FullName"]),
                        Convert.ToString(order["Organization"]), Convert.ToString(order["OrderStatus"]),
                        Convert.ToDecimal(order["OrderTotal"])));
                return result;
            }
        }

        public IList<OrderItemView> GetOrderItems(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            using (OleDbConnection connection = connections.Open())
                return ReadOrderItems(connection, null, orderId);
        }

        public OrderEditorData GetOrderForEdit(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            using (OleDbConnection connection = connections.Open())
            {
                DataTable orders = QueryOn(connection, null,
                    "SELECT o.UserID, o.OrderDate, u.FullName FROM Orders AS o " +
                    "INNER JOIN Users AS u ON u.UserID = o.UserID WHERE o.OrderID = ?",
                    new object[] { orderId });
                if (orders.Rows.Count != 1) throw new InvalidOperationException("Заказ не найден.");
                DataRow order = orders.Rows[0];
                return new OrderEditorData(Convert.ToInt32(order["UserID"]), Convert.ToDateTime(order["OrderDate"]),
                    Convert.ToString(order["FullName"]), ReadOrderItems(connection, null, orderId));
            }
        }

        public int Create(OrderDraft order, DateTime orderDate)
        {
            if (order == null) throw new ArgumentNullException("order");
            using (OleDbConnection connection = connections.Open())
            using (OleDbTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    Dictionary<int, decimal> prices = new Dictionary<int, decimal>();
                    foreach (OrderLine line in order.Lines)
                        prices.Add(line.MedicineId, GetMedicinePrice(connection, transaction, line.MedicineId));

                    using (OleDbCommand insert = MakeCommand(connection, transaction,
                        "INSERT INTO Orders (UserID, OrderDate, OrderStatus) VALUES (?, ?, ?)",
                        new object[] { order.CustomerId, orderDate, "Новый" }))
                        insert.ExecuteNonQuery();
                    int orderId;
                    using (OleDbCommand identity = MakeCommand(connection, transaction, "SELECT @@IDENTITY", null))
                        orderId = Convert.ToInt32(identity.ExecuteScalar());

                    foreach (OrderLine line in order.Lines)
                        AllocateOrderItem(connection, transaction, orderId, line, prices[line.MedicineId]);

                    transaction.Commit();
                    return orderId;
                }
                catch (Exception exception)
                {
                    RollbackTransaction(transaction, exception);
                    throw;
                }
            }
        }

        public void Update(int orderId, OrderDraft order, DateTime orderDate)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            if (order == null) throw new ArgumentNullException("order");
            using (OleDbConnection connection = connections.Open())
            using (OleDbTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    DataTable storedOrder = QueryOn(connection, transaction,
                        "SELECT OrderStatus FROM Orders WHERE OrderID = ?", new object[] { orderId });
                    if (storedOrder.Rows.Count == 0) throw new InvalidOperationException("Заказ не найден.");
                    if (!string.Equals(Convert.ToString(storedOrder.Rows[0]["OrderStatus"]), "Новый", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Редактировать можно только заказ со статусом «Новый».");

                    DataTable oldItems = QueryOn(connection, transaction,
                        "SELECT ItemID, MedicineID, Quantity, UnitPrice FROM OrderItems WHERE OrderID = ?", new object[] { orderId });
                    if (oldItems.Rows.Count == 0) throw new InvalidOperationException("В заказе нет позиций для редактирования.");
                    Dictionary<int, decimal> prices = new Dictionary<int, decimal>();
                    foreach (DataRow item in oldItems.Rows)
                    {
                        int medicineId = Convert.ToInt32(item["MedicineID"]);
                        if (!prices.ContainsKey(medicineId)) prices.Add(medicineId, Convert.ToDecimal(item["UnitPrice"]));

                        int itemId = Convert.ToInt32(item["ItemID"]);
                        int expectedQuantity = Convert.ToInt32(item["Quantity"]);
                        DataTable allocations = QueryOn(connection, transaction,
                            "SELECT BatchID, Quantity FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId });
                        int allocatedQuantity = 0;
                        foreach (DataRow allocation in allocations.Rows)
                            allocatedQuantity += Convert.ToInt32(allocation["Quantity"]);
                        if (allocatedQuantity != expectedQuantity)
                            throw new InvalidOperationException("Нельзя редактировать этот заказ: отсутствует полная история списания по партиям.");

                        RestoreAllocations(connection, transaction, allocations, "изменения заказа отменены");
                    }

                    foreach (DataRow item in oldItems.Rows)
                    {
                        int itemId = Convert.ToInt32(item["ItemID"]);
                        using (OleDbCommand deleteAllocations = MakeCommand(connection, transaction,
                            "DELETE FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId }))
                            deleteAllocations.ExecuteNonQuery();
                        using (OleDbCommand deleteItem = MakeCommand(connection, transaction,
                            "DELETE FROM OrderItems WHERE ItemID = ? AND OrderID = ?", new object[] { itemId, orderId }))
                            if (deleteItem.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("Не удалось заменить позицию заказа; изменения отменены.");
                    }

                    foreach (OrderLine line in order.Lines)
                    {
                        if (!prices.ContainsKey(line.MedicineId))
                            prices.Add(line.MedicineId, GetMedicinePrice(connection, transaction, line.MedicineId));
                        AllocateOrderItem(connection, transaction, orderId, line, prices[line.MedicineId]);
                    }

                    using (OleDbCommand updateOrder = MakeCommand(connection, transaction,
                        "UPDATE Orders SET UserID = ?, OrderDate = ? WHERE OrderID = ? AND OrderStatus = ?",
                        new object[] { order.CustomerId, orderDate, orderId, "Новый" }))
                    {
                        if (updateOrder.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Заказ изменился во время редактирования. Обновите список и повторите операцию.");
                    }

                    transaction.Commit();
                }
                catch (Exception exception)
                {
                    RollbackTransaction(transaction, exception);
                    throw;
                }
            }
        }

        public void UpdateDetails(int orderId, int customerId, DateTime orderDate)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = MakeCommand(connection, null,
                "UPDATE Orders SET OrderDate = ?, UserID = ? WHERE OrderID = ? AND OrderStatus = ?",
                new object[] { orderDate, customerId, orderId, "Новый" }))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Заказ не обновлён. Возможно, его статус изменился; обновите список и повторите операцию.");
            }
        }

        public void ChangeStatus(int orderId, OrderStatus currentStatus, OrderStatus newStatus)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = MakeCommand(connection, null,
                "UPDATE Orders SET OrderStatus = ? WHERE OrderID = ? AND OrderStatus = ?",
                new object[] { ToDatabaseStatus(newStatus), orderId, ToDatabaseStatus(currentStatus) }))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Статус заказа изменился. Обновите список заказов и повторите операцию.");
            }
        }

        public void Cancel(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            using (OleDbConnection connection = connections.Open())
            using (OleDbTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    DataTable order = QueryOn(connection, transaction,
                        "SELECT OrderStatus FROM Orders WHERE OrderID = ?", new object[] { orderId });
                    if (order.Rows.Count == 0) throw new InvalidOperationException("Заказ не найден.");
                    string status = Convert.ToString(order.Rows[0]["OrderStatus"]);
                    if (string.Equals(status, "Отменён", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Этот заказ уже отменён.");
                    if (!string.Equals(status, "Новый", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Возврат товара разрешён только для заказа со статусом «Новый».");

                    DataTable items = QueryOn(connection, transaction,
                        "SELECT ItemID, Quantity FROM OrderItems WHERE OrderID = ?", new object[] { orderId });
                    foreach (DataRow item in items.Rows)
                    {
                        int itemId = Convert.ToInt32(item["ItemID"]);
                        int expectedQuantity = Convert.ToInt32(item["Quantity"]);
                        DataTable allocations = QueryOn(connection, transaction,
                            "SELECT BatchID, Quantity FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId });
                        int allocatedQuantity = 0;
                        foreach (DataRow allocation in allocations.Rows)
                            allocatedQuantity += Convert.ToInt32(allocation["Quantity"]);
                        if (allocatedQuantity != expectedQuantity)
                            throw new InvalidOperationException(
                                "Возврат невозможен: для позиции заказа №" + orderId + " нет полной истории списания партий. " +
                                "Это старый заказ, созданный до включения учёта партий.");

                        RestoreAllocations(connection, transaction, allocations, "возврат отменён");
                    }

                    using (OleDbCommand cancel = MakeCommand(connection, transaction,
                        "UPDATE Orders SET OrderStatus = ? WHERE OrderID = ? AND OrderStatus = ?",
                        new object[] { "Отменён", orderId, "Новый" }))
                    {
                        if (cancel.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Статус заказа изменился. Обновите список заказов и повторите операцию.");
                    }

                    transaction.Commit();
                }
                catch (Exception exception)
                {
                    RollbackTransaction(transaction, exception);
                    throw;
                }
            }
        }

        private static IList<OrderItemView> ReadOrderItems(OleDbConnection connection, OleDbTransaction transaction, int orderId)
        {
            DataTable items = QueryOn(connection, transaction,
                "SELECT i.MedicineID, m.MedicineName, i.Quantity, i.UnitPrice, i.LineSum " +
                "FROM OrderItems AS i INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                "WHERE i.OrderID = ? ORDER BY m.MedicineName", new object[] { orderId });
            List<OrderItemView> result = new List<OrderItemView>();
            foreach (DataRow item in items.Rows)
                result.Add(new OrderItemView(Convert.ToInt32(item["MedicineID"]), Convert.ToString(item["MedicineName"]),
                    Convert.ToInt32(item["Quantity"]), Convert.ToDecimal(item["UnitPrice"]), Convert.ToDecimal(item["LineSum"])));
            return result;
        }

        private static decimal GetMedicinePrice(OleDbConnection connection, OleDbTransaction transaction, int medicineId)
        {
            DataTable medicine = QueryOn(connection, transaction,
                "SELECT Price FROM Medicines WHERE MedicineID = ?", new object[] { medicineId });
            if (medicine.Rows.Count == 0)
                throw new InvalidOperationException("Препарат с идентификатором " + medicineId + " не найден.");
            return Convert.ToDecimal(medicine.Rows[0]["Price"]);
        }

        private static void AllocateOrderItem(OleDbConnection connection, OleDbTransaction transaction,
            int orderId, OrderLine line, decimal unitPrice)
        {
            DataTable batches = QueryOn(connection, transaction,
                "SELECT BatchID, Quantity FROM Batches WHERE MedicineID = ? AND Quantity > 0 AND ExpiryDate >= Date() ORDER BY ExpiryDate, BatchID",
                new object[] { line.MedicineId });
            int availableStock = 0;
            foreach (DataRow batch in batches.Rows)
                availableStock += Convert.ToInt32(batch["Quantity"]);
            if (availableStock < line.Quantity)
            {
                DataTable name = QueryOn(connection, transaction,
                    "SELECT MedicineName FROM Medicines WHERE MedicineID = ?", new object[] { line.MedicineId });
                string medicineName = name.Rows.Count == 0 ? "препарат" : Convert.ToString(name.Rows[0][0]);
                throw new InvalidOperationException("Недостаточно товара на складе: " + medicineName + " (доступно " + availableStock + ", запрошено " + line.Quantity + ").");
            }

            using (OleDbCommand insertItem = MakeCommand(connection, transaction,
                "INSERT INTO OrderItems (OrderID, MedicineID, Quantity, UnitPrice, LineSum) VALUES (?, ?, ?, ?, ?)",
                new object[] { orderId, line.MedicineId, line.Quantity, unitPrice, line.Quantity * unitPrice }))
                insertItem.ExecuteNonQuery();
            int itemId;
            using (OleDbCommand identity = MakeCommand(connection, transaction, "SELECT @@IDENTITY", null))
                itemId = Convert.ToInt32(identity.ExecuteScalar());

            int remaining = line.Quantity;
            foreach (DataRow batch in batches.Rows)
            {
                if (remaining <= 0) break;
                int batchQuantity = Convert.ToInt32(batch["Quantity"]);
                int take = Math.Min(batchQuantity, remaining);
                int batchId = Convert.ToInt32(batch["BatchID"]);
                using (OleDbCommand updateBatch = MakeCommand(connection, transaction,
                    "UPDATE Batches SET Quantity = ? WHERE BatchID = ? AND Quantity = ?",
                    new object[] { batchQuantity - take, batchId, batchQuantity }))
                {
                    if (updateBatch.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Остаток партии изменился. Обновите данные и повторите оформление.");
                }
                using (OleDbCommand allocation = MakeCommand(connection, transaction,
                    "INSERT INTO OrderBatchAllocations (ItemID, BatchID, Quantity) VALUES (?, ?, ?)",
                    new object[] { itemId, batchId, take }))
                    allocation.ExecuteNonQuery();
                remaining -= take;
            }
            if (remaining > 0)
                throw new InvalidOperationException("Не удалось полностью списать препарат из складских партий.");
        }

        private static void RestoreAllocations(OleDbConnection connection, OleDbTransaction transaction,
            DataTable allocations, string failureReason)
        {
            foreach (DataRow allocation in allocations.Rows)
            {
                using (OleDbCommand restore = MakeCommand(connection, transaction,
                    "UPDATE Batches SET Quantity = Quantity + ? WHERE BatchID = ?",
                    new object[] { Convert.ToInt32(allocation["Quantity"]), Convert.ToInt32(allocation["BatchID"]) }))
                {
                    if (restore.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Партия из истории списания не найдена; " + failureReason + ".");
                }
            }
        }

        private static string ToDatabaseStatus(OrderStatus status)
        {
            switch (status)
            {
                case OrderStatus.New: return "Новый";
                case OrderStatus.Completed: return "Выполнен";
                case OrderStatus.Cancelled: return "Отменён";
                default: throw new ArgumentOutOfRangeException("status");
            }
        }

        private static OleDbCommand MakeCommand(OleDbConnection connection, OleDbTransaction transaction,
            string sql, object[] values)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            try
            {
                if (transaction != null) command.Transaction = transaction;
                if (values != null)
                {
                    for (int i = 0; i < values.Length; i++)
                    {
                        object value = values[i];
                        string name = "p" + i;
                        OleDbParameter parameter;
                        if (value == null || value is DBNull)
                        {
                            parameter = new OleDbParameter(name, OleDbType.VarWChar);
                            parameter.Value = DBNull.Value;
                        }
                        else if (value is int)
                        {
                            parameter = new OleDbParameter(name, OleDbType.Integer);
                            parameter.Value = value;
                        }
                        else if (value is string)
                        {
                            parameter = new OleDbParameter(name, OleDbType.VarWChar);
                            parameter.Value = value;
                        }
                        else if (value is decimal)
                        {
                            parameter = new OleDbParameter(name, OleDbType.Currency);
                            parameter.Value = value;
                        }
                        else if (value is DateTime)
                        {
                            parameter = new OleDbParameter(name, OleDbType.Date);
                            parameter.Value = value;
                        }
                        else if (value is bool)
                        {
                            parameter = new OleDbParameter(name, OleDbType.Boolean);
                            parameter.Value = value;
                        }
                        else
                            throw new ArgumentException("Тип параметра заказа не поддерживается.", "value");
                        command.Parameters.Add(parameter);
                    }
                }
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        private static DataTable QueryOn(OleDbConnection connection, OleDbTransaction transaction,
            string sql, object[] values)
        {
            using (OleDbCommand command = MakeCommand(connection, transaction, sql, values))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static void RollbackTransaction(OleDbTransaction transaction, Exception operationException)
        {
            try
            {
                transaction.Rollback();
            }
            catch (Exception rollbackException)
            {
                throw new AggregateException(
                    "Операция в базе данных завершилась ошибкой, и транзакцию не удалось отменить.",
                    operationException, rollbackException);
            }
        }
    }
}

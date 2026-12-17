using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;

namespace WindowsFormsApp1
{
    /// <summary>Оркестрирует бизнес-операции создания, изменения и отмены заказов.</summary>
    internal static class OrderService
    {
        /// <summary>Создаёт заказ с текущей датой.</summary>
        public static int CreateOrder(int userId, List<KeyValuePair<int, int>> lines)
        {
            return CreateOrder(userId, DateTime.Now, lines);
        }

        /// <summary>Создаёт заказ и списывает позиции с годных партий в порядке ближайшего срока годности.</summary>
        public static int CreateOrder(int userId, DateTime orderDate, List<KeyValuePair<int, int>> lines)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException("userId");
            ValidateOrderLines(lines);
            using (OleDbConnection conn = Db.Open())
            using (OleDbTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    Dictionary<int, decimal> prices = new Dictionary<int, decimal>();
                    foreach (KeyValuePair<int, int> line in lines)
                    {
                        DataTable medicine = Db.QueryOn(conn, tx,
                            "SELECT Price FROM Medicines WHERE MedicineID = ?", new object[] { line.Key });
                        if (medicine.Rows.Count == 0)
                            throw new InvalidOperationException("Препарат с идентификатором " + line.Key + " не найден.");
                        prices.Add(line.Key, Convert.ToDecimal(medicine.Rows[0]["Price"]));
                    }

                    using (OleDbCommand ins = Db.MakeCommand(conn, tx,
                        "INSERT INTO Orders (UserID, OrderDate, OrderStatus) VALUES (?, ?, ?)",
                        new object[] { userId, orderDate, "Новый" }))
                    {
                        ins.ExecuteNonQuery();
                    }
                    int orderId;
                    using (OleDbCommand idCmd = Db.MakeCommand(conn, tx, "SELECT @@IDENTITY", null))
                    {
                        orderId = Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    foreach (KeyValuePair<int, int> line in lines)
                        AllocateOrderItem(conn, tx, orderId, line.Key, line.Value, prices[line.Key]);

                    tx.Commit();
                    return orderId;
                }
                catch (Exception exception)
                {
                    RollbackTransaction(tx, exception);
                    throw;
                }
            }
        }

        /// <summary>Изменяет новый заказ, его позиции и связанные складские списания в одной транзакции.</summary>
        public static void UpdateOrder(int orderId, int userId, DateTime orderDate, List<KeyValuePair<int, int>> lines)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            if (userId <= 0) throw new ArgumentOutOfRangeException("userId");
            ValidateOrderLines(lines);
            using (OleDbConnection conn = Db.Open())
            using (OleDbTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    DataTable order = Db.QueryOn(conn, tx,
                        "SELECT OrderStatus FROM Orders WHERE OrderID = ?", new object[] { orderId });
                    if (order.Rows.Count == 0) throw new InvalidOperationException("Заказ не найден.");
                    if (!string.Equals(Convert.ToString(order.Rows[0]["OrderStatus"]), "Новый", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Редактировать можно только заказ со статусом «Новый».");

                    DataTable oldItems = Db.QueryOn(conn, tx,
                        "SELECT ItemID, MedicineID, Quantity, UnitPrice FROM OrderItems WHERE OrderID = ?", new object[] { orderId });
                    if (oldItems.Rows.Count == 0) throw new InvalidOperationException("В заказе нет позиций для редактирования.");
                    Dictionary<int, decimal> prices = new Dictionary<int, decimal>();
                    foreach (DataRow item in oldItems.Rows)
                    {
                        int medicineId = Convert.ToInt32(item["MedicineID"]);
                        if (!prices.ContainsKey(medicineId)) prices.Add(medicineId, Convert.ToDecimal(item["UnitPrice"]));

                        int itemId = Convert.ToInt32(item["ItemID"]);
                        int expectedQuantity = Convert.ToInt32(item["Quantity"]);
                        DataTable allocations = Db.QueryOn(conn, tx,
                            "SELECT BatchID, Quantity FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId });
                        int allocatedQuantity = 0;
                        foreach (DataRow allocation in allocations.Rows)
                            allocatedQuantity += Convert.ToInt32(allocation["Quantity"]);
                        if (allocatedQuantity != expectedQuantity)
                            throw new InvalidOperationException("Нельзя редактировать этот заказ: отсутствует полная история списания по партиям.");

                        foreach (DataRow allocation in allocations.Rows)
                        {
                            using (OleDbCommand restore = Db.MakeCommand(conn, tx,
                                "UPDATE Batches SET Quantity = Quantity + ? WHERE BatchID = ?",
                                new object[] { Convert.ToInt32(allocation["Quantity"]), Convert.ToInt32(allocation["BatchID"]) }))
                            {
                                if (restore.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("Партия из истории списания не найдена; изменения заказа отменены.");
                            }
                        }
                    }

                    foreach (DataRow item in oldItems.Rows)
                    {
                        int itemId = Convert.ToInt32(item["ItemID"]);
                        using (OleDbCommand deleteAllocations = Db.MakeCommand(conn, tx,
                            "DELETE FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId }))
                            deleteAllocations.ExecuteNonQuery();
                        using (OleDbCommand deleteItem = Db.MakeCommand(conn, tx,
                            "DELETE FROM OrderItems WHERE ItemID = ? AND OrderID = ?", new object[] { itemId, orderId }))
                            if (deleteItem.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("Не удалось заменить позицию заказа; изменения отменены.");
                    }

                    foreach (KeyValuePair<int, int> line in lines)
                    {
                        if (!prices.ContainsKey(line.Key))
                        {
                            DataTable price = Db.QueryOn(conn, tx,
                                "SELECT Price FROM Medicines WHERE MedicineID = ?", new object[] { line.Key });
                            if (price.Rows.Count == 0) throw new InvalidOperationException("Препарат из заказа не найден.");
                            prices.Add(line.Key, Convert.ToDecimal(price.Rows[0]["Price"]));
                        }
                        AllocateOrderItem(conn, tx, orderId, line.Key, line.Value, prices[line.Key]);
                    }

                    using (OleDbCommand updateOrder = Db.MakeCommand(conn, tx,
                        "UPDATE Orders SET UserID = ?, OrderDate = ? WHERE OrderID = ? AND OrderStatus = ?",
                        new object[] { userId, orderDate, orderId, "Новый" }))
                    {
                        if (updateOrder.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Заказ изменился во время редактирования. Обновите список и повторите операцию.");
                    }

                    tx.Commit();
                }
                catch (Exception exception)
                {
                    RollbackTransaction(tx, exception);
                    throw;
                }
            }
        }

        /// <summary>Отменяет новый заказ и возвращает списанные количества в исходные партии.</summary>
        public static void CancelOrder(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            using (OleDbConnection conn = Db.Open())
            using (OleDbTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    DataTable order = Db.QueryOn(conn, tx,
                        "SELECT OrderStatus FROM Orders WHERE OrderID = ?", new object[] { orderId });
                    if (order.Rows.Count == 0)
                        throw new InvalidOperationException("Заказ не найден.");
                    string status = Convert.ToString(order.Rows[0]["OrderStatus"]);
                    if (string.Equals(status, "Отменён", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Этот заказ уже отменён.");
                    if (!string.Equals(status, "Новый", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Возврат товара разрешён только для заказа со статусом «Новый».");

                    DataTable items = Db.QueryOn(conn, tx,
                        "SELECT ItemID, Quantity FROM OrderItems WHERE OrderID = ?", new object[] { orderId });
                    foreach (DataRow item in items.Rows)
                    {
                        int itemId = Convert.ToInt32(item["ItemID"]);
                        int expectedQuantity = Convert.ToInt32(item["Quantity"]);
                        DataTable allocations = Db.QueryOn(conn, tx,
                            "SELECT BatchID, Quantity FROM OrderBatchAllocations WHERE ItemID = ?", new object[] { itemId });
                        int allocatedQuantity = 0;
                        foreach (DataRow allocation in allocations.Rows)
                            allocatedQuantity += Convert.ToInt32(allocation["Quantity"]);
                        if (allocatedQuantity != expectedQuantity)
                            throw new InvalidOperationException(
                                "Возврат невозможен: для позиции заказа №" + orderId + " нет полной истории списания партий. " +
                                "Это старый заказ, созданный до включения учёта партий.");

                        foreach (DataRow allocation in allocations.Rows)
                        {
                            using (OleDbCommand restore = Db.MakeCommand(conn, tx,
                                "UPDATE Batches SET Quantity = Quantity + ? WHERE BatchID = ?",
                                new object[] { Convert.ToInt32(allocation["Quantity"]), Convert.ToInt32(allocation["BatchID"]) }))
                            {
                                if (restore.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("Партия из истории списания не найдена; возврат отменён.");
                            }
                        }
                    }

                    using (OleDbCommand cancel = Db.MakeCommand(conn, tx,
                        "UPDATE Orders SET OrderStatus = ? WHERE OrderID = ? AND OrderStatus = ?",
                        new object[] { "Отменён", orderId, "Новый" }))
                    {
                        if (cancel.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Статус заказа изменился. Обновите список заказов и повторите операцию.");
                    }

                    tx.Commit();
                }
                catch (Exception exception)
                {
                    RollbackTransaction(tx, exception);
                    throw;
                }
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

        private static void ValidateOrderLines(List<KeyValuePair<int, int>> lines)
        {
            if (lines == null || lines.Count == 0)
                throw new InvalidOperationException("Добавьте хотя бы один препарат в заказ.");
            HashSet<int> medicineIds = new HashSet<int>();
            foreach (KeyValuePair<int, int> line in lines)
            {
                if (line.Key <= 0 || line.Value <= 0)
                    throw new InvalidOperationException("Укажите препарат и количество больше нуля.");
                if (!medicineIds.Add(line.Key))
                    throw new InvalidOperationException("Каждый препарат должен встречаться в заказе только один раз.");
            }
        }

        private static void AllocateOrderItem(OleDbConnection conn, OleDbTransaction tx, int orderId, int medicineId, int quantity, decimal unitPrice)
        {
            DataTable batches = Db.QueryOn(conn, tx,
                "SELECT BatchID, Quantity FROM Batches WHERE MedicineID = ? AND Quantity > 0 AND ExpiryDate >= Date() ORDER BY ExpiryDate, BatchID",
                new object[] { medicineId });
            int availableStock = 0;
            foreach (DataRow batch in batches.Rows)
                availableStock += Convert.ToInt32(batch["Quantity"]);
            if (availableStock < quantity)
            {
                DataTable name = Db.QueryOn(conn, tx, "SELECT MedicineName FROM Medicines WHERE MedicineID = ?", new object[] { medicineId });
                string medicineName = name.Rows.Count == 0 ? "препарат" : Convert.ToString(name.Rows[0][0]);
                throw new InvalidOperationException("Недостаточно товара на складе: " + medicineName + " (доступно " + availableStock + ", запрошено " + quantity + ").");
            }

            using (OleDbCommand insertItem = Db.MakeCommand(conn, tx,
                "INSERT INTO OrderItems (OrderID, MedicineID, Quantity, UnitPrice, LineSum) VALUES (?, ?, ?, ?, ?)",
                new object[] { orderId, medicineId, quantity, unitPrice, quantity * unitPrice }))
                insertItem.ExecuteNonQuery();
            int itemId;
            using (OleDbCommand identity = Db.MakeCommand(conn, tx, "SELECT @@IDENTITY", null))
                itemId = Convert.ToInt32(identity.ExecuteScalar());

            int remaining = quantity;
            foreach (DataRow batch in batches.Rows)
            {
                if (remaining <= 0) break;
                int take = Math.Min(Convert.ToInt32(batch["Quantity"]), remaining);
                int batchId = Convert.ToInt32(batch["BatchID"]);
                using (OleDbCommand updateBatch = Db.MakeCommand(conn, tx,
                    "UPDATE Batches SET Quantity = ? WHERE BatchID = ? AND Quantity = ?",
                    new object[] { Convert.ToInt32(batch["Quantity"]) - take, batchId, Convert.ToInt32(batch["Quantity"]) }))
                {
                    if (updateBatch.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("Остаток партии изменился. Обновите данные и повторите оформление.");
                }
                using (OleDbCommand allocation = Db.MakeCommand(conn, tx,
                    "INSERT INTO OrderBatchAllocations (ItemID, BatchID, Quantity) VALUES (?, ?, ?)",
                    new object[] { itemId, batchId, take }))
                    allocation.ExecuteNonQuery();
                remaining -= take;
            }
            if (remaining > 0)
                throw new InvalidOperationException("Не удалось полностью списать препарат из складских партий.");
        }
    }
}

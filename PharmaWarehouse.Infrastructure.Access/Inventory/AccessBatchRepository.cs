using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Inventory;

namespace PharmaWarehouse.Infrastructure.Access.Inventory
{
    /// <summary>Читает и изменяет складские партии в MS Access.</summary>
    public sealed class AccessBatchRepository : IBatchRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessBatchRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public IList<BatchMedicineOption> GetMedicines()
        {
            DataTable rows = ExecuteQuery("SELECT MedicineID, MedicineName FROM Medicines ORDER BY MedicineName", null);
            List<BatchMedicineOption> medicines = new List<BatchMedicineOption>();
            foreach (DataRow row in rows.Rows)
                medicines.Add(new BatchMedicineOption(Convert.ToInt32(row["MedicineID"]), Convert.ToString(row["MedicineName"])));
            return medicines;
        }

        public IList<BatchSupplierOption> GetSuppliers()
        {
            DataTable rows = ExecuteQuery("SELECT SupplierID, SupplierName FROM Suppliers ORDER BY SupplierName", null);
            List<BatchSupplierOption> suppliers = new List<BatchSupplierOption>();
            foreach (DataRow row in rows.Rows)
                suppliers.Add(new BatchSupplierOption(Convert.ToInt32(row["SupplierID"]), Convert.ToString(row["SupplierName"])));
            return suppliers;
        }

        public IList<BatchRecord> GetAll()
        {
            DataTable rows = ExecuteQuery(
                "SELECT b.BatchID, b.MedicineID, b.SupplierID, m.MedicineName, s.SupplierName, b.SeriesNumber, b.Quantity, " +
                "b.ReceiptDate, b.ExpiryDate, b.DaysLeft " +
                "FROM (vBatchesCalc AS b INNER JOIN Medicines AS m ON m.MedicineID = b.MedicineID) " +
                "INNER JOIN Suppliers AS s ON s.SupplierID = b.SupplierID ORDER BY b.ExpiryDate", null);
            List<BatchRecord> batches = new List<BatchRecord>();
            foreach (DataRow row in rows.Rows)
                batches.Add(new BatchRecord(Convert.ToInt32(row["BatchID"]), Convert.ToInt32(row["MedicineID"]),
                    Convert.ToInt32(row["SupplierID"]), Convert.ToString(row["MedicineName"]),
                    Convert.ToString(row["SupplierName"]), Convert.ToString(row["SeriesNumber"]),
                    Convert.ToInt32(row["Quantity"]), Convert.ToDateTime(row["ReceiptDate"]),
                    Convert.ToDateTime(row["ExpiryDate"]), ReadNullableInt(row, "DaysLeft")));
            return batches;
        }

        public void Create(BatchDraft batch)
        {
            if (batch == null) throw new ArgumentNullException("batch");
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection,
                "INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                new object[] { batch.MedicineId, batch.SupplierId, batch.SeriesNumber, batch.Quantity, batch.ReceiptDate, batch.ExpiryDate }))
                command.ExecuteNonQuery();
        }

        public void Update(BatchRecord original, BatchDraft updated)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (updated == null) throw new ArgumentNullException("updated");
            object[] values =
            {
                updated.MedicineId, updated.SupplierId, updated.SeriesNumber, updated.Quantity,
                updated.ReceiptDate, updated.ExpiryDate, original.BatchId,
                original.MedicineId, original.SupplierId, original.SeriesNumber, original.Quantity,
                original.ReceiptDate, original.ExpiryDate
            };
            string sql = "UPDATE Batches SET MedicineID = ?, SupplierID = ?, SeriesNumber = ?, Quantity = ?, ReceiptDate = ?, ExpiryDate = ? " +
                "WHERE BatchID = ? AND MedicineID = ? AND SupplierID = ? AND SeriesNumber = ? AND Quantity = ? AND ReceiptDate = ? AND ExpiryDate = ?";
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Партия не обновлена: запись была удалена или изменена другим пользователем.");
            }
        }

        public void Delete(int batchId)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection,
                "DELETE FROM Batches WHERE BatchID = ?", new object[] { batchId }))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Партия не найдена.");
            }
        }

        private DataTable ExecuteQuery(string sql, object[] values)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                DataTable result = new DataTable();
                adapter.Fill(result);
                return result;
            }
        }

        private static OleDbCommand CreateCommand(OleDbConnection connection, string sql, object[] values)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            try
            {
                if (values != null)
                {
                    for (int i = 0; i < values.Length; i++)
                    {
                        object value = values[i];
                        OleDbParameter parameter;
                        if (value is int)
                        {
                            parameter = new OleDbParameter("p" + i, OleDbType.Integer);
                            parameter.Value = value;
                        }
                        else if (value is DateTime)
                        {
                            parameter = new OleDbParameter("p" + i, OleDbType.Date);
                            parameter.Value = value;
                        }
                        else
                        {
                            parameter = new OleDbParameter("p" + i, OleDbType.VarWChar);
                            parameter.Value = value == null ? DBNull.Value : value;
                        }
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

        private static int? ReadNullableInt(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? (int?)null : Convert.ToInt32(row[columnName]);
        }
    }
}

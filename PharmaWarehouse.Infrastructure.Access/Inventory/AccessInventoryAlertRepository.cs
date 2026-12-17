using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Inventory;

namespace PharmaWarehouse.Infrastructure.Access.Inventory
{
    /// <summary>Читает складские предупреждения из представлений и таблиц Access.</summary>
    public sealed class AccessInventoryAlertRepository : IInventoryAlertRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessInventoryAlertRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public IList<ExpiringBatchAlert> GetExpiringBatches(DateTime expiryDateLimit)
        {
            DataTable rows = ExecuteQuery(
                "SELECT b.SeriesNumber, m.MedicineName, s.SupplierName, b.Quantity, b.ExpiryDate, b.DaysLeft " +
                "FROM (vBatchesCalc AS b INNER JOIN Medicines AS m ON m.MedicineID = b.MedicineID) " +
                "INNER JOIN Suppliers AS s ON s.SupplierID = b.SupplierID " +
                "WHERE b.Quantity > 0 AND b.ExpiryDate <= ? ORDER BY b.ExpiryDate",
                new OleDbParameter("expiryDateLimit", OleDbType.Date) { Value = expiryDateLimit });
            List<ExpiringBatchAlert> alerts = new List<ExpiringBatchAlert>();
            foreach (DataRow row in rows.Rows)
                alerts.Add(new ExpiringBatchAlert(Convert.ToString(row["SeriesNumber"]),
                    Convert.ToString(row["MedicineName"]), Convert.ToString(row["SupplierName"]),
                    Convert.ToInt32(row["Quantity"]), Convert.ToDateTime(row["ExpiryDate"]),
                    ReadNullableInt(row, "DaysLeft")));
            return alerts;
        }

        public IList<LowStockAlert> GetLowStockMedicines(int threshold)
        {
            DataTable rows = ExecuteQuery(
                "SELECT m.MedicineName, m.Price, s.InStock FROM Medicines AS m " +
                "INNER JOIN vMedicineStock AS s ON s.MedicineID = m.MedicineID " +
                "WHERE s.InStock <= ? ORDER BY s.InStock, m.MedicineName",
                new OleDbParameter("threshold", OleDbType.Integer) { Value = threshold });
            List<LowStockAlert> alerts = new List<LowStockAlert>();
            foreach (DataRow row in rows.Rows)
                alerts.Add(new LowStockAlert(Convert.ToString(row["MedicineName"]),
                    Convert.ToDecimal(row["Price"]), Convert.ToInt32(row["InStock"])));
            return alerts;
        }

        private DataTable ExecuteQuery(string sql, OleDbParameter parameter)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = new OleDbCommand(sql, connection))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                command.Parameters.Add(parameter);
                DataTable rows = new DataTable();
                adapter.Fill(rows);
                return rows;
            }
        }

        private static int? ReadNullableInt(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? (int?)null : Convert.ToInt32(row[columnName]);
        }
    }
}

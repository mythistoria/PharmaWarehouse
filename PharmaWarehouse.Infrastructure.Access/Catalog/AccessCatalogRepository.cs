using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Text;
using PharmaWarehouse.Application.Catalog;

namespace PharmaWarehouse.Infrastructure.Access.Catalog
{
    /// <summary>Читает категории и фильтрует доступные препараты в MS Access.</summary>
    public sealed class AccessCatalogRepository : ICatalogRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessCatalogRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public IList<CatalogCategory> GetCategories()
        {
            DataTable rows = ExecuteQuery("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName", null);
            List<CatalogCategory> categories = new List<CatalogCategory>();
            foreach (DataRow row in rows.Rows)
                categories.Add(new CatalogCategory(Convert.ToInt32(row["CategoryID"]), Convert.ToString(row["CategoryName"])));
            return categories;
        }

        public IList<MedicineCatalogItem> Search(CatalogFilter filter)
        {
            if (filter == null) throw new ArgumentNullException("filter");
            StringBuilder sql = new StringBuilder();
            sql.Append("SELECT m.MedicineID, m.MedicineName, c.CategoryName, m.Manufacturer, m.Price, m.IsPrescription, s.InStock ");
            sql.Append("FROM ((Medicines AS m INNER JOIN Categories AS c ON m.CategoryID = c.CategoryID) ");
            sql.Append("INNER JOIN vMedicineStock AS s ON s.MedicineID = m.MedicineID) WHERE 1 = 1");
            List<object> parameters = new List<object>();

            if (!string.IsNullOrWhiteSpace(filter.Name))
            {
                sql.Append(" AND m.MedicineName LIKE ?");
                parameters.Add("%" + EscapeLike(filter.Name.Trim()) + "%");
            }
            if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
            {
                sql.Append(" AND m.CategoryID = ?");
                parameters.Add(filter.CategoryId.Value);
            }
            if (filter.MinimumPrice.HasValue)
            {
                sql.Append(" AND m.Price >= ?");
                parameters.Add(filter.MinimumPrice.Value);
            }
            if (filter.MaximumPrice.HasValue)
            {
                sql.Append(" AND m.Price <= ?");
                parameters.Add(filter.MaximumPrice.Value);
            }
            if (filter.IsPrescription.HasValue)
            {
                sql.Append(" AND m.IsPrescription = ?");
                parameters.Add(filter.IsPrescription.Value);
            }
            if (filter.InStockOnly)
                sql.Append(" AND s.InStock > 0");
            sql.Append(" ORDER BY m.MedicineName");

            DataTable rows = ExecuteQuery(sql.ToString(), parameters);
            List<MedicineCatalogItem> medicines = new List<MedicineCatalogItem>();
            foreach (DataRow row in rows.Rows)
                medicines.Add(new MedicineCatalogItem(Convert.ToInt32(row["MedicineID"]),
                    Convert.ToString(row["MedicineName"]), Convert.ToString(row["CategoryName"]),
                    Convert.ToString(row["Manufacturer"]), Convert.ToDecimal(row["Price"]),
                    Convert.ToBoolean(row["IsPrescription"]), Convert.ToInt32(row["InStock"])));
            return medicines;
        }

        public IList<MedicineRecord> GetAllMedicines()
        {
            DataTable rows = ExecuteQuery(
                "SELECT m.MedicineID, m.MedicineName, m.CategoryID, c.CategoryName, m.Manufacturer, m.Price, m.StorageConditions, m.IsPrescription " +
                "FROM Medicines AS m INNER JOIN Categories AS c ON m.CategoryID = c.CategoryID ORDER BY m.MedicineName", null);
            List<MedicineRecord> medicines = new List<MedicineRecord>();
            foreach (DataRow row in rows.Rows)
                medicines.Add(new MedicineRecord(Convert.ToInt32(row["MedicineID"]), Convert.ToString(row["MedicineName"]),
                    Convert.ToInt32(row["CategoryID"]), Convert.ToString(row["CategoryName"]),
                    ReadNullableString(row, "Manufacturer"), Convert.ToDecimal(row["Price"]),
                    ReadNullableString(row, "StorageConditions"),
                    row.IsNull("IsPrescription") ? false : Convert.ToBoolean(row["IsPrescription"])));
            return medicines;
        }

        public void CreateMedicine(MedicineDraft medicine)
        {
            if (medicine == null) throw new ArgumentNullException("medicine");
            ExecuteNonQuery(
                "INSERT INTO Medicines (MedicineName, CategoryID, Manufacturer, Price, StorageConditions, IsPrescription) VALUES (?, ?, ?, ?, ?, ?)",
                new object[] { medicine.MedicineName, medicine.CategoryId, medicine.Manufacturer, medicine.Price,
                    medicine.StorageConditions, medicine.IsPrescription });
        }

        public void UpdateMedicine(MedicineRecord original, MedicineDraft updated)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (updated == null) throw new ArgumentNullException("updated");

            List<object> values = new List<object>
            {
                updated.MedicineName, updated.CategoryId, updated.Manufacturer, updated.Price,
                updated.StorageConditions, updated.IsPrescription, original.MedicineId
            };
            List<string> conditions = new List<string> { "MedicineID = ?" };
            AddOriginalCondition(conditions, values, "MedicineName", original.MedicineName);
            AddOriginalCondition(conditions, values, "CategoryID", original.CategoryId);
            AddOriginalCondition(conditions, values, "Manufacturer", original.Manufacturer);
            AddOriginalCondition(conditions, values, "Price", original.Price);
            AddOriginalCondition(conditions, values, "StorageConditions", original.StorageConditions);
            AddOriginalCondition(conditions, values, "IsPrescription", original.IsPrescription);

            string sql = "UPDATE Medicines SET MedicineName = ?, CategoryID = ?, Manufacturer = ?, Price = ?, " +
                "StorageConditions = ?, IsPrescription = ? WHERE " + string.Join(" AND ", conditions.ToArray());
            if (ExecuteNonQuery(sql, values) != 1)
                throw new InvalidOperationException("Препарат не обновлён: запись была удалена или изменена другим пользователем.");
        }

        public void DeleteMedicine(int medicineId)
        {
            if (ExecuteNonQuery("DELETE FROM Medicines WHERE MedicineID = ?", new object[] { medicineId }) != 1)
                throw new InvalidOperationException("Препарат не найден.");
        }

        private int ExecuteNonQuery(string sql, IList<object> values)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values))
                return command.ExecuteNonQuery();
        }

        private DataTable ExecuteQuery(string sql, IList<object> values)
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

        private static OleDbCommand CreateCommand(OleDbConnection connection, string sql, IList<object> values)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            try
            {
                if (values != null)
                    for (int i = 0; i < values.Count; i++)
                        command.Parameters.Add(CreateParameter(i, values[i]));
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        private static void AddOriginalCondition(List<string> conditions, List<object> values,
            string columnName, object value)
        {
            if (value == null || value is DBNull)
                conditions.Add(columnName + " IS NULL");
            else
            {
                conditions.Add(columnName + " = ?");
                values.Add(value);
            }
        }

        private static string ReadNullableString(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? null : Convert.ToString(row[columnName]);
        }

        private static OleDbParameter CreateParameter(int index, object value)
        {
            string name = "p" + index;
            if (value == null || value is DBNull)
                return new OleDbParameter(name, OleDbType.VarWChar) { Value = DBNull.Value };
            if (value is string)
                return new OleDbParameter(name, OleDbType.VarWChar) { Value = value };
            if (value is int)
                return new OleDbParameter(name, OleDbType.Integer) { Value = value };
            if (value is decimal)
                return new OleDbParameter(name, OleDbType.Currency) { Value = value };
            if (value is bool)
                return new OleDbParameter(name, OleDbType.Boolean) { Value = value };
            throw new ArgumentException("Тип параметра каталога не поддерживается.", "value");
        }

        private static string EscapeLike(string value)
        {
            return value.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }
    }
}

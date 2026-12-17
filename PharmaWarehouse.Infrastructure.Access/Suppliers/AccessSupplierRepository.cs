using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Suppliers;

namespace PharmaWarehouse.Infrastructure.Access.Suppliers
{
    /// <summary>Хранит сведения о поставщиках в MS Access.</summary>
    public sealed class AccessSupplierRepository : ISupplierRepository
    {
        private readonly AccessConnectionFactory connections;

        public AccessSupplierRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public IList<SupplierRecord> GetAll()
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = new OleDbCommand(
                "SELECT SupplierID, SupplierName, Phone, Email FROM Suppliers ORDER BY SupplierName", connection))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                DataTable rows = new DataTable();
                adapter.Fill(rows);
                List<SupplierRecord> suppliers = new List<SupplierRecord>();
                foreach (DataRow row in rows.Rows)
                    suppliers.Add(new SupplierRecord(Convert.ToInt32(row["SupplierID"]),
                        Convert.ToString(row["SupplierName"]), ReadNullableString(row, "Phone"), ReadNullableString(row, "Email")));
                return suppliers;
            }
        }

        public void Create(SupplierRecord supplier)
        {
            if (supplier == null) throw new ArgumentNullException("supplier");
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection,
                "INSERT INTO Suppliers (SupplierName, Phone, Email) VALUES (?, ?, ?)",
                new object[] { supplier.SupplierName, supplier.Phone, supplier.Email }))
                command.ExecuteNonQuery();
        }

        public void Update(SupplierRecord original, SupplierRecord updated)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (updated == null) throw new ArgumentNullException("updated");

            List<object> values = new List<object>
            {
                updated.SupplierName,
                updated.Phone,
                updated.Email,
                original.SupplierId
            };
            List<string> conditions = new List<string> { "SupplierID = ?" };
            AddOriginalCondition(conditions, values, "SupplierName", original.SupplierName);
            AddOriginalCondition(conditions, values, "Phone", original.Phone);
            AddOriginalCondition(conditions, values, "Email", original.Email);

            string sql = "UPDATE Suppliers SET SupplierName = ?, Phone = ?, Email = ? WHERE " +
                string.Join(" AND ", conditions.ToArray());
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values.ToArray()))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Поставщик не обновлён: запись была удалена или изменена другим пользователем.");
            }
        }

        public void Delete(int supplierId)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = CreateCommand(connection,
                "DELETE FROM Suppliers WHERE SupplierID = ?", new object[] { supplierId }))
            {
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Поставщик не найден.");
            }
        }

        private static void AddOriginalCondition(List<string> conditions, List<object> values,
            string columnName, string originalValue)
        {
            if (originalValue == null)
                conditions.Add(columnName + " IS NULL");
            else
            {
                conditions.Add(columnName + " = ?");
                values.Add(originalValue);
            }
        }

        private static OleDbCommand CreateCommand(OleDbConnection connection, string sql, object[] values)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            try
            {
                for (int i = 0; i < values.Length; i++)
                {
                    OleDbParameter parameter = new OleDbParameter("p" + i, OleDbType.VarWChar);
                    if (values[i] == null)
                        parameter.Value = DBNull.Value;
                    else if (values[i] is int)
                    {
                        parameter = new OleDbParameter("p" + i, OleDbType.Integer);
                        parameter.Value = values[i];
                    }
                    else
                        parameter.Value = values[i];
                    command.Parameters.Add(parameter);
                }
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        private static string ReadNullableString(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? null : Convert.ToString(row[columnName]);
        }
    }
}

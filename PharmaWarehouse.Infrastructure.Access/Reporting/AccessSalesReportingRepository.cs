using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using PharmaWarehouse.Application.Reporting;

namespace PharmaWarehouse.Infrastructure.Access.Reporting
{
    /// <summary>Выполняет агрегирующие запросы продаж в MS Access.</summary>
    public sealed class AccessSalesReportingRepository : ISalesReportingRepository
    {
        private const string CompletedStatus = "Выполнен";
        private readonly AccessConnectionFactory connections;

        public AccessSalesReportingRepository(AccessConnectionFactory connections)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            this.connections = connections;
        }

        public SalesReportResult GetReport(DateTime fromInclusive, DateTime toExclusive)
        {
            using (OleDbConnection connection = connections.Open())
            {
                int orderCount = Convert.ToInt32(ExecuteScalar(connection,
                    "SELECT COUNT(*) FROM Orders WHERE OrderStatus = ? AND OrderDate >= ? AND OrderDate < ?",
                    fromInclusive, toExclusive));
                decimal totalRevenue = ReadDecimal(ExecuteScalar(connection,
                    "SELECT SUM(i.LineSum) FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ?",
                    fromInclusive, toExclusive));
                DataTable rows = ExecuteQuery(connection,
                    "SELECT m.MedicineName, SUM(i.Quantity) AS UnitsSold, SUM(i.LineSum) AS Revenue " +
                    "FROM (Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID) " +
                    "INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY m.MedicineName ORDER BY SUM(i.LineSum) DESC",
                    fromInclusive, toExclusive);
                List<MedicineSalesLine> medicineLines = new List<MedicineSalesLine>();
                foreach (DataRow row in rows.Rows)
                    medicineLines.Add(new MedicineSalesLine(Convert.ToString(row["MedicineName"]),
                        Convert.ToInt32(row["UnitsSold"]), Convert.ToDecimal(row["Revenue"])));
                return new SalesReportResult(orderCount, totalRevenue, medicineLines);
            }
        }

        public SalesAnalyticsResult GetAnalytics(DateTime fromInclusive, DateTime toExclusive)
        {
            using (OleDbConnection connection = connections.Open())
            {
                DataTable medicineRows = ExecuteQuery(connection,
                    "SELECT TOP 10 m.MedicineName, SUM(i.LineSum) AS Revenue " +
                    "FROM (Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID) " +
                    "INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY m.MedicineName ORDER BY SUM(i.LineSum) DESC",
                    fromInclusive, toExclusive);
                List<MedicineRevenuePoint> topMedicines = new List<MedicineRevenuePoint>();
                foreach (DataRow row in medicineRows.Rows)
                    topMedicines.Add(new MedicineRevenuePoint(Convert.ToString(row["MedicineName"]),
                        Convert.ToDecimal(row["Revenue"])));

                DataTable monthRows = ExecuteQuery(connection,
                    "SELECT DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1) AS SalesMonth, SUM(i.LineSum) AS Revenue " +
                    "FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1) " +
                    "ORDER BY DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1)",
                    fromInclusive, toExclusive);
                List<MonthlyRevenuePoint> monthlyRevenue = new List<MonthlyRevenuePoint>();
                foreach (DataRow row in monthRows.Rows)
                    monthlyRevenue.Add(new MonthlyRevenuePoint(Convert.ToDateTime(row["SalesMonth"]),
                        Convert.ToDecimal(row["Revenue"])));

                decimal totalRevenue = ReadDecimal(ExecuteScalar(connection,
                    "SELECT SUM(i.LineSum) FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ?",
                    fromInclusive, toExclusive));
                return new SalesAnalyticsResult(topMedicines, monthlyRevenue, totalRevenue);
            }
        }

        private static DataTable ExecuteQuery(OleDbConnection connection, string sql,
            DateTime fromInclusive, DateTime toExclusive)
        {
            using (OleDbCommand command = CreateCommand(connection, sql, fromInclusive, toExclusive))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                DataTable rows = new DataTable();
                adapter.Fill(rows);
                return rows;
            }
        }

        private static object ExecuteScalar(OleDbConnection connection, string sql,
            DateTime fromInclusive, DateTime toExclusive)
        {
            using (OleDbCommand command = CreateCommand(connection, sql, fromInclusive, toExclusive))
                return command.ExecuteScalar();
        }

        private static OleDbCommand CreateCommand(OleDbConnection connection, string sql,
            DateTime fromInclusive, DateTime toExclusive)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            command.Parameters.Add(new OleDbParameter("status", OleDbType.VarWChar) { Value = CompletedStatus });
            command.Parameters.Add(new OleDbParameter("fromInclusive", OleDbType.Date) { Value = fromInclusive });
            command.Parameters.Add(new OleDbParameter("toExclusive", OleDbType.Date) { Value = toExclusive });
            return command;
        }

        private static decimal ReadDecimal(object value)
        {
            return value == null || value is DBNull ? 0m : Convert.ToDecimal(value);
        }
    }
}

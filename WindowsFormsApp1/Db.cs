using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Работа с базой данных MS Access (.accdb) через OleDb.
    /// Все запросы выполняются с параметрами (защита от SQL-инъекций).</summary>
    public static partial class Db
    {
        public static readonly string DbPath =
            Path.Combine(Application.StartupPath, "PharmaWarehouse.accdb");

        /// <summary>Таблицы, созданные программой. Их нельзя удалить из конструктора таблиц.</summary>
        public static readonly string[] CoreTables =
            { "Users", "Categories", "Suppliers", "Medicines", "Batches", "Orders", "OrderItems" };

        private static string provider;

        // ---------- Подключение ----------

        private static string FindProvider()
        {
            if (provider != null) return provider;
            string[] candidates = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
            DataTable sources = new OleDbEnumerator().GetElements();
            foreach (string c in candidates)
            {
                foreach (DataRow r in sources.Rows)
                {
                    if (string.Equals(Convert.ToString(r["SOURCES_NAME"]), c, StringComparison.OrdinalIgnoreCase))
                    {
                        provider = c;
                        return provider;
                    }
                }
            }
            throw new InvalidOperationException(
                "Не найден драйвер Microsoft Access (ACE OLEDB).\n\n" +
                "Если Access установлен, скорее всего не совпадает разрядность: " +
                "в Visual Studio выберите платформу x64 (для 64-разрядного Office) " +
                "или x86 (для 32-разрядного Office) и пересоберите проект.\n" +
                "Иначе установите «Microsoft Access Database Engine 2016 Redistributable».");
        }

        private static string ConnectionString
        {
            get { return "Provider=" + FindProvider() + ";Data Source=" + DbPath + ";"; }
        }

        public static OleDbConnection Open()
        {
            OleDbConnection conn = new OleDbConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        // ---------- Выполнение запросов ----------

        private static void AddParams(OleDbCommand cmd, object[] values)
        {
            if (values == null) return;
            for (int i = 0; i < values.Length; i++)
            {
                object v = values[i];
                string name = "p" + i;
                OleDbParameter prm;
                if (v == null || v is DBNull)
                {
                    prm = new OleDbParameter(name, OleDbType.VarWChar);
                    prm.Value = DBNull.Value;
                }
                else if (v is DateTime)
                {
                    prm = new OleDbParameter(name, OleDbType.Date);
                    prm.Value = (DateTime)v;
                }
                else if (v is bool)
                {
                    prm = new OleDbParameter(name, OleDbType.Boolean);
                    prm.Value = (bool)v;
                }
                else if (v is decimal)
                {
                    prm = new OleDbParameter(name, OleDbType.Currency);
                    prm.Value = (decimal)v;
                }
                else if (v is int)
                {
                    prm = new OleDbParameter(name, OleDbType.Integer);
                    prm.Value = (int)v;
                }
                else if (v is string)
                {
                    prm = new OleDbParameter(name, OleDbType.VarWChar);
                    prm.Value = (string)v;
                }
                else
                {
                    prm = new OleDbParameter(name, v);
                }
                cmd.Parameters.Add(prm);
            }
        }

        private static OleDbCommand MakeCommand(OleDbConnection conn, OleDbTransaction tx, string sql, object[] p)
        {
            OleDbCommand cmd = new OleDbCommand(sql, conn);
            if (tx != null) cmd.Transaction = tx;
            AddParams(cmd, p);
            return cmd;
        }

        public static DataTable Query(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            {
                return QueryOn(conn, null, sql, p);
            }
        }

        private static DataTable QueryOn(OleDbConnection conn, OleDbTransaction tx, string sql, object[] p)
        {
            using (OleDbCommand cmd = MakeCommand(conn, tx, sql, p))
            using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
            {
                DataTable t = new DataTable();
                da.Fill(t);
                return t;
            }
        }

        public static int Exec(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            using (OleDbCommand cmd = MakeCommand(conn, null, sql, p))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            using (OleDbCommand cmd = MakeCommand(conn, null, sql, p))
            {
                return cmd.ExecuteScalar();
            }
        }

        // ---------- Служебное: список таблиц, ключи, имена ----------

        /// <summary>Обычные (не системные) таблицы базы данных.</summary>
        public static List<string> GetTables()
        {
            List<string> result = new List<string>();
            using (OleDbConnection conn = Open())
            {
                DataTable t = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables,
                    new object[] { null, null, null, "TABLE" });
                foreach (DataRow r in t.Rows)
                    result.Add(Convert.ToString(r["TABLE_NAME"]));
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        /// <summary>Имя столбца первичного ключа таблицы (или null).</summary>
        public static string GetPrimaryKey(string table)
        {
            using (OleDbConnection conn = Open())
            {
                DataTable t = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Primary_Keys,
                    new object[] { null, null, table });
                if (t.Rows.Count == 0) return null;
                return Convert.ToString(t.Rows[0]["COLUMN_NAME"]);
            }
        }

        /// <summary>Заключает идентификатор в квадратные скобки (имя уже проверено регулярным выражением).</summary>
        public static string Q(string identifier)
        {
            return "[" + identifier.Replace("]", "") + "]";
        }

        // ---------- Создание заказа ----------

        /// <summary>Создаёт заказ: проверяет остатки, записывает позиции и списывает товар
        /// с партий по принципу FEFO (первым уходит то, что раньше истекает). Всё в одной транзакции.</summary>
        public static int CreateOrder(int userId, List<KeyValuePair<int, int>> lines)
        {
            using (OleDbConnection conn = Open())
            using (OleDbTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    Dictionary<int, decimal> prices = new Dictionary<int, decimal>();
                    foreach (KeyValuePair<int, int> line in lines)
                    {
                        DataTable st = QueryOn(conn, tx,
                            "SELECT SUM(Quantity) FROM Batches WHERE MedicineID = ? AND ExpiryDate >= Date()",
                            new object[] { line.Key });
                        int have = (st.Rows.Count == 0 || st.Rows[0][0] is DBNull) ? 0 : Convert.ToInt32(st.Rows[0][0]);
                        if (have < line.Value)
                        {
                            DataTable nm = QueryOn(conn, tx,
                                "SELECT MedicineName FROM Medicines WHERE MedicineID = ?", new object[] { line.Key });
                            string title = nm.Rows.Count > 0 ? Convert.ToString(nm.Rows[0][0]) : "препарат";
                            throw new InvalidOperationException(
                                "Недостаточно товара на складе: " + title + " (доступно " + have + ", запрошено " + line.Value + ").");
                        }
                        DataTable pr = QueryOn(conn, tx,
                            "SELECT Price FROM Medicines WHERE MedicineID = ?", new object[] { line.Key });
                        prices[line.Key] = Convert.ToDecimal(pr.Rows[0][0]);
                    }

                    using (OleDbCommand ins = MakeCommand(conn, tx,
                        "INSERT INTO Orders (UserID, OrderDate, OrderStatus) VALUES (?, ?, ?)",
                        new object[] { userId, DateTime.Now, "Новый" }))
                    {
                        ins.ExecuteNonQuery();
                    }
                    int orderId;
                    using (OleDbCommand idCmd = MakeCommand(conn, tx, "SELECT @@IDENTITY", null))
                    {
                        orderId = Convert.ToInt32(idCmd.ExecuteScalar());
                    }

                    foreach (KeyValuePair<int, int> line in lines)
                    {
                        using (OleDbCommand item = MakeCommand(conn, tx,
                            "INSERT INTO OrderItems (OrderID, MedicineID, Quantity, UnitPrice) VALUES (?, ?, ?, ?)",
                            new object[] { orderId, line.Key, line.Value, prices[line.Key] }))
                        {
                            item.ExecuteNonQuery();
                        }

                        DataTable batches = QueryOn(conn, tx,
                            "SELECT BatchID, Quantity FROM Batches WHERE MedicineID = ? AND Quantity > 0 AND ExpiryDate >= Date() ORDER BY ExpiryDate, BatchID",
                            new object[] { line.Key });
                        int remaining = line.Value;
                        foreach (DataRow b in batches.Rows)
                        {
                            if (remaining <= 0) break;
                            int q = Convert.ToInt32(b["Quantity"]);
                            int take = Math.Min(q, remaining);
                            using (OleDbCommand upd = MakeCommand(conn, tx,
                                "UPDATE Batches SET Quantity = ? WHERE BatchID = ?",
                                new object[] { q - take, Convert.ToInt32(b["BatchID"]) }))
                            {
                                upd.ExecuteNonQuery();
                            }
                            remaining -= take;
                        }
                    }

                    tx.Commit();
                    return orderId;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}

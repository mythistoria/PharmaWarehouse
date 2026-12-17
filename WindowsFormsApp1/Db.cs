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
    /// <summary>Описывает внешний ключевой столбец, связанный с удаляемой таблицей.</summary>
    public sealed class RelationColumnInfo
    {
        /// <summary>Имя таблицы, содержащей внешний ключ.</summary>
        public string TableName { get; set; }

        /// <summary>Имя внешнего ключевого столбца.</summary>
        public string ColumnName { get; set; }

        /// <summary>Количество строк, в которых столбец содержит значение.</summary>
        public int RowsWithData { get; set; }
    }

    /// <summary>Работа с базой данных MS Access (.accdb) через OleDb.
    /// Все запросы выполняются с параметрами (защита от SQL-инъекций).</summary>
    public static partial class Db
    {
        /// <summary>Полный путь к файлу базы данных приложения.</summary>
        public static readonly string DbPath =
            Path.Combine(Application.StartupPath, "PharmaWarehouse.accdb");

        private static readonly string[] coreTables =
            { "Users", "Categories", "Suppliers", "Medicines", "Batches", "Orders", "OrderItems", "OrderBatchAllocations" };
        private static readonly HashSet<string> CoreTableNames =
            new HashSet<string>(coreTables, StringComparer.OrdinalIgnoreCase);

        /// <summary>Возвращает копию списка системных таблиц, защищённых от удаления.</summary>
        public static string[] CoreTables
        {
            get { return (string[])coreTables.Clone(); }
        }

        /// <summary>Проверяет, является ли таблица системной и защищённой от удаления.</summary>
        public static bool IsCoreTable(string tableName)
        {
            return !string.IsNullOrWhiteSpace(tableName) && CoreTableNames.Contains(tableName);
        }

        private static readonly object ProviderLock = new object();
        private static string provider;

        private static string FindProvider()
        {
            lock (ProviderLock)
            {
                if (provider != null) return provider;
                string[] candidates = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
                DataTable sources = new OleDbEnumerator().GetElements();
                foreach (string candidate in candidates)
                {
                    foreach (DataRow source in sources.Rows)
                    {
                        if (string.Equals(Convert.ToString(source["SOURCES_NAME"]), candidate, StringComparison.OrdinalIgnoreCase))
                        {
                            provider = candidate;
                            return provider;
                        }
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

        /// <summary>Открывает соединение с базой данных; вызывающий код отвечает за его освобождение.</summary>
        public static OleDbConnection Open()
        {
            OleDbConnection connection = new OleDbConnection(ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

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

        internal static OleDbCommand MakeCommand(OleDbConnection conn, OleDbTransaction tx, string sql, object[] p)
        {
            OleDbCommand command = new OleDbCommand(sql, conn);
            try
            {
                if (tx != null) command.Transaction = tx;
                AddParams(command, p);
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        /// <summary>Выполняет параметризованный запрос и возвращает результат в таблице данных.</summary>
        public static DataTable Query(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            {
                return QueryOn(conn, null, sql, p);
            }
        }

        internal static DataTable QueryOn(OleDbConnection conn, OleDbTransaction tx, string sql, object[] p)
        {
            using (OleDbCommand cmd = MakeCommand(conn, tx, sql, p))
            using (OleDbDataAdapter da = new OleDbDataAdapter(cmd))
            {
                DataTable t = new DataTable();
                da.Fill(t);
                return t;
            }
        }

        /// <summary>Выполняет параметризованную команду и возвращает число затронутых строк.</summary>
        public static int Exec(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            using (OleDbCommand cmd = MakeCommand(conn, null, sql, p))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Выполняет параметризованный запрос и возвращает первое значение первой строки.</summary>
        public static object Scalar(string sql, params object[] p)
        {
            using (OleDbConnection conn = Open())
            using (OleDbCommand cmd = MakeCommand(conn, null, sql, p))
            {
                return cmd.ExecuteScalar();
            }
        }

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

        /// <summary>Возвращает имена столбцов указанной таблицы.</summary>
        public static List<string> GetColumnNames(string table)
        {
            List<string> result = new List<string>();
            using (OleDbConnection conn = Open())
            {
                DataTable columns = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                    new object[] { null, null, table, null });
                foreach (DataRow row in columns.Rows)
                    result.Add(Convert.ToString(row["COLUMN_NAME"]));
            }
            return result;
        }

        /// <summary>Заключает имя таблицы или поля в квадратные скобки.</summary>
        public static string Q(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                throw new ArgumentException("Имя таблицы или поля не может быть пустым.", "identifier");
            return "[" + identifier.Replace("]", "]]") + "]";
        }

        /// <summary>Создаёт заказ с текущей датой.</summary>
        public static int CreateOrder(int userId, List<KeyValuePair<int, int>> lines)
        {
            return OrderService.CreateOrder(userId, lines);
        }

        /// <summary>Создаёт заказ с указанной датой.</summary>
        public static int CreateOrder(int userId, DateTime orderDate, List<KeyValuePair<int, int>> lines)
        {
            return OrderService.CreateOrder(userId, orderDate, lines);
        }

        /// <summary>Изменяет новый заказ и его складские списания в одной транзакции.</summary>
        public static void UpdateOrder(int orderId, int userId, DateTime orderDate, List<KeyValuePair<int, int>> lines)
        {
            OrderService.UpdateOrder(orderId, userId, orderDate, lines);
        }

        /// <summary>Отменяет новый заказ и возвращает списанные количества в исходные партии.</summary>
        public static void CancelOrder(int orderId)
        {
            OrderService.CancelOrder(orderId);
        }

        /// <summary>Создаёт сохранённую в Access связь от первичного ключа к внешнему.</summary>
        public static void CreateAccessRelation(string primaryTable, string foreignTable, string primaryKey, string foreignKey)
        {
            Type engineType = GetDaoEngineType();
            object engine = null;
            object database = null;
            object relations = null;
            object relation = null;
            object fields = null;
            object field = null;
            try
            {
                engine = Activator.CreateInstance(engineType);
                database = engineType.InvokeMember("OpenDatabase", BindingFlags.InvokeMethod, null, engine,
                    new object[] { DbPath, false, false, "" });
                relations = database.GetType().InvokeMember("Relations", BindingFlags.GetProperty, null, database, null);

                string relationName = "rel_" + foreignTable + "_" + primaryTable;
                int suffix = 2;
                while (RelationExists(relations, relationName))
                    relationName = "rel_" + foreignTable + "_" + primaryTable + "_" + suffix++;

                relation = database.GetType().InvokeMember("CreateRelation", BindingFlags.InvokeMethod, null, database,
                    new object[] { relationName, primaryTable, foreignTable, 0 });
                fields = relation.GetType().InvokeMember("Fields", BindingFlags.GetProperty, null, relation, null);
                field = relation.GetType().InvokeMember("CreateField", BindingFlags.InvokeMethod, null, relation,
                    new object[] { primaryKey });
                field.GetType().InvokeMember("ForeignName", BindingFlags.SetProperty, null, field,
                    new object[] { foreignKey });
                fields.GetType().InvokeMember("Append", BindingFlags.InvokeMethod, null, fields,
                    new object[] { field });
                relations.GetType().InvokeMember("Append", BindingFlags.InvokeMethod, null, relations,
                    new object[] { relation });
            }
            finally
            {
                if (field != null) Marshal.ReleaseComObject(field);
                if (fields != null) Marshal.ReleaseComObject(fields);
                if (relation != null) Marshal.ReleaseComObject(relation);
                if (relations != null) Marshal.ReleaseComObject(relations);
                try
                {
                    if (database != null)
                    {
                        try
                        {
                            database.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, database, null);
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(database);
                        }
                    }
                }
                finally
                {
                    if (engine != null) Marshal.ReleaseComObject(engine);
                }
            }
        }

        private static List<RelationColumnInfo> GetRelationColumnsToDrop(OleDbConnection conn, string table)
        {
            List<RelationColumnInfo> result = new List<RelationColumnInfo>();
            DataTable foreignKeys = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, null);
            foreach (DataRow row in foreignKeys.Rows)
            {
                string primary = Convert.ToString(row["PK_TABLE_NAME"]);
                string foreign = Convert.ToString(row["FK_TABLE_NAME"]);
                if (!string.Equals(primary, table, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(foreign, table, StringComparison.OrdinalIgnoreCase)) continue;

                string foreignColumn = Convert.ToString(row["FK_COLUMN_NAME"]);
                if (!IsGeneratedForeignKeyName(table, foreignColumn)) continue;

                RelationColumnInfo info = new RelationColumnInfo();
                info.TableName = foreign;
                info.ColumnName = foreignColumn;
                using (OleDbCommand command = conn.CreateCommand())
                {
                    command.CommandText = "SELECT COUNT(*) FROM " + Q(foreign) + " WHERE " + Q(foreignColumn) + " IS NOT NULL";
                    info.RowsWithData = Convert.ToInt32(command.ExecuteScalar());
                }
                result.Add(info);
            }
            return result;
        }

        /// <summary>Удаляет пользовательскую таблицу, её внешние ключи и созданные приложением связанные столбцы.</summary>
        public static void DropTableAndRelations(string table)
        {
            DropTableAndRelations(table, delegate { return true; });
        }

        /// <summary>Удаляет таблицу после подтверждения, передав подтверждению список удаляемых связанных столбцов.</summary>
        public static bool DropTableAndRelations(string table, Func<List<RelationColumnInfo>, bool> confirm)
        {
            if (IsCoreTable(table))
                throw new InvalidOperationException("Основные таблицы системы удалять нельзя.");
            if (confirm == null) throw new ArgumentNullException("confirm");

            using (OleDbConnection conn = Open())
            {
                List<RelationColumnInfo> columnsToDrop = GetRelationColumnsToDrop(conn, table);
                if (!confirm(columnsToDrop)) return false;
                DataTable foreignKeys = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, null);
                List<KeyValuePair<string, string>> constraints = new List<KeyValuePair<string, string>>();
                foreach (DataRow row in foreignKeys.Rows)
                {
                    string primary = Convert.ToString(row["PK_TABLE_NAME"]);
                    string foreign = Convert.ToString(row["FK_TABLE_NAME"]);
                    if (!string.Equals(primary, table, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(foreign, table, StringComparison.OrdinalIgnoreCase)) continue;

                    string constraintName = Convert.ToString(row["FK_NAME"]);
                    if (string.IsNullOrEmpty(constraintName))
                        throw new InvalidOperationException("Не удалось определить имя ограничения внешнего ключа для таблицы «" + foreign + "».");

                    bool alreadyAdded = constraints.Exists(delegate (KeyValuePair<string, string> item)
                    {
                        return string.Equals(item.Key, foreign, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(item.Value, constraintName, StringComparison.OrdinalIgnoreCase);
                    });
                    if (!alreadyAdded) constraints.Add(new KeyValuePair<string, string>(foreign, constraintName));
                }

                foreach (KeyValuePair<string, string> constraint in constraints)
                    ExecuteSchemaCommand(conn, "ALTER TABLE " + Q(constraint.Key) + " DROP CONSTRAINT " + Q(constraint.Value));

                foreach (RelationColumnInfo column in columnsToDrop)
                    ExecuteSchemaCommand(conn, "ALTER TABLE " + Q(column.TableName) + " DROP COLUMN " + Q(column.ColumnName));

                ExecuteSchemaCommand(conn, "DROP TABLE " + Q(table));
                return true;
            }
        }

        private static void ExecuteSchemaCommand(OleDbConnection conn, string sql)
        {
            using (OleDbCommand command = conn.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        private static bool IsGeneratedForeignKeyName(string primaryTable, string foreignColumn)
        {
            string prefix = primaryTable + "ID";
            if (string.Equals(foreignColumn, prefix, StringComparison.OrdinalIgnoreCase)) return true;
            if (!foreignColumn.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase)) return false;
            string suffix = foreignColumn.Substring(prefix.Length + 1);
            int number;
            return int.TryParse(suffix, out number) && number >= 2;
        }

        private static bool RelationExists(object relations, string relationName)
        {
            int count = Convert.ToInt32(relations.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, relations, null));
            for (int i = 0; i < count; i++)
            {
                object relation = relations.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, relations,
                    new object[] { i });
                try
                {
                    string name = Convert.ToString(relation.GetType().InvokeMember("Name", BindingFlags.GetProperty, null, relation, null));
                    if (string.Equals(name, relationName, StringComparison.OrdinalIgnoreCase)) return true;
                }
                finally
                {
                    Marshal.ReleaseComObject(relation);
                }
            }
            return false;
        }

        private static Type GetDaoEngineType()
        {
            Type engineType = Type.GetTypeFromProgID("DAO.DBEngine.120");
            if (engineType == null) engineType = Type.GetTypeFromProgID("DAO.DBEngine.160");
            if (engineType == null)
                throw new InvalidOperationException("Не найден DAO DBEngine. Установите Microsoft Access Database Engine для работы со связями Access.");
            return engineType;
        }
    }
}

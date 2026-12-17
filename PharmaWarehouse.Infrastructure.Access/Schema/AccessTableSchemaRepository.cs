using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Reflection;
using System.Runtime.InteropServices;
using PharmaWarehouse.Application.Schema;

namespace PharmaWarehouse.Infrastructure.Access.Schema
{
    /// <summary>Реализует просмотр и изменение пользовательских таблиц MS Access.</summary>
    public sealed class AccessTableSchemaRepository : ITableSchemaRepository
    {
        private static readonly HashSet<string> CoreTableNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Users", "Categories", "Suppliers", "Medicines", "Batches", "Orders", "OrderItems",
            "OrderBatchAllocations", "SchemaMigrations"
        };

        private readonly AccessConnectionFactory connections;
        private readonly string databasePath;

        public AccessTableSchemaRepository(AccessConnectionFactory connections, string databasePath)
        {
            if (connections == null) throw new ArgumentNullException("connections");
            if (string.IsNullOrWhiteSpace(databasePath)) throw new ArgumentException("Путь к базе данных не задан.", "databasePath");
            this.connections = connections;
            this.databasePath = databasePath;
        }

        public IList<string> GetTables()
        {
            List<string> result = new List<string>();
            using (OleDbConnection connection = connections.Open())
            {
                DataTable tables = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables,
                    new object[] { null, null, null, "TABLE" });
                foreach (DataRow row in tables.Rows)
                    result.Add(Convert.ToString(row["TABLE_NAME"]));
            }
            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        public DataTable ReadTable(string tableName)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = new OleDbCommand("SELECT * FROM " + Quote(tableName), connection))
            using (OleDbDataAdapter adapter = new OleDbDataAdapter(command))
            {
                DataTable result = new DataTable();
                adapter.Fill(result);
                return result;
            }
        }

        public IList<string> GetColumnNames(string tableName)
        {
            List<string> result = new List<string>();
            using (OleDbConnection connection = connections.Open())
            {
                DataTable columns = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                    new object[] { null, null, tableName, null });
                foreach (DataRow row in columns.Rows)
                    result.Add(Convert.ToString(row["COLUMN_NAME"]));
            }
            return result;
        }

        public bool IsCoreTable(string tableName)
        {
            return !string.IsNullOrWhiteSpace(tableName) && CoreTableNames.Contains(tableName);
        }

        public IList<RelatedColumnInfo> GetRelatedColumnsToDrop(string tableName)
        {
            using (OleDbConnection connection = connections.Open())
                return GetRelatedColumnsToDrop(connection, tableName);
        }

        public void DropTableAndRelations(string tableName)
        {
            if (IsCoreTable(tableName))
                throw new InvalidOperationException("Основные таблицы системы удалять нельзя.");

            using (OleDbConnection connection = connections.Open())
            {
                IList<RelatedColumnInfo> columnsToDrop = GetRelatedColumnsToDrop(connection, tableName);
                DataTable foreignKeys = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, null);
                List<KeyValuePair<string, string>> constraints = new List<KeyValuePair<string, string>>();
                foreach (DataRow row in foreignKeys.Rows)
                {
                    string primary = Convert.ToString(row["PK_TABLE_NAME"]);
                    string foreign = Convert.ToString(row["FK_TABLE_NAME"]);
                    if (!string.Equals(primary, tableName, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(foreign, tableName, StringComparison.OrdinalIgnoreCase)) continue;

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
                    ExecuteSchemaCommand(connection, "ALTER TABLE " + Quote(constraint.Key) + " DROP CONSTRAINT " + Quote(constraint.Value));
                foreach (RelatedColumnInfo column in columnsToDrop)
                    ExecuteSchemaCommand(connection, "ALTER TABLE " + Quote(column.TableName) + " DROP COLUMN " + Quote(column.ColumnName));
                ExecuteSchemaCommand(connection, "DROP TABLE " + Quote(tableName));
            }
        }

        public void CreateTable(TableSchemaDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException("definition");
            List<string> definitions = new List<string>();
            if (definition.UsesGeneratedPrimaryKey)
                definitions.Add(Quote(definition.PrimaryKeyName) + " COUNTER PRIMARY KEY");
            foreach (TableColumnDefinition column in definition.Columns)
                definitions.Add(Quote(column.Name) + " " + GetSqlType(column) +
                    (column.IsPrimaryKey ? " PRIMARY KEY" : string.Empty));

            bool tableCreated = false;
            bool foreignColumnAdded = false;
            try
            {
                Execute("CREATE TABLE " + Quote(definition.Name) + " (" + string.Join(", ", definitions.ToArray()) + ")");
                tableCreated = true;
                if (definition.ParentTable != null)
                {
                    string foreignType = definition.PrimaryKeyType == TableColumnType.AutoNumber
                        ? "LONG" : GetSqlType(definition.PrimaryKeyType, definition.PrimaryKeyTextLength);
                    Execute("ALTER TABLE " + Quote(definition.ParentTable) + " ADD COLUMN " +
                        Quote(definition.ForeignKeyName) + " " + foreignType);
                    foreignColumnAdded = true;
                    CreateAccessRelation(definition.Name, definition.ParentTable,
                        definition.PrimaryKeyName, definition.ForeignKeyName);
                }
            }
            catch (Exception creationException)
            {
                try
                {
                    if (tableCreated) DropTableAndRelations(definition.Name);
                    if (foreignColumnAdded && ColumnExists(definition.ParentTable, definition.ForeignKeyName))
                        Execute("ALTER TABLE " + Quote(definition.ParentTable) + " DROP COLUMN " + Quote(definition.ForeignKeyName));
                }
                catch (Exception cleanupException)
                {
                    throw new AggregateException(
                        "Не удалось создать таблицу и полностью отменить изменения схемы.",
                        creationException, cleanupException);
                }
                throw;
            }
        }

        private IList<RelatedColumnInfo> GetRelatedColumnsToDrop(OleDbConnection connection, string tableName)
        {
            List<RelatedColumnInfo> result = new List<RelatedColumnInfo>();
            DataTable foreignKeys = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, null);
            foreach (DataRow row in foreignKeys.Rows)
            {
                string primary = Convert.ToString(row["PK_TABLE_NAME"]);
                string foreign = Convert.ToString(row["FK_TABLE_NAME"]);
                if (!string.Equals(primary, tableName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(foreign, tableName, StringComparison.OrdinalIgnoreCase)) continue;

                string foreignColumn = Convert.ToString(row["FK_COLUMN_NAME"]);
                if (!IsGeneratedForeignKeyName(tableName, foreignColumn)) continue;
                int rowsWithData;
                using (OleDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT COUNT(*) FROM " + Quote(foreign) + " WHERE " + Quote(foreignColumn) + " IS NOT NULL";
                    rowsWithData = Convert.ToInt32(command.ExecuteScalar());
                }
                result.Add(new RelatedColumnInfo(foreign, foreignColumn, rowsWithData));
            }
            return result;
        }

        private bool ColumnExists(string tableName, string columnName)
        {
            foreach (string column in GetColumnNames(tableName))
                if (string.Equals(column, columnName, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void CreateAccessRelation(string primaryTable, string foreignTable, string primaryKey, string foreignKey)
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
                    new object[] { databasePath, false, false, "" });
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
                fields.GetType().InvokeMember("Append", BindingFlags.InvokeMethod, null, fields, new object[] { field });
                relations.GetType().InvokeMember("Append", BindingFlags.InvokeMethod, null, relations, new object[] { relation });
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
                        try { database.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, database, null); }
                        finally { Marshal.ReleaseComObject(database); }
                    }
                }
                finally
                {
                    if (engine != null) Marshal.ReleaseComObject(engine);
                }
            }
        }

        private void Execute(string sql)
        {
            using (OleDbConnection connection = connections.Open())
            using (OleDbCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        private static void ExecuteSchemaCommand(OleDbConnection connection, string sql)
        {
            using (OleDbCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        private static string GetSqlType(TableColumnDefinition column)
        {
            return GetSqlType(column.Type, column.TextLength);
        }

        private static string GetSqlType(TableColumnType type, int textLength)
        {
            switch (type)
            {
                case TableColumnType.Text: return "TEXT(" + textLength + ")";
                case TableColumnType.Integer: return "LONG";
                case TableColumnType.FloatingPoint: return "DOUBLE";
                case TableColumnType.Currency: return "CURRENCY";
                case TableColumnType.Date: return "DATETIME";
                case TableColumnType.Boolean: return "YESNO";
                case TableColumnType.AutoNumber: return "COUNTER";
                default: throw new ArgumentOutOfRangeException("type");
            }
        }

        private static string Quote(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier)) throw new ArgumentException("Имя таблицы или поля не может быть пустым.", "identifier");
            return "[" + identifier.Replace("]", "]]" ) + "]";
        }

        private static bool IsGeneratedForeignKeyName(string primaryTable, string foreignColumn)
        {
            string prefix = primaryTable + "ID";
            if (string.Equals(foreignColumn, prefix, StringComparison.OrdinalIgnoreCase)) return true;
            if (!foreignColumn.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase)) return false;
            int suffix;
            return int.TryParse(foreignColumn.Substring(prefix.Length + 1), out suffix) && suffix >= 2;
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

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using PharmaWarehouse.Infrastructure.Access.Security;

namespace PharmaWarehouse.Infrastructure.Access.Initialization
{
    /// <summary>Создаёт Access-файл, базовую схему и демонстрационные данные.</summary>
    public sealed class AccessDatabaseInitializer
    {
        private const string OrderItemLineSumQueryName = "qUpdateOrderItemLineSums";
        private const string OrderItemLineSumQuerySql =
            "PARAMETERS [pOrderID] Long; UPDATE OrderItems SET LineSum = Quantity * UnitPrice WHERE OrderID = [pOrderID];";
        private const int CurrentSchemaVersion = 2;
        private readonly string databasePath;

        public AccessDatabaseInitializer(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Путь к базе данных не задан.", "databasePath");
            this.databasePath = databasePath;
        }

        /// <summary>Создаёт или обновляет файл базы данных и необходимые объекты схемы.</summary>
        public void Initialize()
        {
            bool created = false;
            if (!File.Exists(databasePath))
            {
                CreateDatabaseFile();
                created = true;
            }

            try
            {
                if (!GetTables().Contains("Users"))
                {
                    CreateSchema();
                    Seed();
                }
            }
            catch (Exception initializationException)
            {
                if (created)
                {
                    try
                    {
                        File.Delete(databasePath);
                    }
                    catch (Exception cleanupException)
                    {
                        throw new AggregateException(
                            "Не удалось подготовить базу данных и удалить неполный файл базы.",
                            initializationException, cleanupException);
                    }
                }
                throw;
            }

            EnsureSeedPasswordFormat();
            ApplyMigrations();
        }

        private void EnsureSeedPasswordFormat()
        {
            Pbkdf2PasswordHasher passwordHasher = new Pbkdf2PasswordHasher();
            KeyValuePair<string, string>[] knownUsers =
            {
                new KeyValuePair<string, string>("admin", "Admin123!"),
                new KeyValuePair<string, string>("user", "User123!")
            };

            for (int i = 0; i < 9; i++)
            {
                string login = "pharmacy" + (i + 2);
                knownUsers = Append(knownUsers, new KeyValuePair<string, string>(login, "User123!"));
            }

            foreach (KeyValuePair<string, string> knownUser in knownUsers)
            {
                using (OleDbConnection connection = Open())
                using (OleDbCommand command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT UserID, Salt FROM Users WHERE [Login] = ?";
                    command.Parameters.Add(new OleDbParameter("login", OleDbType.VarWChar) { Value = knownUser.Key });
                    using (OleDbDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read()) continue;
                        string salt = Convert.ToString(reader["Salt"]);
                        if (salt.StartsWith("PBKDF2-SHA256$", StringComparison.Ordinal)) continue;
                        int userId = Convert.ToInt32(reader["UserID"]);
                        reader.Close();

                        string newSalt = passwordHasher.CreateSalt();
                        string newHash = passwordHasher.Hash(knownUser.Value, newSalt);
                        using (OleDbCommand update = connection.CreateCommand())
                        {
                            update.CommandText = "UPDATE Users SET PasswordHash = ?, Salt = ? WHERE UserID = ?";
                            update.Parameters.Add(new OleDbParameter("hash", OleDbType.VarWChar) { Value = newHash });
                            update.Parameters.Add(new OleDbParameter("salt", OleDbType.VarWChar) { Value = newSalt });
                            update.Parameters.Add(new OleDbParameter("id", OleDbType.Integer) { Value = userId });
                            update.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private static KeyValuePair<string, string>[] Append(
            KeyValuePair<string, string>[] values, KeyValuePair<string, string> value)
        {
            KeyValuePair<string, string>[] result = new KeyValuePair<string, string>[values.Length + 1];
            Array.Copy(values, result, values.Length);
            result[result.Length - 1] = value;
            return result;
        }

        private void ApplyMigrations()
        {
            EnsureMigrationHistory();
            int currentVersion = GetCurrentSchemaVersion();
            if (currentVersion > CurrentSchemaVersion)
                throw new InvalidOperationException("Версия схемы базы данных новее поддерживаемой приложением.");

            if (currentVersion < 1)
                ApplyMigration(1, "Order item totals and batch allocations", delegate
                {
                    EnsureOrderItemLineSum();
                    EnsureOrderBatchAllocations();
                });
            if (GetCurrentSchemaVersion() < 2)
                ApplyMigration(2, "Access views and update query", delegate
                {
                    EnsureViews();
                    EnsureOrderItemLineSumQuery();
                });
        }

        private void EnsureMigrationHistory()
        {
            List<string> tables = GetTables();
            if (tables.Exists(delegate (string name)
                { return string.Equals(name, "SchemaMigrations", StringComparison.OrdinalIgnoreCase); }))
                return;

            Exec("CREATE TABLE SchemaMigrations (Version LONG NOT NULL PRIMARY KEY, Name TEXT(100) NOT NULL, AppliedAt DATETIME NOT NULL)");
        }

        private int GetCurrentSchemaVersion()
        {
            object version = Scalar("SELECT MAX(Version) FROM SchemaMigrations");
            return version == null || version is DBNull ? 0 : Convert.ToInt32(version);
        }

        private void ApplyMigration(int version, string name, Action migration)
        {
            int currentVersion = GetCurrentSchemaVersion();
            if (currentVersion >= version) return;
            if (currentVersion != version - 1)
                throw new InvalidOperationException("Нарушена последовательность миграций схемы базы данных.");

            migration();
            Exec("INSERT INTO SchemaMigrations (Version, Name, AppliedAt) VALUES (?, ?, ?)",
                version, name, DateTime.UtcNow);
        }

        private void EnsureOrderItemLineSum()
        {
            using (OleDbConnection connection = Open())
            {
                DataTable columns = connection.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Columns, new object[] { null, null, "OrderItems", null });
                bool hasLineSum = false;
                foreach (DataRow row in columns.Rows)
                    if (string.Equals(Convert.ToString(row["COLUMN_NAME"]), "LineSum", StringComparison.OrdinalIgnoreCase))
                    {
                        hasLineSum = true;
                        break;
                    }
                if (!hasLineSum)
                {
                    using (OleDbCommand command = connection.CreateCommand())
                    {
                        command.CommandText = "ALTER TABLE OrderItems ADD COLUMN LineSum CURRENCY";
                        command.ExecuteNonQuery();
                    }
                }
            }
            Exec("UPDATE OrderItems SET LineSum = Quantity * UnitPrice");
            Exec("ALTER TABLE OrderItems ALTER COLUMN LineSum CURRENCY NOT NULL");
        }

        private void EnsureOrderBatchAllocations()
        {
            List<string> tables = GetTables();
            if (tables.Exists(delegate (string name)
                { return string.Equals(name, "OrderBatchAllocations", StringComparison.OrdinalIgnoreCase); }))
                return;

            Exec("CREATE TABLE OrderBatchAllocations (AllocationID COUNTER PRIMARY KEY, ItemID LONG NOT NULL, BatchID LONG NOT NULL, Quantity LONG NOT NULL)");
            Exec("ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_item FOREIGN KEY (ItemID) REFERENCES OrderItems (ItemID)");
            Exec("ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_batch FOREIGN KEY (BatchID) REFERENCES Batches (BatchID)");
        }

        private void EnsureViews()
        {
            string[][] views =
            {
                new string[] { "vOrderTotals",
                    "CREATE VIEW vOrderTotals AS SELECT o.OrderID, o.UserID, o.OrderDate, o.OrderStatus, SUM(i.Quantity * i.UnitPrice) AS OrderTotal " +
                    "FROM Orders AS o LEFT JOIN OrderItems AS i ON i.OrderID = o.OrderID GROUP BY o.OrderID, o.UserID, o.OrderDate, o.OrderStatus" },
                new string[] { "vBatchesCalc",
                    "CREATE VIEW vBatchesCalc AS SELECT BatchID, MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate, " +
                    "DateDiff(\"d\", Date(), ExpiryDate) AS DaysLeft FROM Batches" },
                new string[] { "vMedicineStock",
                    "CREATE VIEW vMedicineStock AS SELECT m.MedicineID, IIF(s.Qty IS NULL, 0, s.Qty) AS InStock " +
                    "FROM Medicines AS m LEFT JOIN (SELECT MedicineID, SUM(Quantity) AS Qty FROM Batches " +
                    "WHERE ExpiryDate >= Date() GROUP BY MedicineID) AS s ON s.MedicineID = m.MedicineID" }
            };

            List<string> existing = new List<string>();
            using (OleDbConnection connection = Open())
            {
                DataTable table = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Views, null);
                foreach (DataRow row in table.Rows)
                    existing.Add(Convert.ToString(row["TABLE_NAME"]));
            }
            foreach (string[] view in views)
                if (!existing.Exists(delegate (string name)
                    { return string.Equals(name, view[0], StringComparison.OrdinalIgnoreCase); }))
                    Exec(view[1]);

            if (existing.Exists(delegate (string name)
                { return string.Equals(name, "vOrderItemsCalc", StringComparison.OrdinalIgnoreCase); }))
                Exec("DROP VIEW vOrderItemsCalc");
        }

        private void EnsureOrderItemLineSumQuery()
        {
            Type engineType = GetDaoEngineType();
            object engine = null;
            object database = null;
            object queryDefs = null;
            object queryDef = null;
            try
            {
                engine = Activator.CreateInstance(engineType);
                database = engineType.InvokeMember("OpenDatabase", BindingFlags.InvokeMethod, null, engine,
                    new object[] { databasePath, false, false, "" });
                queryDefs = database.GetType().InvokeMember("QueryDefs", BindingFlags.GetProperty, null, database, null);
                int count = Convert.ToInt32(queryDefs.GetType().InvokeMember("Count", BindingFlags.GetProperty, null, queryDefs, null));
                for (int i = 0; i < count; i++)
                {
                    object candidate = queryDefs.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, queryDefs,
                        new object[] { i });
                    bool matched = false;
                    try
                    {
                        string name = Convert.ToString(candidate.GetType().InvokeMember("Name", BindingFlags.GetProperty, null, candidate, null));
                        if (string.Equals(name, OrderItemLineSumQueryName, StringComparison.OrdinalIgnoreCase))
                        {
                            queryDef = candidate;
                            matched = true;
                        }
                    }
                    finally
                    {
                        if (!matched) Marshal.ReleaseComObject(candidate);
                    }
                    if (matched) break;
                }

                if (queryDef == null)
                    queryDef = database.GetType().InvokeMember("CreateQueryDef", BindingFlags.InvokeMethod, null, database,
                        new object[] { OrderItemLineSumQueryName, OrderItemLineSumQuerySql });
                else
                    queryDef.GetType().InvokeMember("SQL", BindingFlags.SetProperty, null, queryDef,
                        new object[] { OrderItemLineSumQuerySql });
            }
            finally
            {
                try
                {
                    if (queryDef != null) Marshal.ReleaseComObject(queryDef);
                    if (queryDefs != null) Marshal.ReleaseComObject(queryDefs);
                }
                finally
                {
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
        }

        private void CreateDatabaseFile()
        {
            Type catalogType = Type.GetTypeFromProgID("ADOX.Catalog");
            if (catalogType == null)
                throw new InvalidOperationException("Компонент ADOX не найден. Не удалось создать файл базы данных.");
            object catalog = Activator.CreateInstance(catalogType);
            try
            {
                catalogType.InvokeMember("Create", BindingFlags.InvokeMethod, null, catalog,
                    new object[] { "Provider=" + FindProvider() + ";Data Source=" + databasePath + ";" });
            }
            finally
            {
                Marshal.ReleaseComObject(catalog);
            }
        }

        private void CreateSchema()
        {
            string[] ddl =
            {
                "CREATE TABLE Users (UserID COUNTER PRIMARY KEY, [Login] TEXT(50) NOT NULL, PasswordHash TEXT(100) NOT NULL, Salt TEXT(50) NOT NULL, UserRole TEXT(10) NOT NULL, FullName TEXT(100), Organization TEXT(100))",
                "CREATE UNIQUE INDEX ux_users_login ON Users ([Login])",
                "CREATE TABLE Categories (CategoryID COUNTER PRIMARY KEY, CategoryName TEXT(60) NOT NULL)",
                "CREATE TABLE Suppliers (SupplierID COUNTER PRIMARY KEY, SupplierName TEXT(100) NOT NULL, Phone TEXT(30), Email TEXT(80))",
                "CREATE TABLE Medicines (MedicineID COUNTER PRIMARY KEY, MedicineName TEXT(100) NOT NULL, CategoryID LONG NOT NULL, Manufacturer TEXT(100), Price CURRENCY NOT NULL, StorageConditions TEXT(150), IsPrescription YESNO)",
                "CREATE TABLE Batches (BatchID COUNTER PRIMARY KEY, MedicineID LONG NOT NULL, SupplierID LONG NOT NULL, SeriesNumber TEXT(30) NOT NULL, Quantity LONG NOT NULL, ReceiptDate DATETIME NOT NULL, ExpiryDate DATETIME NOT NULL)",
                "CREATE TABLE Orders (OrderID COUNTER PRIMARY KEY, UserID LONG NOT NULL, OrderDate DATETIME NOT NULL, OrderStatus TEXT(20) NOT NULL)",
                "CREATE TABLE OrderItems (ItemID COUNTER PRIMARY KEY, OrderID LONG NOT NULL, MedicineID LONG NOT NULL, Quantity LONG NOT NULL, UnitPrice CURRENCY NOT NULL, LineSum CURRENCY NOT NULL)",
                "CREATE TABLE OrderBatchAllocations (AllocationID COUNTER PRIMARY KEY, ItemID LONG NOT NULL, BatchID LONG NOT NULL, Quantity LONG NOT NULL)",
                "ALTER TABLE Medicines ADD CONSTRAINT fk_med_cat FOREIGN KEY (CategoryID) REFERENCES Categories (CategoryID)",
                "ALTER TABLE Batches ADD CONSTRAINT fk_batch_med FOREIGN KEY (MedicineID) REFERENCES Medicines (MedicineID)",
                "ALTER TABLE Batches ADD CONSTRAINT fk_batch_sup FOREIGN KEY (SupplierID) REFERENCES Suppliers (SupplierID)",
                "ALTER TABLE Orders ADD CONSTRAINT fk_order_user FOREIGN KEY (UserID) REFERENCES Users (UserID)",
                "ALTER TABLE OrderItems ADD CONSTRAINT fk_item_order FOREIGN KEY (OrderID) REFERENCES Orders (OrderID)",
                "ALTER TABLE OrderItems ADD CONSTRAINT fk_item_med FOREIGN KEY (MedicineID) REFERENCES Medicines (MedicineID)",
                "ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_item FOREIGN KEY (ItemID) REFERENCES OrderItems (ItemID)",
                "ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_batch FOREIGN KEY (BatchID) REFERENCES Batches (BatchID)"
            };
            foreach (string sql in ddl) Exec(sql);
        }

        private void AddUser(string login, string password, string role, string fullName, string organization)
        {
            Pbkdf2PasswordHasher passwordHasher = new Pbkdf2PasswordHasher();
            string salt = passwordHasher.CreateSalt();
            Exec("INSERT INTO Users ([Login], PasswordHash, Salt, UserRole, FullName, Organization) VALUES (?, ?, ?, ?, ?, ?)",
                login, passwordHasher.Hash(password, salt), salt, role, fullName, organization);
        }

        private void Seed()
        {
            AddUser("admin", "Admin123!", "admin", "Администратор склада", "Склад фармацевтической фирмы");
            AddUser("user", "User123!", "user", "Иванов Иван Иванович", "Аптека №1");
            string[] names =
            {
                "Петрова Анна Сергеевна", "Сидоров Олег Петрович", "Кузнецова Мария Ивановна",
                "Смирнов Дмитрий Алексеевич", "Попова Елена Викторовна", "Волков Андрей Николаевич",
                "Соколова Наталья Юрьевна", "Морозов Павел Игоревич", "Орлова Ольга Дмитриевна"
            };
            for (int i = 0; i < names.Length; i++)
                AddUser("pharmacy" + (i + 2), "User123!", "user", names[i], "Аптека №" + (i + 2));

            string[] categories =
            {
                "Антибиотики", "Обезболивающие и жаропонижающие", "Противовирусные", "Сердечно-сосудистые",
                "Желудочно-кишечные", "Антигистаминные", "Витамины и минералы", "Седативные",
                "Противодиабетические", "Дерматологические"
            };
            foreach (string category in categories) Exec("INSERT INTO Categories (CategoryName) VALUES (?)", category);

            string[] suppliers =
            {
                "ООО «Фармсклад»", "АО «Протек»", "ООО «Катрен»", "ООО «Роста»", "ООО «СИА Интернейшнл»",
                "ООО «Фармкомплект»", "ООО «Биотек-Сибирь»", "ООО «МедЛайн»", "АО «Аптека-Холдинг»", "ООО «Сибфарм»"
            };
            for (int i = 0; i < suppliers.Length; i++)
                Exec("INSERT INTO Suppliers (SupplierName, Phone, Email) VALUES (?, ?, ?)",
                    suppliers[i], "+7 (391) 200-00-" + (10 + i), "sales" + (i + 1) + "@supplier.example");

            object[][] medicines =
            {
                new object[] { "Амоксициллин 500 мг №16", 1, "Синтез", 185m, "Хранить при температуре до 25 °C", true },
                new object[] { "Азитромицин 500 мг №3", 1, "Озон", 320m, "Хранить при температуре до 25 °C", true },
                new object[] { "Парацетамол 500 мг №20", 2, "Фармстандарт", 45m, "Хранить при температуре до 25 °C", false },
                new object[] { "Ибупрофен 200 мг №50", 2, "Реневал", 110m, "Хранить при температуре до 25 °C", false },
                new object[] { "Кеторол 10 мг №20", 2, "Д-р Реддис", 140m, "Хранить при температуре до 25 °C", true },
                new object[] { "Ацикловир 200 мг №20", 3, "Вертекс", 95m, "Хранить при температуре до 25 °C", false },
                new object[] { "Арбидол 100 мг №10", 3, "Фармстандарт", 520m, "Хранить при температуре до 25 °C", false },
                new object[] { "Амлодипин 5 мг №30", 4, "Берлин-Хеми", 130m, "Хранить в защищённом от света месте", true },
                new object[] { "Бисопролол 5 мг №30", 4, "Озон", 160m, "Хранить в защищённом от света месте", true },
                new object[] { "Омепразол 20 мг №30", 5, "Канонфарма", 99m, "Хранить при температуре до 25 °C", false },
                new object[] { "Мезим форте №20", 5, "Берлин-Хеми", 245m, "Хранить при температуре до 25 °C", false },
                new object[] { "Лоратадин 10 мг №10", 6, "Озон", 75m, "Хранить при температуре до 25 °C", false },
                new object[] { "Цетиризин 10 мг №20", 6, "Вертекс", 120m, "Хранить при температуре до 25 °C", false },
                new object[] { "Аскорбиновая кислота 500 мг №50", 7, "Мирролла", 90m, "Хранить в сухом месте", false },
                new object[] { "Магний B6 №50", 7, "Эвалар", 380m, "Хранить в сухом месте", false },
                new object[] { "Валерианы экстракт №50", 8, "Эвалар", 60m, "Хранить в защищённом от света месте", false },
                new object[] { "Метформин 850 мг №60", 9, "Канонфарма", 210m, "Хранить при температуре до 25 °C", true },
                new object[] { "Пантенол спрей 130 г", 10, "Тева", 450m, "Хранить при температуре до 15 °C", false }
            };
            foreach (object[] medicine in medicines)
                Exec("INSERT INTO Medicines (MedicineName, CategoryID, Manufacturer, Price, StorageConditions, IsPrescription) VALUES (?, ?, ?, ?, ?, ?)",
                    medicine[0], medicine[1], medicine[2], medicine[3], medicine[4], medicine[5]);

            DateTime today = DateTime.Today;
            Random random = new Random(2026);
            int[] extraExpiryDays = { 20, -10, 400, 700 };
            for (int i = 1; i <= medicines.Length; i++)
            {
                Exec("INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                    i, (i % 10) + 1, "A" + (100 + i), 50 + random.Next(0, 26) * 10,
                    today.AddDays(-random.Next(20, 120)), today.AddDays(500 + random.Next(0, 600)));
            }
            for (int i = 0; i < extraExpiryDays.Length; i++)
            {
                int medicineId = (i * 4) % medicines.Length + 1;
                Exec("INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                    medicineId, ((medicineId + 3) % 10) + 1, "B" + (200 + i), 30 + i * 20,
                    today.AddDays(-200), today.AddDays(extraExpiryDays[i]));
            }

            string[] statuses = { "Новый", "Выполнен", "Выполнен", "Отменён" };
            for (int i = 0; i < 12; i++)
            {
                int userId = 2 + (i % 10);
                Exec("INSERT INTO Orders (UserID, OrderDate, OrderStatus) VALUES (?, ?, ?)",
                    userId, today.AddDays(-(i * 3 + 1)).AddHours(10), statuses[i % statuses.Length]);
                int orderId = Convert.ToInt32(Scalar("SELECT MAX(OrderID) FROM Orders"));
                for (int j = 0; j < 2; j++)
                {
                    int medicineIndex = (i * 2 + j) % medicines.Length;
                    int quantity = 1 + random.Next(0, 5);
                    decimal unitPrice = (decimal)medicines[medicineIndex][3];
                    Exec("INSERT INTO OrderItems (OrderID, MedicineID, Quantity, UnitPrice, LineSum) VALUES (?, ?, ?, ?, ?)",
                        orderId, medicineIndex + 1, quantity, unitPrice, 0m);
                }
                Exec("UPDATE OrderItems SET LineSum = Quantity * UnitPrice WHERE OrderID = ?", orderId);
            }
        }

        private OleDbConnection Open()
        {
            return new AccessConnectionFactory(databasePath).Open();
        }

        private int Exec(string sql, params object[] values)
        {
            using (OleDbConnection connection = Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values))
                return command.ExecuteNonQuery();
        }

        private object Scalar(string sql, params object[] values)
        {
            using (OleDbConnection connection = Open())
            using (OleDbCommand command = CreateCommand(connection, sql, values))
                return command.ExecuteScalar();
        }

        private static OleDbCommand CreateCommand(OleDbConnection connection, string sql, object[] values)
        {
            OleDbCommand command = new OleDbCommand(sql, connection);
            try
            {
                if (values != null)
                    for (int i = 0; i < values.Length; i++)
                        command.Parameters.Add(CreateParameter("p" + i, values[i]));
                return command;
            }
            catch
            {
                command.Dispose();
                throw;
            }
        }

        private static OleDbParameter CreateParameter(string name, object value)
        {
            if (value == null || value is DBNull)
                return new OleDbParameter(name, OleDbType.VarWChar) { Value = DBNull.Value };
            if (value is DateTime) return new OleDbParameter(name, OleDbType.Date) { Value = value };
            if (value is bool) return new OleDbParameter(name, OleDbType.Boolean) { Value = value };
            if (value is decimal) return new OleDbParameter(name, OleDbType.Currency) { Value = value };
            if (value is int) return new OleDbParameter(name, OleDbType.Integer) { Value = value };
            if (value is string) return new OleDbParameter(name, OleDbType.VarWChar) { Value = value };
            return new OleDbParameter(name, value);
        }

        private List<string> GetTables()
        {
            List<string> result = new List<string>();
            using (OleDbConnection connection = Open())
            {
                DataTable tables = connection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables,
                    new object[] { null, null, null, "TABLE" });
                foreach (DataRow row in tables.Rows)
                    result.Add(Convert.ToString(row["TABLE_NAME"]));
            }
            return result;
        }

        private static string FindProvider()
        {
            string[] candidates = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
            DataTable sources = new OleDbEnumerator().GetElements();
            foreach (string candidate in candidates)
                foreach (DataRow source in sources.Rows)
                    if (string.Equals(Convert.ToString(source["SOURCES_NAME"]), candidate, StringComparison.OrdinalIgnoreCase))
                        return candidate;
            throw new InvalidOperationException(
                "Не найден драйвер Microsoft Access (ACE OLEDB). Проверьте разрядность драйвера и приложения.");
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

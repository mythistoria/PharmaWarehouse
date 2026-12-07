using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace WindowsFormsApp1
{
    /// <summary>Создание файла БД, таблиц (3НФ) и тестовых данных при первом запуске.</summary>
    public static partial class Db
    {
        private const string OrderItemLineSumQueryName = "qUpdateOrderItemLineSums";
        private const string OrderItemLineSumQuerySql =
            "PARAMETERS [pOrderID] Long; UPDATE OrderItems SET LineSum = Quantity * UnitPrice WHERE OrderID = [pOrderID];";

        /// <summary>Создаёт или обновляет файл базы данных и необходимые объекты схемы.</summary>
        public static void Initialize()
        {
            bool created = false;
            if (!File.Exists(DbPath))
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
                        File.Delete(DbPath);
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

            EnsureOrderItemLineSum();
            EnsureOrderBatchAllocations();
            EnsureViews();
            EnsureOrderItemLineSumQuery();
        }

        private static void EnsureOrderItemLineSum()
        {
            using (System.Data.OleDb.OleDbConnection conn = Open())
            {
                System.Data.DataTable columns = conn.GetOleDbSchemaTable(
                    System.Data.OleDb.OleDbSchemaGuid.Columns,
                    new object[] { null, null, "OrderItems", null });
                bool hasLineSum = false;
                foreach (System.Data.DataRow row in columns.Rows)
                    if (string.Equals(Convert.ToString(row["COLUMN_NAME"]), "LineSum", StringComparison.OrdinalIgnoreCase))
                    {
                        hasLineSum = true;
                        break;
                    }
                if (!hasLineSum)
                {
                    using (System.Data.OleDb.OleDbCommand cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "ALTER TABLE OrderItems ADD COLUMN LineSum CURRENCY";
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            Exec("UPDATE OrderItems SET LineSum = Quantity * UnitPrice");
            Exec("ALTER TABLE OrderItems ALTER COLUMN LineSum CURRENCY NOT NULL");
        }

        private static void EnsureOrderBatchAllocations()
        {
            List<string> tables = GetTables();
            if (tables.Exists(delegate (string name) { return string.Equals(name, "OrderBatchAllocations", StringComparison.OrdinalIgnoreCase); }))
                return;

            Exec("CREATE TABLE OrderBatchAllocations (AllocationID COUNTER PRIMARY KEY, ItemID LONG NOT NULL, BatchID LONG NOT NULL, Quantity LONG NOT NULL)");
            Exec("ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_item FOREIGN KEY (ItemID) REFERENCES OrderItems (ItemID)");
            Exec("ALTER TABLE OrderBatchAllocations ADD CONSTRAINT fk_alloc_batch FOREIGN KEY (BatchID) REFERENCES Batches (BatchID)");
        }

        /// <summary>Представления Access, используемые экранами приложения.</summary>
        private static void EnsureViews()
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
            using (System.Data.OleDb.OleDbConnection conn = Open())
            {
                System.Data.DataTable t = conn.GetOleDbSchemaTable(System.Data.OleDb.OleDbSchemaGuid.Views, null);
                foreach (System.Data.DataRow r in t.Rows)
                    existing.Add(Convert.ToString(r["TABLE_NAME"]));
            }
            foreach (string[] v in views)
                if (!existing.Exists(delegate (string n) { return string.Equals(n, v[0], StringComparison.OrdinalIgnoreCase); }))
                    Exec(v[1]);

            if (existing.Exists(delegate (string n) { return string.Equals(n, "vOrderItemsCalc", StringComparison.OrdinalIgnoreCase); }))
                Exec("DROP VIEW vOrderItemsCalc");
        }

        private static void EnsureOrderItemLineSumQuery()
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
                    new object[] { DbPath, false, false, "" });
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

        /// <summary>Создаёт пустой .accdb через ADOX (позднее связывание, без COM-ссылок в проекте).</summary>
        private static void CreateDatabaseFile()
        {
            Type t = Type.GetTypeFromProgID("ADOX.Catalog");
            if (t == null)
                throw new InvalidOperationException("Компонент ADOX не найден. Не удалось создать файл базы данных.");
            object catalog = Activator.CreateInstance(t);
            try
            {
                t.InvokeMember("Create", BindingFlags.InvokeMethod, null, catalog,
                    new object[] { "Provider=" + FindProvider() + ";Data Source=" + DbPath + ";" });
            }
            finally
            {
                Marshal.ReleaseComObject(catalog);
            }
        }

        private static void CreateSchema()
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

        private static void AddUser(string login, string password, string role, string fullName, string org)
        {
            string salt = Security.NewSalt();
            Exec("INSERT INTO Users ([Login], PasswordHash, Salt, UserRole, FullName, Organization) VALUES (?, ?, ?, ?, ?, ?)",
                login, Security.Hash(password, salt), salt, role, fullName, org);
        }

        private static void Seed()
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

            string[] cats =
            {
                "Антибиотики", "Обезболивающие и жаропонижающие", "Противовирусные", "Сердечно-сосудистые",
                "Желудочно-кишечные", "Антигистаминные", "Витамины и минералы", "Седативные",
                "Противодиабетические", "Дерматологические"
            };
            foreach (string c in cats) Exec("INSERT INTO Categories (CategoryName) VALUES (?)", c);

            string[] sup =
            {
                "ООО «Фармсклад»", "АО «Протек»", "ООО «Катрен»", "ООО «Роста»", "ООО «СИА Интернейшнл»",
                "ООО «Фармкомплект»", "ООО «Биотек-Сибирь»", "ООО «МедЛайн»", "АО «Аптека-Холдинг»", "ООО «Сибфарм»"
            };
            for (int i = 0; i < sup.Length; i++)
                Exec("INSERT INTO Suppliers (SupplierName, Phone, Email) VALUES (?, ?, ?)",
                    sup[i], "+7 (391) 200-00-" + (10 + i), "sales" + (i + 1) + "@supplier.example");

            object[][] meds =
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
            foreach (object[] m in meds)
                Exec("INSERT INTO Medicines (MedicineName, CategoryID, Manufacturer, Price, StorageConditions, IsPrescription) VALUES (?, ?, ?, ?, ?, ?)",
                    m[0], m[1], m[2], m[3], m[4], m[5]);

            DateTime today = DateTime.Today;
            Random rnd = new Random(2026);
            int[] extraExpiryDays = { 20, -10, 400, 700 };
            for (int i = 1; i <= meds.Length; i++)
            {
                Exec("INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                    i, (i % 10) + 1, "A" + (100 + i), 50 + rnd.Next(0, 26) * 10,
                    today.AddDays(-rnd.Next(20, 120)), today.AddDays(500 + rnd.Next(0, 600)));
            }
            for (int k = 0; k < extraExpiryDays.Length; k++)
            {
                int med = (k * 4) % meds.Length + 1;
                Exec("INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                    med, ((med + 3) % 10) + 1, "B" + (200 + k), 30 + k * 20,
                    today.AddDays(-200), today.AddDays(extraExpiryDays[k]));
            }

            string[] statuses = { "Новый", "Выполнен", "Выполнен", "Отменён" };
            for (int i = 0; i < 12; i++)
            {
                int userId = 2 + (i % 10);
                Exec("INSERT INTO Orders (UserID, OrderDate, OrderStatus) VALUES (?, ?, ?)",
                    userId, today.AddDays(-(i * 3 + 1)).AddHours(10), statuses[i % statuses.Length]);
                object last = Scalar("SELECT MAX(OrderID) FROM Orders");
                int orderId = Convert.ToInt32(last);
                for (int j = 0; j < 2; j++)
                {
                    int medIdx = (i * 2 + j) % meds.Length;
                    int quantity = 1 + rnd.Next(0, 5);
                    decimal unitPrice = (decimal)meds[medIdx][3];
                    Exec("INSERT INTO OrderItems (OrderID, MedicineID, Quantity, UnitPrice, LineSum) VALUES (?, ?, ?, ?, ?)",
                        orderId, medIdx + 1, quantity, unitPrice, 0m);
                }
                Exec("UPDATE OrderItems SET LineSum = Quantity * UnitPrice WHERE OrderID = ?", orderId);
            }
        }
    }
}

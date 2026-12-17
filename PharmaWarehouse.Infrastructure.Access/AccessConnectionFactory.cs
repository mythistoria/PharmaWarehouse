using System;
using System.Data.OleDb;
using Microsoft.Win32;

namespace PharmaWarehouse.Infrastructure.Access
{
    /// <summary>Создаёт соединения с файлом Access через установленный ACE OLE DB provider.</summary>
    public sealed class AccessConnectionFactory
    {
        private static readonly object ProviderLock = new object();
        private static string provider;
        private readonly string connectionString;

        public AccessConnectionFactory(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Путь к базе данных не задан.", "databasePath");
            connectionString = "Provider=" + FindProvider() + ";Data Source=" + databasePath + ";";
        }

        public OleDbConnection Open()
        {
            OleDbConnection connection = new OleDbConnection(connectionString);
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

        private static string FindProvider()
        {
            lock (ProviderLock)
            {
                if (provider != null) return provider;
                string[] candidates = { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0" };
                foreach (string candidate in candidates)
                {
                    using (RegistryKey key = Registry.ClassesRoot.OpenSubKey(candidate))
                    {
                        if (key == null) continue;
                        provider = candidate;
                        return provider;
                    }
                }
            }

            throw new InvalidOperationException(
                "Не найден драйвер Microsoft Access (ACE OLEDB). Проверьте разрядность драйвера и приложения.");
        }
    }
}

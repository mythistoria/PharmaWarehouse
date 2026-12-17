using System;
using System.IO;
using System.Windows.Forms;
using PharmaWarehouse.Application.Catalog;
using PharmaWarehouse.Application.Inventory;
using PharmaWarehouse.Application.Orders;
using PharmaWarehouse.Application.Reporting;
using PharmaWarehouse.Application.Schema;
using PharmaWarehouse.Application.Suppliers;
using PharmaWarehouse.Application.Users;
using PharmaWarehouse.Infrastructure.Access;
using PharmaWarehouse.Infrastructure.Access.Catalog;
using PharmaWarehouse.Infrastructure.Access.Inventory;
using PharmaWarehouse.Infrastructure.Access.Initialization;
using PharmaWarehouse.Infrastructure.Access.Orders;
using PharmaWarehouse.Infrastructure.Access.Reporting;
using PharmaWarehouse.Infrastructure.Access.Schema;
using PharmaWarehouse.Infrastructure.Access.Security;
using PharmaWarehouse.Infrastructure.Access.Suppliers;
using PharmaWarehouse.Infrastructure.Access.Users;

namespace WindowsFormsApp1
{
    /// <summary>Точка входа и управление циклами авторизации приложения.</summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            IOrderService orderService;
            ICatalogService catalogService;
            ISupplierService supplierService;
            IBatchService batchService;
            IInventoryAlertService inventoryAlertService;
            ISalesReportingService salesReportingService;
            IAuthenticationService authenticationService;
            ITableSchemaService tableSchemaService;
            string databasePath = Path.Combine(Application.StartupPath, "PharmaWarehouse.accdb");
            try
            {
                new AccessDatabaseInitializer(databasePath).Initialize();
                AccessConnectionFactory connections = new AccessConnectionFactory(databasePath);
                IOrderRepository orderRepository = new AccessOrderRepository(connections);
                orderService = new OrderService(orderRepository, new SystemClock());
                ICatalogRepository catalogRepository = new AccessCatalogRepository(connections);
                catalogService = new CatalogService(catalogRepository);
                ISupplierRepository supplierRepository = new AccessSupplierRepository(connections);
                supplierService = new SupplierService(supplierRepository);
                IBatchRepository batchRepository = new AccessBatchRepository(connections);
                batchService = new BatchService(batchRepository);
                IInventoryAlertRepository inventoryAlertRepository = new AccessInventoryAlertRepository(connections);
                inventoryAlertService = new InventoryAlertService(inventoryAlertRepository);
                ISalesReportingRepository salesReportingRepository = new AccessSalesReportingRepository(connections);
                salesReportingService = new SalesReportingService(salesReportingRepository);
                IUserRepository userRepository = new AccessUserRepository(connections);
                IPasswordHasher passwordHasher = new Pbkdf2PasswordHasher();
                authenticationService = new AuthenticationService(userRepository, passwordHasher);
                ITableSchemaRepository tableSchemaRepository = new AccessTableSchemaRepository(connections, databasePath);
                tableSchemaService = new TableSchemaService(tableSchemaRepository);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подготовить базу данных:\n\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                using (LoginForm login = new LoginForm(authenticationService))
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }

                Form main;
                if (Session.IsAdmin)
                    main = new AdminForm(orderService, catalogService, supplierService, batchService,
                        inventoryAlertService, salesReportingService, tableSchemaService, databasePath);
                else main = new UserForm(orderService, catalogService);

                DialogResult result;
                using (main)
                {
                    result = main.ShowDialog();
                }
                Session.Clear();
                if (result != DialogResult.Retry) break; // Retry = «Выйти из учётной записи»
            }
        }
    }
}

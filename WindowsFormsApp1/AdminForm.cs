using System;
using System.Drawing;
using System.Windows.Forms;
using PharmaWarehouse.Application.Catalog;
using PharmaWarehouse.Application.Inventory;
using PharmaWarehouse.Application.Orders;
using PharmaWarehouse.Application.Reporting;
using PharmaWarehouse.Application.Schema;
using PharmaWarehouse.Application.Suppliers;

namespace WindowsFormsApp1
{
    /// <summary>Рабочее окно администратора.</summary>
    public class AdminForm : Form
    {
        private readonly IOrderService orderService;
        private readonly ICatalogService catalogService;
        private readonly ISupplierService supplierService;
        private readonly IBatchService batchService;
        private readonly IInventoryAlertService inventoryAlertService;
        private readonly ISalesReportingService salesReportingService;
        private readonly ITableSchemaService tableSchemaService;
        private readonly string databasePath;

        /// <summary>Создаёт рабочее окно администратора со всеми административными вкладками.</summary>
        public AdminForm(IOrderService orderService, ICatalogService catalogService,
            ISupplierService supplierService, IBatchService batchService, IInventoryAlertService inventoryAlertService,
            ISalesReportingService salesReportingService, ITableSchemaService tableSchemaService, string databasePath)
        {
            if (orderService == null) throw new ArgumentNullException("orderService");
            if (catalogService == null) throw new ArgumentNullException("catalogService");
            if (supplierService == null) throw new ArgumentNullException("supplierService");
            if (batchService == null) throw new ArgumentNullException("batchService");
            if (inventoryAlertService == null) throw new ArgumentNullException("inventoryAlertService");
            if (salesReportingService == null) throw new ArgumentNullException("salesReportingService");
            if (tableSchemaService == null) throw new ArgumentNullException("tableSchemaService");
            if (string.IsNullOrWhiteSpace(databasePath)) throw new ArgumentException("Путь к базе данных не задан.", "databasePath");
            this.orderService = orderService;
            this.catalogService = catalogService;
            this.supplierService = supplierService;
            this.batchService = batchService;
            this.inventoryAlertService = inventoryAlertService;
            this.salesReportingService = salesReportingService;
            this.tableSchemaService = tableSchemaService;
            this.databasePath = databasePath;
            Text = "Склад фармацевтической фирмы — администратор: " + Session.FullName;
            Font = Ui.DefaultFont;
            StartPosition = FormStartPosition.CenterScreen;
            Shown += delegate { ShowStockAlerts(); };
            ClientSize = new Size(1200, 720);
            MinimumSize = new Size(1000, 600);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            Button logout = Ui.Btn("Выйти", delegate
            {
                DialogResult = DialogResult.Retry;
                Close();
            });
            logout.Dock = DockStyle.Right;
            top.Controls.Add(logout);
            Label l = new Label();
            l.Text = "Администратор: " + Session.FullName;
            l.Dock = DockStyle.Left;
            l.AutoSize = false;
            l.Width = 600;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Font = new Font(Ui.DefaultFont, FontStyle.Bold);
            top.Controls.Add(l);
            root.Controls.Add(top, 0, 0);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            root.Controls.Add(tabs, 0, 1);

            try
            {
                AddTab(tabs, "Препараты", new MedicinesTab(catalogService));
                AddTab(tabs, "Поставщики", new SuppliersTab(supplierService));
                AddTab(tabs, "Партии на складе", new BatchesTab(batchService));
                AddTab(tabs, "Заказы", new OrdersTab(orderService));
                AddTab(tabs, "Отчёты", new SalesReportTab(salesReportingService));
                AddTab(tabs, "Аналитика", new SalesAnalyticsTab(salesReportingService));
                AddTab(tabs, "Контроль склада", new StockAlertsTab(inventoryAlertService));
                AddTab(tabs, "Конструктор таблиц", new TableBuilderTab(tableSchemaService, databasePath));
            }
            catch (Exception ex)
            {
                Ui.Error("Ошибка загрузки данных: " + ex.Message);
            }
        }

        private void ShowStockAlerts()
        {
            try
            {
                System.Collections.Generic.IList<ExpiringBatchAlert> expiryAlerts =
                    inventoryAlertService.GetExpiringBatches(DateTime.Today);
                System.Collections.Generic.IList<LowStockAlert> lowStockAlerts =
                    inventoryAlertService.GetLowStockMedicines(20);
                if (expiryAlerts.Count == 0 && lowStockAlerts.Count == 0) return;

                using (StockAlertsDialog dialog = new StockAlertsDialog(expiryAlerts, lowStockAlerts, 20))
                    dialog.ShowDialog(this);
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось проверить складские предупреждения при входе: " + ex.Message);
            }
        }

        private static void AddTab(TabControl tabs, string title, Control content)
        {
            TabPage p = new TabPage(title);
            content.Dock = DockStyle.Fill;
            p.Controls.Add(content);
            tabs.TabPages.Add(p);
        }
    }
}

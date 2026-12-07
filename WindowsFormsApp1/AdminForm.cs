using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Рабочее окно администратора.</summary>
    public class AdminForm : Form
    {
        /// <summary>Создаёт рабочее окно администратора со всеми административными вкладками.</summary>
        public AdminForm()
        {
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
                AddTab(tabs, "Препараты", new MedicinesTab());
                AddTab(tabs, "Поставщики", new SuppliersTab());
                AddTab(tabs, "Партии на складе", new BatchesTab());
                AddTab(tabs, "Заказы", new OrdersTab());
                AddTab(tabs, "Отчёты", new SalesReportTab());
                AddTab(tabs, "Аналитика", new SalesAnalyticsTab());
                AddTab(tabs, "Контроль склада", new StockAlertsTab());
                AddTab(tabs, "Конструктор таблиц", new TableBuilderTab());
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
                System.Data.DataTable expiryAlerts = StockAlertsTab.GetExpiryAlerts();
                System.Data.DataTable lowStockAlerts = StockAlertsTab.GetLowStockAlerts(20);
                if (expiryAlerts.Rows.Count == 0 && lowStockAlerts.Rows.Count == 0) return;

                using (StockAlertsDialog dialog = new StockAlertsDialog(expiryAlerts, lowStockAlerts))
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

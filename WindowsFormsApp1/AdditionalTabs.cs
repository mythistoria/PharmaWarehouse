using System;
using System.Data;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Отчёт по выполненным заказам за выбранный период с экспортом CSV.</summary>
    public class SalesReportTab : UserControl
    {
        private readonly DateTimePicker dateFrom = new DateTimePicker();
        private readonly DateTimePicker dateTo = new DateTimePicker();
        private readonly Label lblSummary = new Label();
        private readonly DataGridView grid = new DataGridView();
        private DataTable reportData;
        private int reportOrderCount;
        private decimal reportRevenue;

        public SalesReportTab()
        {
            Dock = DockStyle.Fill;
            dateFrom.Format = DateTimePickerFormat.Short;
            dateTo.Format = DateTimePickerFormat.Short;
            dateFrom.Value = DateTime.Today.AddDays(-30);
            dateTo.Value = DateTime.Today;

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.AutoSize = true;
            bar.Controls.Add(Ui.Lbl("С даты:"));
            dateFrom.Width = 110;
            bar.Controls.Add(dateFrom);
            bar.Controls.Add(Ui.Lbl("По дату:"));
            dateTo.Width = 110;
            bar.Controls.Add(dateTo);
            bar.Controls.Add(Ui.Btn("Сформировать отчёт", delegate { LoadReport(); }));
            bar.Controls.Add(Ui.Btn("Экспорт CSV", delegate { ExportCsv(); }));

            lblSummary.Dock = DockStyle.Top;
            lblSummary.AutoSize = true;
            lblSummary.Padding = new Padding(8);
            lblSummary.Font = new System.Drawing.Font(Ui.DefaultFont, System.Drawing.FontStyle.Bold);

            Ui.StyleGrid(grid);
            Controls.Add(grid);
            Controls.Add(lblSummary);
            Controls.Add(bar);
            LoadReport();
        }

        private void LoadReport()
        {
            if (dateFrom.Value.Date > dateTo.Value.Date)
            {
                Ui.Warn("Начальная дата не может быть позже конечной.");
                return;
            }

            try
            {
                DateTime from = dateFrom.Value.Date;
                DateTime toExclusive = dateTo.Value.Date.AddDays(1);
                DataTable count = Db.Query(
                    "SELECT COUNT(*) FROM Orders WHERE OrderStatus = ? AND OrderDate >= ? AND OrderDate < ?",
                    "Выполнен", from, toExclusive);
                DataTable total = Db.Query(
                    "SELECT SUM(i.LineSum) FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ?",
                    "Выполнен", from, toExclusive);
                reportOrderCount = Convert.ToInt32(count.Rows[0][0]);
                reportRevenue = total.Rows[0][0] is DBNull ? 0m : Convert.ToDecimal(total.Rows[0][0]);

                reportData = Db.Query(
                    "SELECT m.MedicineName, SUM(i.Quantity) AS UnitsSold, SUM(i.LineSum) AS Revenue " +
                    "FROM (Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID) " +
                    "INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY m.MedicineName ORDER BY SUM(i.LineSum) DESC",
                    "Выполнен", from, toExclusive);
                grid.DataSource = reportData;
                Ui.Header(grid, "MedicineName", "Препарат");
                Ui.Header(grid, "UnitsSold", "Продано, шт.");
                Ui.Header(grid, "Revenue", "Выручка, руб.");
                Ui.Format(grid, "Revenue", "N2");
                lblSummary.Text = "Заказов: " + reportOrderCount + "    Выручка: " + reportRevenue.ToString("N2") + " руб.";
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось сформировать отчёт: " + ex.Message);
            }
        }

        private void ExportCsv()
        {
            if (reportData == null)
            {
                Ui.Warn("Сначала сформируйте отчёт.");
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Экспорт отчёта по продажам";
                dialog.Filter = "CSV-файлы (*.csv)|*.csv";
                dialog.FileName = "Отчёт_продаж_" + dateFrom.Value.ToString("yyyyMMdd") + "_" + dateTo.Value.ToString("yyyyMMdd") + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("Период;" + dateFrom.Value.ToString("dd.MM.yyyy") + " - " + dateTo.Value.ToString("dd.MM.yyyy"));
                        writer.WriteLine("Заказов;" + reportOrderCount);
                        writer.WriteLine("Выручка, руб.;" + reportRevenue.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture));
                        writer.WriteLine();
                        writer.WriteLine("Препарат;Продано, шт.;Выручка, руб.");
                        foreach (DataRow row in reportData.Rows)
                        {
                            writer.WriteLine(Csv(row["MedicineName"]) + ";" +
                                Convert.ToString(row["UnitsSold"]) + ";" +
                                Convert.ToDecimal(row["Revenue"]).ToString("0.00", System.Globalization.CultureInfo.CurrentCulture));
                        }
                    }
                    Ui.Info("Отчёт сохранён в CSV.");
                }
                catch (Exception ex)
                {
                    Ui.Error("Не удалось сохранить CSV: " + ex.Message);
                }
            }
        }

        private static string Csv(object value)
        {
            string text = Convert.ToString(value);
            return "\"" + (text ?? "").Replace("\"", "\"\"") + "\"";
        }
    }

    /// <summary>Контроль партий с истёкшим/близким сроком годности и малого остатка.</summary>
    public class StockAlertsTab : UserControl
    {
        private readonly DataGridView gridExpiry = new DataGridView();
        private readonly DataGridView gridStock = new DataGridView();
        private readonly NumericUpDown nudThreshold = new NumericUpDown();

        public StockAlertsTab()
        {
            Dock = DockStyle.Fill;
            nudThreshold.Minimum = 0;
            nudThreshold.Maximum = 1000000;
            nudThreshold.Value = 20;
            nudThreshold.Width = 90;

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.AutoSize = true;
            bar.Controls.Add(Ui.Lbl("Порог низкого остатка, шт.:"));
            bar.Controls.Add(nudThreshold);
            bar.Controls.Add(Ui.Btn("Обновить предупреждения", delegate { RefreshAlerts(); }));

            Label expiryTitle = Ui.Lbl("Просроченные и истекающие в течение 30 дней партии");
            expiryTitle.Dock = DockStyle.Top;
            Label stockTitle = Ui.Lbl("Препараты с низким остатком");
            stockTitle.Dock = DockStyle.Top;
            Ui.StyleGrid(gridExpiry);
            Ui.StyleGrid(gridStock);

            TableLayoutPanel content = new TableLayoutPanel();
            content.Dock = DockStyle.Fill;
            content.ColumnCount = 1;
            content.RowCount = 4;
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            content.Controls.Add(expiryTitle, 0, 0);
            content.Controls.Add(gridExpiry, 0, 1);
            content.Controls.Add(stockTitle, 0, 2);
            content.Controls.Add(gridStock, 0, 3);

            Controls.Add(content);
            Controls.Add(bar);
            RefreshAlerts();
        }

        private void RefreshAlerts()
        {
            try
            {
                DateTime expiryLimit = DateTime.Today.AddDays(30);
                gridExpiry.DataSource = Db.Query(
                    "SELECT b.SeriesNumber, m.MedicineName, s.SupplierName, b.Quantity, b.ExpiryDate, b.DaysLeft " +
                    "FROM (vBatchesCalc AS b INNER JOIN Medicines AS m ON m.MedicineID = b.MedicineID) " +
                    "INNER JOIN Suppliers AS s ON s.SupplierID = b.SupplierID " +
                    "WHERE b.Quantity > 0 AND b.ExpiryDate <= ? ORDER BY b.ExpiryDate",
                    expiryLimit);
                Ui.Header(gridExpiry, "SeriesNumber", "Серия");
                Ui.Header(gridExpiry, "MedicineName", "Препарат");
                Ui.Header(gridExpiry, "SupplierName", "Поставщик");
                Ui.Header(gridExpiry, "Quantity", "Остаток");
                Ui.Header(gridExpiry, "ExpiryDate", "Годен до");
                Ui.Header(gridExpiry, "DaysLeft", "Дней до окончания");
                Ui.Format(gridExpiry, "ExpiryDate", "dd.MM.yyyy");

                gridStock.DataSource = Db.Query(
                    "SELECT m.MedicineName, m.Price, s.InStock FROM Medicines AS m " +
                    "INNER JOIN vMedicineStock AS s ON s.MedicineID = m.MedicineID " +
                    "WHERE s.InStock <= ? ORDER BY s.InStock, m.MedicineName",
                    (int)nudThreshold.Value);
                Ui.Header(gridStock, "MedicineName", "Препарат");
                Ui.Header(gridStock, "Price", "Цена, руб.");
                Ui.Header(gridStock, "InStock", "Остаток, шт.");
                Ui.Format(gridStock, "Price", "N2");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось загрузить складские предупреждения: " + ex.Message);
            }
        }
    }
}

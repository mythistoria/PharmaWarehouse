using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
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
        private DateTime reportFrom;
        private DateTime reportTo;
        private int reportOrderCount;
        private decimal reportRevenue;

        /// <summary>Создаёт вкладку отчётов о выполненных заказах.</summary>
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
                int orderCount = Convert.ToInt32(count.Rows[0][0]);
                decimal revenue = total.Rows[0][0] is DBNull ? 0m : Convert.ToDecimal(total.Rows[0][0]);

                DataTable newReportData = Db.Query(
                    "SELECT m.MedicineName, SUM(i.Quantity) AS UnitsSold, SUM(i.LineSum) AS Revenue " +
                    "FROM (Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID) " +
                    "INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY m.MedicineName ORDER BY SUM(i.LineSum) DESC",
                    "Выполнен", from, toExclusive);
                reportData = newReportData;
                reportFrom = from;
                reportTo = dateTo.Value.Date;
                reportOrderCount = orderCount;
                reportRevenue = revenue;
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
                dialog.FileName = "Отчёт_продаж_" + reportFrom.ToString("yyyyMMdd") + "_" + reportTo.ToString("yyyyMMdd") + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("Период;" + reportFrom.ToString("dd.MM.yyyy") + " - " + reportTo.ToString("dd.MM.yyyy"));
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
            string text = Convert.ToString(value) ?? "";
            string firstNonWhitespace = text.TrimStart();
            if (firstNonWhitespace.Length > 0 && "=+-@".IndexOf(firstNonWhitespace[0]) >= 0)
                text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }
    }

    /// <summary>Показывает предупреждения о сроках годности и низких остатках.</summary>
    public class StockAlertsTab : UserControl
    {
        private readonly DataGridView gridExpiry = new DataGridView();
        private readonly DataGridView gridStock = new DataGridView();
        private readonly NumericUpDown nudThreshold = new NumericUpDown();

        /// <summary>Создаёт вкладку управления предупреждениями склада.</summary>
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

        /// <summary>Возвращает партии, срок годности которых истекает в течение ближайших 30 дней или уже истёк.</summary>
        public static DataTable GetExpiryAlerts()
        {
            DateTime expiryLimit = DateTime.Today.AddDays(30);
            return Db.Query(
                "SELECT b.SeriesNumber, m.MedicineName, s.SupplierName, b.Quantity, b.ExpiryDate, b.DaysLeft " +
                "FROM (vBatchesCalc AS b INNER JOIN Medicines AS m ON m.MedicineID = b.MedicineID) " +
                "INNER JOIN Suppliers AS s ON s.SupplierID = b.SupplierID " +
                "WHERE b.Quantity > 0 AND b.ExpiryDate <= ? ORDER BY b.ExpiryDate",
                expiryLimit);
        }

        /// <summary>Возвращает препараты с доступным остатком не выше указанного порога.</summary>
        public static DataTable GetLowStockAlerts(int threshold)
        {
            return Db.Query(
                "SELECT m.MedicineName, m.Price, s.InStock FROM Medicines AS m " +
                "INNER JOIN vMedicineStock AS s ON s.MedicineID = m.MedicineID " +
                "WHERE s.InStock <= ? ORDER BY s.InStock, m.MedicineName",
                threshold);
        }

        private void RefreshAlerts()
        {
            try
            {
                gridExpiry.DataSource = GetExpiryAlerts();
                Ui.Header(gridExpiry, "SeriesNumber", "Серия");
                Ui.Header(gridExpiry, "MedicineName", "Препарат");
                Ui.Header(gridExpiry, "SupplierName", "Поставщик");
                Ui.Header(gridExpiry, "Quantity", "Остаток");
                Ui.Header(gridExpiry, "ExpiryDate", "Годен до");
                Ui.Header(gridExpiry, "DaysLeft", "Дней до окончания");
                Ui.Format(gridExpiry, "ExpiryDate", "dd.MM.yyyy");

                gridStock.DataSource = GetLowStockAlerts((int)nudThreshold.Value);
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

    /// <summary>Отображает диаграммы выручки по препаратам и по месяцам.</summary>
    public class SalesAnalyticsTab : UserControl
    {
        private readonly DateTimePicker dateFrom = new DateTimePicker();
        private readonly DateTimePicker dateTo = new DateTimePicker();
        private readonly SalesChartPanel chartByMedicine = new SalesChartPanel("Выручка по препаратам", true);
        private readonly SalesChartPanel chartByMonth = new SalesChartPanel("Динамика выручки по месяцам", false);
        private readonly Label summary = new Label();

        /// <summary>Создаёт вкладку аналитики продаж.</summary>
        public SalesAnalyticsTab()
        {
            Dock = DockStyle.Fill;
            dateFrom.Format = DateTimePickerFormat.Short;
            dateFrom.Value = DateTime.Today.AddMonths(-11);
            dateTo.Format = DateTimePickerFormat.Short;
            dateTo.Value = DateTime.Today;

            FlowLayoutPanel filters = new FlowLayoutPanel();
            filters.Dock = DockStyle.Top;
            filters.AutoSize = true;
            filters.Controls.Add(Ui.Lbl("С даты:"));
            dateFrom.Width = 110;
            filters.Controls.Add(dateFrom);
            filters.Controls.Add(Ui.Lbl("По дату:"));
            dateTo.Width = 110;
            filters.Controls.Add(dateTo);
            filters.Controls.Add(Ui.Btn("Обновить диаграммы", delegate { LoadCharts(); }));

            summary.Dock = DockStyle.Top;
            summary.AutoSize = true;
            summary.Padding = new Padding(8);
            summary.Font = new System.Drawing.Font(Ui.DefaultFont, System.Drawing.FontStyle.Bold);

            chartByMedicine.Dock = DockStyle.Fill;
            chartByMonth.Dock = DockStyle.Fill;

            TableLayoutPanel charts = new TableLayoutPanel();
            charts.Dock = DockStyle.Fill;
            charts.ColumnCount = 2;
            charts.RowCount = 1;
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.Controls.Add(chartByMedicine, 0, 0);
            charts.Controls.Add(chartByMonth, 1, 0);

            Controls.Add(charts);
            Controls.Add(summary);
            Controls.Add(filters);
            LoadCharts();
        }

        private void LoadCharts()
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
                DataTable byMedicine = Db.Query(
                    "SELECT TOP 10 m.MedicineName, SUM(i.LineSum) AS Revenue " +
                    "FROM (Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID) " +
                    "INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY m.MedicineName ORDER BY SUM(i.LineSum) DESC",
                    "Выполнен", from, toExclusive);
                DataTable byMonth = Db.Query(
                    "SELECT DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1) AS SalesMonth, SUM(i.LineSum) AS Revenue " +
                    "FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ? " +
                    "GROUP BY DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1) " +
                    "ORDER BY DateSerial(Year(o.OrderDate), Month(o.OrderDate), 1)",
                    "Выполнен", from, toExclusive);

                List<KeyValuePair<string, decimal>> medicinePoints = new List<KeyValuePair<string, decimal>>();
                foreach (DataRow row in byMedicine.Rows)
                    medicinePoints.Add(new KeyValuePair<string, decimal>(Convert.ToString(row["MedicineName"]), Convert.ToDecimal(row["Revenue"])));
                chartByMedicine.SetPoints(medicinePoints);

                List<KeyValuePair<string, decimal>> monthPoints = new List<KeyValuePair<string, decimal>>();
                foreach (DataRow row in byMonth.Rows)
                    monthPoints.Add(new KeyValuePair<string, decimal>(Convert.ToDateTime(row["SalesMonth"]).ToString("MM.yyyy"), Convert.ToDecimal(row["Revenue"])));
                chartByMonth.SetPoints(monthPoints);

                object revenue = Db.Scalar(
                    "SELECT SUM(i.LineSum) FROM Orders AS o INNER JOIN OrderItems AS i ON i.OrderID = o.OrderID " +
                    "WHERE o.OrderStatus = ? AND o.OrderDate >= ? AND o.OrderDate < ?",
                    "Выполнен", from, toExclusive);
                decimal total = revenue == null || revenue is DBNull ? 0m : Convert.ToDecimal(revenue);
                summary.Text = "Период: " + from.ToString("dd.MM.yyyy") + " — " + dateTo.Value.Date.ToString("dd.MM.yyyy") +
                    "    Выполненных продаж: " + total.ToString("N2") + " руб.    В диаграмме препаратов показаны 10 лидеров по выручке.";
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось построить диаграммы продаж: " + ex.Message);
            }
        }
    }

    /// <summary>Рисует диаграмму продаж в виде горизонтальных столбцов или линейного графика.</summary>
    public class SalesChartPanel : Panel
    {
        private readonly string title;
        private readonly bool horizontalBars;
        private List<KeyValuePair<string, decimal>> points = new List<KeyValuePair<string, decimal>>();

        /// <summary>Создаёт диаграмму с заголовком и выбранным типом отображения.</summary>
        public SalesChartPanel(string title, bool horizontalBars)
        {
            this.title = title;
            this.horizontalBars = horizontalBars;
            DoubleBuffered = true;
            BackColor = Color.White;
            MinimumSize = new Size(280, 220);
        }

        /// <summary>Заменяет отображаемые подписи и значения диаграммы.</summary>
        public void SetPoints(List<KeyValuePair<string, decimal>> values)
        {
            points = values ?? new List<KeyValuePair<string, decimal>>();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (Font titleFont = new Font(Ui.DefaultFont, FontStyle.Bold))
                graphics.DrawString(title, titleFont, Brushes.Black, new PointF(10, 8));

            if (points.Count == 0)
            {
                graphics.DrawString("Нет продаж за выбранный период", Ui.DefaultFont, Brushes.Gray,
                    new PointF(12, Math.Max(40, Height / 2f)));
                return;
            }

            if (horizontalBars) DrawBars(graphics);
            else DrawLine(graphics);
        }

        private void DrawBars(Graphics graphics)
        {
            float labelWidth = Math.Min(150, Width * 0.38f);
            float left = labelWidth + 18;
            float right = Width - 62;
            float top = 38;
            float bottom = Height - 18;
            if (right <= left || bottom <= top) return;
            decimal max = 0m;
            foreach (KeyValuePair<string, decimal> point in points)
                if (point.Value > max) max = point.Value;
            if (max <= 0m) max = 1m;
            float rowHeight = (bottom - top) / points.Count;
            using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(55, 126, 184)))
            using (Pen axisPen = new Pen(Color.LightGray))
            using (StringFormat labelFormat = new StringFormat())
            {
                labelFormat.Alignment = StringAlignment.Far;
                labelFormat.LineAlignment = StringAlignment.Center;
                for (int i = 0; i < points.Count; i++)
                {
                    float y = top + rowHeight * i;
                    float barWidth = (right - left) * (float)(points[i].Value / max);
                    graphics.DrawString(TrimLabel(points[i].Key, 22), Font, Brushes.Black,
                        new RectangleF(4, y, labelWidth, rowHeight), labelFormat);
                    graphics.FillRectangle(barBrush, left, y + rowHeight * 0.2f, Math.Max(1f, barWidth), rowHeight * 0.6f);
                    graphics.DrawString(points[i].Value.ToString("N0"), Font, Brushes.Black,
                        new PointF(Math.Min(right + 3, left + barWidth + 4), y + rowHeight * 0.2f));
                    graphics.DrawLine(axisPen, left, y + rowHeight, right, y + rowHeight);
                }
            }
        }

        private void DrawLine(Graphics graphics)
        {
            float left = 52;
            float right = Width - 18;
            float top = 42;
            float bottom = Height - 48;
            if (right <= left || bottom <= top) return;
            decimal max = 0m;
            foreach (KeyValuePair<string, decimal> point in points)
                if (point.Value > max) max = point.Value;
            if (max <= 0m) max = 1m;
            using (Pen gridPen = new Pen(Color.Gainsboro))
            using (Pen linePen = new Pen(Color.FromArgb(42, 112, 173), 2.5f))
            using (SolidBrush pointBrush = new SolidBrush(Color.FromArgb(42, 112, 173)))
            using (StringFormat centered = new StringFormat())
            {
                centered.Alignment = StringAlignment.Center;
                for (int tick = 0; tick <= 4; tick++)
                {
                    float y = bottom - (bottom - top) * tick / 4f;
                    decimal value = max * tick / 4m;
                    graphics.DrawLine(gridPen, left, y, right, y);
                    graphics.DrawString(value.ToString("N0"), Font, Brushes.Gray, new PointF(2, y - Font.Height / 2f));
                }
                PointF previous = PointF.Empty;
                for (int i = 0; i < points.Count; i++)
                {
                    float x = points.Count == 1 ? (left + right) / 2f : left + (right - left) * i / (points.Count - 1f);
                    float y = bottom - (bottom - top) * (float)(points[i].Value / max);
                    PointF current = new PointF(x, y);
                    if (i > 0) graphics.DrawLine(linePen, previous, current);
                    graphics.FillEllipse(pointBrush, x - 4, y - 4, 8, 8);
                    graphics.DrawString(points[i].Key, Font, Brushes.Black,
                        new RectangleF(x - 36, bottom + 6, 72, Font.Height + 4), centered);
                    previous = current;
                }
            }
        }

        private static string TrimLabel(string value, int length)
        {
            if (value == null || value.Length <= length) return value ?? "";
            return value.Substring(0, length - 1) + "…";
        }
    }

    /// <summary>Диалог с партиями, требующими внимания, и препаратами с низким остатком.</summary>
    public class StockAlertsDialog : Form
    {
        /// <summary>Создаёт окно предупреждений из подготовленных наборов данных.</summary>
        public StockAlertsDialog(DataTable expiryAlerts, DataTable lowStockAlerts)
        {
            Text = "Предупреждения по складу";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new System.Drawing.Size(900, 560);
            MinimumSize = new System.Drawing.Size(700, 420);
            ShowInTaskbar = false;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(10);
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label summary = Ui.Lbl("Просроченные/истекающие партии: " + expiryAlerts.Rows.Count +
                "    Препараты с остатком 20 шт. или меньше: " + lowStockAlerts.Rows.Count);
            summary.Font = new System.Drawing.Font(Ui.DefaultFont, System.Drawing.FontStyle.Bold);
            root.Controls.Add(summary, 0, 0);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.TabPages.Add(CreateAlertPage("Срок годности", expiryAlerts, true));
            tabs.TabPages.Add(CreateAlertPage("Низкий остаток", lowStockAlerts, false));
            root.Controls.Add(tabs, 0, 1);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            Button close = Ui.Btn("Закрыть", delegate { Close(); });
            buttons.Controls.Add(close);
            root.Controls.Add(buttons, 0, 2);
            Controls.Add(root);
        }

        private static TabPage CreateAlertPage(string title, DataTable data, bool expiry)
        {
            TabPage page = new TabPage(title);
            DataGridView grid = new DataGridView();
            Ui.StyleGrid(grid);
            grid.DataSource = data;
            if (expiry)
            {
                Ui.Header(grid, "SeriesNumber", "Серия");
                Ui.Header(grid, "MedicineName", "Препарат");
                Ui.Header(grid, "SupplierName", "Поставщик");
                Ui.Header(grid, "Quantity", "Остаток");
                Ui.Header(grid, "ExpiryDate", "Годен до");
                Ui.Header(grid, "DaysLeft", "Дней до окончания");
                Ui.Format(grid, "ExpiryDate", "dd.MM.yyyy");
            }
            else
            {
                Ui.Header(grid, "MedicineName", "Препарат");
                Ui.Header(grid, "Price", "Цена, руб.");
                Ui.Header(grid, "InStock", "Остаток, шт.");
                Ui.Format(grid, "Price", "N2");
            }
            page.Controls.Add(grid);
            return page;
        }
    }
}

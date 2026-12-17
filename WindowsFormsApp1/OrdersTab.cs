using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: создание, просмотр и редактирование заказов и их статусов.</summary>
    public class OrdersTab : UserControl
    {
        private DataGridView gridOrders = new DataGridView();
        private DataGridView gridItems = new DataGridView();
        private ComboBox cbStatus = new ComboBox();
        private ComboBox cbCustomer = new ComboBox();
        private DateTimePicker dtpOrderDate = new DateTimePicker();
        private DateTime selectedOrderDate;
        private int selectedCustomerId;

        /// <summary>Создаёт административную вкладку для управления заказами.</summary>
        public OrdersTab()
        {
            Dock = DockStyle.Fill;

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;

            Ui.StyleGrid(gridOrders);
            Ui.StyleGrid(gridItems);
            split.Panel1.Controls.Add(gridOrders);
            split.Panel2.Controls.Add(gridItems);

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Bottom;
            bar.AutoSize = true;
            bar.Controls.Add(Ui.Btn("Новый заказ", delegate { CreateOrder(); }));
            bar.Controls.Add(Ui.Btn("Редактировать заказ", delegate { EditOrder(); }));
            bar.Controls.Add(Ui.Lbl("Клиент:"));
            cbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCustomer.Width = 180;
            bar.Controls.Add(cbCustomer);
            bar.Controls.Add(Ui.Lbl("Дата заказа:"));
            dtpOrderDate.Format = DateTimePickerFormat.Custom;
            dtpOrderDate.CustomFormat = "dd.MM.yyyy HH:mm";
            dtpOrderDate.ShowUpDown = true;
            dtpOrderDate.Width = 145;
            bar.Controls.Add(dtpOrderDate);
            bar.Controls.Add(Ui.Btn("Сохранить данные", delegate { UpdateOrderDetails(); }));
            bar.Controls.Add(Ui.Lbl("Статус выбранного заказа:"));
            cbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            cbStatus.Items.AddRange(new object[] { "Новый", "Выполнен", "Отменён" });
            cbStatus.SelectedIndex = 0;
            cbStatus.Margin = new Padding(2, 5, 6, 3);
            bar.Controls.Add(cbStatus);
            bar.Controls.Add(Ui.Btn("Применить статус", delegate { ChangeStatus(); }));
            bar.Controls.Add(Ui.Btn("Обновить", delegate { RefreshData(); }));

            Controls.Add(split);
            Controls.Add(bar);

            gridOrders.SelectionChanged += delegate { LoadSelectedOrder(); };
            RefreshData();
        }

        /// <summary>Обновляет список заказов и выбранные позиции.</summary>
        public void RefreshData()
        {
            int keepOrderId = SelectedOrderId();
            cbCustomer.DisplayMember = "FullName";
            cbCustomer.ValueMember = "UserID";
            cbCustomer.DataSource = Db.Query("SELECT UserID, FullName FROM Users WHERE UserRole = ? ORDER BY FullName", "user");
            gridOrders.DataSource = Db.Query(
                "SELECT t.OrderID, t.UserID, t.OrderDate, u.FullName, u.Organization, t.OrderStatus, t.OrderTotal AS Total " +
                "FROM vOrderTotals AS t INNER JOIN Users AS u ON u.UserID = t.UserID ORDER BY t.OrderID DESC");
            Ui.Hide(gridOrders, "UserID");
            Ui.Header(gridOrders, "OrderID", "№ заказа");
            Ui.Header(gridOrders, "OrderDate", "Дата");
            Ui.Header(gridOrders, "FullName", "Клиент");
            Ui.Header(gridOrders, "Organization", "Организация");
            Ui.Header(gridOrders, "OrderStatus", "Статус");
            Ui.Header(gridOrders, "Total", "Сумма, руб.");
            Ui.Format(gridOrders, "OrderDate", "dd.MM.yyyy HH:mm");
            Ui.Format(gridOrders, "Total", "N2");
            if (keepOrderId != 0)
            {
                foreach (DataGridViewRow row in gridOrders.Rows)
                {
                    if (row.DataBoundItem == null) continue;
                    if (Convert.ToInt32(((DataRowView)row.DataBoundItem).Row["OrderID"]) == keepOrderId)
                    {
                        gridOrders.CurrentCell = row.Cells["OrderID"];
                        break;
                    }
                }
            }
            LoadSelectedOrder();
        }

        private int SelectedOrderId()
        {
            if (gridOrders.CurrentRow == null || gridOrders.CurrentRow.DataBoundItem == null) return 0;
            return Convert.ToInt32(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderID"]);
        }

        private void LoadSelectedOrder()
        {
            if (gridOrders.CurrentRow == null || gridOrders.CurrentRow.DataBoundItem == null)
            {
                gridItems.DataSource = null;
                return;
            }

            DataRow order = ((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row;
            selectedOrderDate = Convert.ToDateTime(order["OrderDate"]);
            selectedCustomerId = Convert.ToInt32(order["UserID"]);
            dtpOrderDate.Value = selectedOrderDate;
            cbCustomer.SelectedValue = selectedCustomerId;
            cbStatus.SelectedItem = Convert.ToString(order["OrderStatus"]);
            LoadItems();
        }

        private void LoadItems()
        {
            int id = SelectedOrderId();
            if (id == 0) { gridItems.DataSource = null; return; }
            gridItems.DataSource = Db.Query(
                "SELECT m.MedicineName, i.Quantity, i.UnitPrice, i.LineSum " +
                "FROM OrderItems AS i INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                "WHERE i.OrderID = ? ORDER BY m.MedicineName", id);
            Ui.Header(gridItems, "MedicineName", "Препарат");
            Ui.Header(gridItems, "Quantity", "Количество");
            Ui.Header(gridItems, "UnitPrice", "Цена, руб.");
            Ui.Header(gridItems, "LineSum", "Сумма, руб.");
            Ui.Format(gridItems, "UnitPrice", "N2");
            Ui.Format(gridItems, "LineSum", "N2");
        }

        private void CreateOrder()
        {
            int orderId;
            try
            {
                using (OrderEditorDialog dialog = new OrderEditorDialog(0))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    orderId = Db.CreateOrder(dialog.CustomerId, dialog.GetLines());
                }
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось оформить заказ: " + ex.Message);
                return;
            }

            if (!RefreshAfterMutation("Заказ №" + orderId + " оформлен")) return;
            SelectOrder(orderId);
            Ui.Info("Заказ №" + orderId + " оформлен.");
        }

        private void EditOrder()
        {
            int orderId = SelectedOrderId();
            if (orderId == 0) { Ui.Warn("Выберите заказ."); return; }
            string status = Convert.ToString(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderStatus"]);
            if (!string.Equals(status, "Новый", StringComparison.OrdinalIgnoreCase))
            {
                Ui.Warn("Редактировать можно только заказ со статусом «Новый».");
                return;
            }

            try
            {
                using (OrderEditorDialog dialog = new OrderEditorDialog(orderId))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    Db.UpdateOrder(orderId, dialog.CustomerId, dialog.OrderDate, dialog.GetLines());
                }
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось изменить заказ: " + ex.Message);
                return;
            }

            if (!RefreshAfterMutation("Заказ №" + orderId + " обновлён")) return;
            SelectOrder(orderId);
            Ui.Info("Заказ №" + orderId + " обновлён. Складские списания пересчитаны.");
        }

        private bool RefreshAfterMutation(string completedOperation)
        {
            try
            {
                RefreshData();
                return true;
            }
            catch (Exception ex)
            {
                Ui.Error(completedOperation + ", но список заказов не удалось обновить: " + ex.Message);
                return false;
            }
        }

        private void SelectOrder(int orderId)
        {
            foreach (DataGridViewRow row in gridOrders.Rows)
            {
                if (row.DataBoundItem == null) continue;
                if (Convert.ToInt32(((DataRowView)row.DataBoundItem).Row["OrderID"]) == orderId)
                {
                    gridOrders.CurrentCell = row.Cells["OrderID"];
                    return;
                }
            }
        }

        private void UpdateOrderDetails()
        {
            int id = SelectedOrderId();
            if (id == 0) { Ui.Warn("Выберите заказ."); return; }
            string status = Convert.ToString(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderStatus"]);
            if (!string.Equals(status, "Новый", StringComparison.OrdinalIgnoreCase))
            {
                Ui.Warn("Редактировать данные можно только у заказа со статусом «Новый».");
                return;
            }
            if (cbCustomer.SelectedValue == null) { Ui.Warn("Выберите клиента."); return; }

            DateTime newDate = dtpOrderDate.Value;
            int newCustomerId = Convert.ToInt32(cbCustomer.SelectedValue);
            List<string> assignments = new List<string>();
            List<object> parameters = new List<object>();
            if (newDate != selectedOrderDate)
            {
                assignments.Add("OrderDate = ?");
                parameters.Add(newDate);
            }
            if (newCustomerId != selectedCustomerId)
            {
                assignments.Add("UserID = ?");
                parameters.Add(newCustomerId);
            }
            if (assignments.Count == 0)
            {
                Ui.Info("Данные заказа не изменены.");
                return;
            }

            parameters.Add(id);
            parameters.Add("Новый");
            try
            {
                int affected = Db.Exec("UPDATE Orders SET " + string.Join(", ", assignments.ToArray()) +
                    " WHERE OrderID = ? AND OrderStatus = ?", parameters.ToArray());
                if (affected != 1)
                    throw new InvalidOperationException("Заказ не обновлён. Возможно, его статус изменился; обновите список и повторите операцию.");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось изменить данные заказа: " + ex.Message);
                return;
            }

            if (RefreshAfterMutation("Данные заказа сохранены"))
                Ui.Info("Изменены только указанные данные заказа.");
        }

        private void ChangeStatus()
        {
            int id = SelectedOrderId();
            if (id == 0) { Ui.Warn("Выберите заказ."); return; }
            string currentStatus = Convert.ToString(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderStatus"]);
            string newStatus = Convert.ToString(cbStatus.SelectedItem);
            if (string.Equals(currentStatus, "Выполнен", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(newStatus, currentStatus, StringComparison.OrdinalIgnoreCase))
            {
                Ui.Warn("Выполненный заказ нельзя вернуть в другой статус.");
                RefreshData();
                return;
            }
            if (currentStatus == "Отменён")
            {
                Ui.Warn("Отменённый заказ нельзя вернуть в активный статус.");
                RefreshData();
                return;
            }
            if (newStatus == "Отменён")
            {
                if (!Ui.Confirm("Отменить заказ №" + id + " и вернуть товары в складские партии?")) return;
                try
                {
                    Db.CancelOrder(id);
                }
                catch (Exception ex)
                {
                    Ui.Error("Не удалось отменить заказ: " + ex.Message);
                    return;
                }
                if (RefreshAfterMutation("Заказ отменён, товар возвращён в исходные партии"))
                    Ui.Info("Заказ отменён, товар возвращён в исходные партии.");
                return;
            }
            try
            {
                int affected = Db.Exec("UPDATE Orders SET OrderStatus = ? WHERE OrderID = ? AND OrderStatus = ?",
                    newStatus, id, currentStatus);
                if (affected != 1)
                    throw new InvalidOperationException("Статус заказа изменился. Обновите список и повторите операцию.");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось изменить статус: " + ex.Message);
                return;
            }
            RefreshAfterMutation("Статус заказа изменён");
        }
    }

    /// <summary>Редактор клиента, даты и товарных позиций нового или существующего заказа.</summary>
    public class OrderEditorDialog : Form
    {
        private readonly int orderId;
        private int? initialCustomerId;
        private DataTable customerOptions;
        private readonly ComboBox cbCustomer = new ComboBox();
        private readonly ComboBox cbMedicine = new ComboBox();
        private readonly NumericUpDown nudQuantity = new NumericUpDown();
        private readonly DateTimePicker dtpOrderDate = new DateTimePicker();
        private readonly DataGridView grid = new DataGridView();
        private readonly DataTable cart = new DataTable();

        /// <summary>Идентификатор выбранного клиента.</summary>
        public int CustomerId { get { return Convert.ToInt32(cbCustomer.SelectedValue); } }

        /// <summary>Дата оформления заказа.</summary>
        public DateTime OrderDate { get { return dtpOrderDate.Value; } }

        /// <summary>Создаёт редактор нового заказа либо загружает заказ с указанным идентификатором.</summary>
        public OrderEditorDialog(int orderId)
        {
            this.orderId = orderId;
            Text = orderId == 0 ? "Новый заказ" : "Редактирование заказа №" + orderId;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new System.Drawing.Size(850, 560);
            MinimumSize = new System.Drawing.Size(700, 460);
            ShowInTaskbar = false;

            cbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCustomer.Width = 220;
            cbCustomer.DisplayMember = "FullName";
            cbCustomer.ValueMember = "UserID";
            customerOptions = Db.Query("SELECT UserID, FullName FROM Users WHERE UserRole = ? ORDER BY FullName", "user");
            cbCustomer.DataSource = customerOptions;

            cbMedicine.DropDownStyle = ComboBoxStyle.DropDownList;
            cbMedicine.Width = 300;
            cbMedicine.DisplayMember = "MedicineName";
            cbMedicine.ValueMember = "MedicineID";
            cbMedicine.DataSource = Db.Query("SELECT MedicineID, MedicineName, Price FROM Medicines ORDER BY MedicineName");

            nudQuantity.Minimum = 1;
            nudQuantity.Maximum = 100000;
            nudQuantity.Value = 1;
            nudQuantity.Width = 90;

            dtpOrderDate.Format = DateTimePickerFormat.Custom;
            dtpOrderDate.CustomFormat = "dd.MM.yyyy HH:mm";
            dtpOrderDate.ShowUpDown = true;
            dtpOrderDate.Value = DateTime.Now;
            dtpOrderDate.Enabled = orderId != 0;

            cart.Columns.Add("MedicineID", typeof(int));
            cart.Columns.Add("MedicineName", typeof(string));
            cart.Columns.Add("Quantity", typeof(int));
            cart.Columns.Add("UnitPrice", typeof(decimal));
            cart.Columns.Add("LineSum", typeof(decimal));

            FlowLayoutPanel details = new FlowLayoutPanel();
            details.Dock = DockStyle.Top;
            details.AutoSize = true;
            details.Controls.Add(Ui.Lbl("Клиент:"));
            details.Controls.Add(cbCustomer);
            details.Controls.Add(Ui.Lbl("Дата:"));
            details.Controls.Add(dtpOrderDate);

            FlowLayoutPanel add = new FlowLayoutPanel();
            add.Dock = DockStyle.Top;
            add.AutoSize = true;
            add.Controls.Add(Ui.Lbl("Препарат:"));
            add.Controls.Add(cbMedicine);
            add.Controls.Add(Ui.Lbl("Кол-во:"));
            add.Controls.Add(nudQuantity);
            add.Controls.Add(Ui.Btn("Добавить в заказ", delegate { AddMedicine(); }));

            Ui.StyleGrid(grid);
            grid.DataSource = cart;
            Ui.Hide(grid, "MedicineID");
            Ui.Header(grid, "MedicineName", "Препарат");
            Ui.Header(grid, "Quantity", "Количество");
            Ui.Header(grid, "UnitPrice", "Цена, руб.");
            Ui.Header(grid, "LineSum", "Сумма, руб.");
            Ui.Format(grid, "UnitPrice", "N2");
            Ui.Format(grid, "LineSum", "N2");

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Bottom;
            buttons.AutoSize = true;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Controls.Add(Ui.Btn("Сохранить заказ", delegate { SaveOrder(); }));
            buttons.Controls.Add(Ui.Btn("Убрать выбранный препарат", delegate { RemoveMedicine(); }));
            Button cancel = Ui.Btn("Отмена", delegate { DialogResult = DialogResult.Cancel; Close(); });
            buttons.Controls.Add(cancel);

            Controls.Add(grid);
            Controls.Add(buttons);
            Controls.Add(add);
            Controls.Add(details);

            if (orderId != 0) LoadExistingOrder();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (initialCustomerId.HasValue)
                cbCustomer.SelectedValue = initialCustomerId.Value;
        }

        /// <summary>Возвращает позиции заказа как пары «идентификатор препарата — количество».</summary>
        public List<KeyValuePair<int, int>> GetLines()
        {
            List<KeyValuePair<int, int>> lines = new List<KeyValuePair<int, int>>();
            foreach (DataRow row in cart.Rows)
                lines.Add(new KeyValuePair<int, int>(Convert.ToInt32(row["MedicineID"]), Convert.ToInt32(row["Quantity"])));
            return lines;
        }

        private void LoadExistingOrder()
        {
            DataTable order = Db.Query("SELECT UserID, OrderDate FROM Orders WHERE OrderID = ?", orderId);
            if (order.Rows.Count != 1) throw new InvalidOperationException("Заказ не найден.");
            int customerId = Convert.ToInt32(order.Rows[0]["UserID"]);
            bool customerFound = false;
            foreach (DataRow customer in customerOptions.Rows)
                if (Convert.ToInt32(customer["UserID"]) == customerId) customerFound = true;
            if (!customerFound)
            {
                DataTable existingCustomer = Db.Query("SELECT UserID, FullName FROM Users WHERE UserID = ?", customerId);
                if (existingCustomer.Rows.Count != 1) throw new InvalidOperationException("Клиент заказа не найден.");
                customerOptions.ImportRow(existingCustomer.Rows[0]);
            }
            initialCustomerId = customerId;
            dtpOrderDate.Value = Convert.ToDateTime(order.Rows[0]["OrderDate"]);

            DataTable items = Db.Query(
                "SELECT i.MedicineID, m.MedicineName, i.Quantity, i.UnitPrice " +
                "FROM OrderItems AS i INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                "WHERE i.OrderID = ? ORDER BY m.MedicineName", orderId);
            foreach (DataRow item in items.Rows)
            {
                int quantity = Convert.ToInt32(item["Quantity"]);
                decimal price = Convert.ToDecimal(item["UnitPrice"]);
                cart.Rows.Add(Convert.ToInt32(item["MedicineID"]), Convert.ToString(item["MedicineName"]), quantity, price, quantity * price);
            }
        }

        private void AddMedicine()
        {
            if (cbMedicine.SelectedValue == null) { Ui.Warn("В каталоге нет препаратов."); return; }
            int medicineId = Convert.ToInt32(cbMedicine.SelectedValue);
            DataRowView selected = cbMedicine.SelectedItem as DataRowView;
            if (selected == null) { Ui.Warn("Выберите препарат."); return; }
            string name = Convert.ToString(selected["MedicineName"]);
            decimal price = Convert.ToDecimal(selected["Price"]);
            int quantity = (int)nudQuantity.Value;

            foreach (DataRow row in cart.Rows)
            {
                if (Convert.ToInt32(row["MedicineID"]) != medicineId) continue;
                int newQuantity = Convert.ToInt32(row["Quantity"]) + quantity;
                row["Quantity"] = newQuantity;
                row["LineSum"] = newQuantity * Convert.ToDecimal(row["UnitPrice"]);
                return;
            }
            cart.Rows.Add(medicineId, name, quantity, price, quantity * price);
        }

        private void RemoveMedicine()
        {
            if (grid.CurrentRow == null || grid.CurrentRow.DataBoundItem == null)
            {
                Ui.Warn("Выберите препарат в заказе.");
                return;
            }
            DataRow row = ((DataRowView)grid.CurrentRow.DataBoundItem).Row;
            cart.Rows.Remove(row);
        }

        private void SaveOrder()
        {
            if (cbCustomer.SelectedValue == null) { Ui.Warn("Выберите клиента."); return; }
            if (cart.Rows.Count == 0) { Ui.Warn("Добавьте хотя бы один препарат в заказ."); return; }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

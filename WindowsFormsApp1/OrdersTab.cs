using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: просмотр и редактирование данных заказов и статусов.</summary>
    public class OrdersTab : UserControl
    {
        private DataGridView gridOrders = new DataGridView();
        private DataGridView gridItems = new DataGridView();
        private ComboBox cbStatus = new ComboBox();
        private ComboBox cbCustomer = new ComboBox();
        private DateTimePicker dtpOrderDate = new DateTimePicker();
        private DateTime selectedOrderDate;
        private int selectedCustomerId;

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

        public void RefreshData()
        {
            int keepOrderId = SelectedOrderId();
            cbCustomer.DisplayMember = "FullName";
            cbCustomer.ValueMember = "UserID";
            cbCustomer.DataSource = Db.Query("SELECT UserID, FullName FROM Users ORDER BY FullName");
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

        private void UpdateOrderDetails()
        {
            int id = SelectedOrderId();
            if (id == 0) { Ui.Warn("Выберите заказ."); return; }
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
            try
            {
                int affected = Db.Exec("UPDATE Orders SET " + string.Join(", ", assignments.ToArray()) + " WHERE OrderID = ?",
                    parameters.ToArray());
                if (affected != 1)
                    throw new InvalidOperationException("Заказ не обновлён. Обновите список и повторите операцию.");
                RefreshData();
                Ui.Info("Изменены только указанные данные заказа.");
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось изменить данные заказа: " + ex.Message);
            }
        }

        private void ChangeStatus()
        {
            int id = SelectedOrderId();
            if (id == 0) { Ui.Warn("Выберите заказ."); return; }
            string currentStatus = Convert.ToString(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderStatus"]);
            string newStatus = Convert.ToString(cbStatus.SelectedItem);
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
                    RefreshData();
                    Ui.Info("Заказ отменён, товар возвращён в исходные партии.");
                }
                catch (Exception ex)
                {
                    Ui.Error("Не удалось отменить заказ: " + ex.Message);
                }
                return;
            }
            try
            {
                Db.Exec("UPDATE Orders SET OrderStatus = ? WHERE OrderID = ?", newStatus, id);
                RefreshData();
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось изменить статус: " + ex.Message);
            }
        }
    }
}

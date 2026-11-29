using System;
using System.Data;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: просмотр всех заказов, состав заказа, смена статуса.</summary>
    public class OrdersTab : UserControl
    {
        private DataGridView gridOrders = new DataGridView();
        private DataGridView gridItems = new DataGridView();
        private ComboBox cbStatus = new ComboBox();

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

            gridOrders.SelectionChanged += delegate { LoadItems(); };
            RefreshData();
        }

        public void RefreshData()
        {
            gridOrders.DataSource = Db.Query(
                "SELECT t.OrderID, t.OrderDate, u.FullName, u.Organization, t.OrderStatus, t.OrderTotal AS Total " +
                "FROM vOrderTotals AS t INNER JOIN Users AS u ON u.UserID = t.UserID ORDER BY t.OrderID DESC");
            Ui.Header(gridOrders, "OrderID", "№ заказа");
            Ui.Header(gridOrders, "OrderDate", "Дата");
            Ui.Header(gridOrders, "FullName", "Клиент");
            Ui.Header(gridOrders, "Organization", "Организация");
            Ui.Header(gridOrders, "OrderStatus", "Статус");
            Ui.Header(gridOrders, "Total", "Сумма, руб.");
            Ui.Format(gridOrders, "OrderDate", "dd.MM.yyyy HH:mm");
            Ui.Format(gridOrders, "Total", "N2");
            LoadItems();
        }

        private int SelectedOrderId()
        {
            if (gridOrders.CurrentRow == null || gridOrders.CurrentRow.DataBoundItem == null) return 0;
            return Convert.ToInt32(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderID"]);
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

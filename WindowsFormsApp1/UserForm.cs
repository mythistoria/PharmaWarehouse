using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Рабочее окно пользователя: каталог с фильтрами, корзина, создание заказа, история заказов.</summary>
    public class UserForm : Form
    {
        // фильтры
        private TextBox txtName;
        private ComboBox cbCategory, cbRx;
        private NumericUpDown nudMin, nudMax;
        private CheckBox chkInStock;

        private DataGridView gridCatalog, gridCart, gridOrders, gridItems;
        private NumericUpDown nudQty;
        private Label lblTotal;
        private DataTable cart;

        public UserForm()
        {
            Text = "Склад фармацевтической фирмы — " + Session.FullName;
            Font = Ui.DefaultFont;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(900, 600);

            cart = new DataTable();
            cart.Columns.Add("MedicineID", typeof(int));
            cart.Columns.Add("MedicineName", typeof(string));
            cart.Columns.Add("Price", typeof(decimal));
            cart.Columns.Add("Qty", typeof(int));
            cart.Columns.Add("LineSum", typeof(decimal), "Price * Qty");

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            root.Controls.Add(BuildTopBar(), 0, 0);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            TabPage tabCatalog = new TabPage("Каталог и оформление заказа");
            TabPage tabOrders = new TabPage("Мои заказы");
            tabs.TabPages.Add(tabCatalog);
            tabs.TabPages.Add(tabOrders);
            root.Controls.Add(tabs, 0, 1);

            BuildCatalogTab(tabCatalog);
            BuildOrdersTab(tabOrders);

            Load += delegate
            {
                try
                {
                    LoadCategories();
                    LoadCatalog();
                    LoadOrders();
                }
                catch (Exception ex)
                {
                    Ui.Error("Ошибка загрузки данных: " + ex.Message);
                }
            };
        }

        private Control BuildTopBar()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;

            Button logout = Ui.Btn("Выйти", delegate
            {
                DialogResult = DialogResult.Retry;
                Close();
            });
            logout.Dock = DockStyle.Right;
            p.Controls.Add(logout);

            Label l = new Label();
            l.Text = "Пользователь: " + Session.FullName;
            l.Dock = DockStyle.Left;
            l.AutoSize = false;
            l.Width = 600;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.Font = new Font(Ui.DefaultFont, FontStyle.Bold);
            p.Controls.Add(l);
            return p;
        }

        // ---------------- Вкладка «Каталог» ----------------

        private void BuildCatalogTab(TabPage page)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.RowCount = 5;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            page.Controls.Add(t);

            // --- панель фильтров ---
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.Dock = DockStyle.Fill;
            f.AutoSize = true;
            f.WrapContents = true;

            f.Controls.Add(Ui.Lbl("Название:"));
            txtName = new TextBox();
            txtName.Width = 160;
            txtName.Margin = new Padding(2, 5, 6, 3);
            txtName.KeyPress += TxtName_KeyPress;
            txtName.TextChanged += TxtName_TextChanged;
            f.Controls.Add(txtName);

            f.Controls.Add(Ui.Lbl("Категория:"));
            cbCategory = new ComboBox();
            cbCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCategory.Width = 200;
            cbCategory.Margin = new Padding(2, 5, 6, 3);
            f.Controls.Add(cbCategory);

            f.Controls.Add(Ui.Lbl("Цена от:"));
            nudMin = new NumericUpDown();
            nudMin.Maximum = 1000000;
            nudMin.DecimalPlaces = 2;
            nudMin.Width = 80;
            nudMin.Margin = new Padding(2, 5, 6, 3);
            f.Controls.Add(nudMin);

            f.Controls.Add(Ui.Lbl("до:"));
            nudMax = new NumericUpDown();
            nudMax.Maximum = 1000000;
            nudMax.DecimalPlaces = 2;
            nudMax.Width = 80;
            nudMax.Margin = new Padding(2, 5, 6, 3);
            f.Controls.Add(nudMax);

            f.Controls.Add(Ui.Lbl("Отпуск:"));
            cbRx = new ComboBox();
            cbRx.DropDownStyle = ComboBoxStyle.DropDownList;
            cbRx.Items.AddRange(new object[] { "Все", "Рецептурные", "Безрецептурные" });
            cbRx.SelectedIndex = 0;
            cbRx.Width = 130;
            cbRx.Margin = new Padding(2, 5, 6, 3);
            f.Controls.Add(cbRx);

            chkInStock = new CheckBox();
            chkInStock.Text = "Только в наличии";
            chkInStock.AutoSize = true;
            chkInStock.Margin = new Padding(8, 8, 6, 3);
            f.Controls.Add(chkInStock);

            f.Controls.Add(Ui.Btn("Применить", delegate { SafeLoadCatalog(); }));
            f.Controls.Add(Ui.Btn("Сбросить", delegate { ResetFilters(); }));
            t.Controls.Add(f, 0, 0);

            // --- каталог ---
            gridCatalog = new DataGridView();
            Ui.StyleGrid(gridCatalog);
            t.Controls.Add(gridCatalog, 0, 1);

            // --- добавление в корзину ---
            FlowLayoutPanel add = new FlowLayoutPanel();
            add.Dock = DockStyle.Fill;
            add.AutoSize = true;
            add.Controls.Add(Ui.Lbl("Количество:"));
            nudQty = new NumericUpDown();
            nudQty.Minimum = 1;
            nudQty.Maximum = 100000;
            nudQty.Value = 1;
            nudQty.Width = 80;
            nudQty.Margin = new Padding(2, 5, 6, 3);
            add.Controls.Add(nudQty);
            add.Controls.Add(Ui.Btn("Добавить в корзину", delegate { AddToCart(); }));
            t.Controls.Add(add, 0, 2);

            // --- корзина ---
            gridCart = new DataGridView();
            Ui.StyleGrid(gridCart);
            gridCart.DataSource = cart;
            Ui.Hide(gridCart, "MedicineID");
            Ui.Header(gridCart, "MedicineName", "Препарат в корзине");
            Ui.Header(gridCart, "Price", "Цена, руб.");
            Ui.Header(gridCart, "Qty", "Количество");
            Ui.Header(gridCart, "LineSum", "Сумма, руб.");
            Ui.Format(gridCart, "Price", "N2");
            Ui.Format(gridCart, "LineSum", "N2");
            t.Controls.Add(gridCart, 0, 3);

            // --- итог и кнопки ---
            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.AutoSize = true;
            lblTotal = new Label();
            lblTotal.AutoSize = true;
            lblTotal.Font = new Font(Ui.DefaultFont, FontStyle.Bold);
            lblTotal.Margin = new Padding(8, 9, 20, 0);
            bottom.Controls.Add(lblTotal);
            bottom.Controls.Add(Ui.Btn("Убрать из корзины", delegate { RemoveFromCart(); }));
            bottom.Controls.Add(Ui.Btn("Очистить корзину", delegate { cart.Clear(); UpdateTotal(); }));
            bottom.Controls.Add(Ui.Btn("Оформить заказ", delegate { PlaceOrder(); }));
            t.Controls.Add(bottom, 0, 4);

            UpdateTotal();
        }

        // ---- в поле поиска разрешены кириллические буквы и символы для дозировки ----

        private static bool IsCyrillic(char c)
        {
            return (c >= '\u0400' && c <= '\u052F') ||
                   (c >= '\u1C80' && c <= '\u1C8F') ||
                   (c >= '\uA640' && c <= '\uA69F');
        }

        private static bool IsAllowedSearchChar(char c)
        {
            return !char.IsLetter(c) || IsCyrillic(c);
        }

        /// <summary>Блокирует ввод букв не на кириллице с клавиатуры.</summary>
        private void TxtName_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !IsAllowedSearchChar(e.KeyChar)) e.Handled = true;
        }

        /// <summary>Удаляет буквы не на кириллице, вставленные из буфера обмена.</summary>
        private void TxtName_TextChanged(object sender, EventArgs e)
        {
            string text = txtName.Text;
            StringBuilder clean = new StringBuilder();
            foreach (char c in text)
                if (IsAllowedSearchChar(c)) clean.Append(c);
            if (clean.Length == text.Length) return;

            int removedBeforeCaret = 0;
            int caret = txtName.SelectionStart;
            for (int i = 0; i < caret && i < text.Length; i++)
                if (!IsAllowedSearchChar(text[i])) removedBeforeCaret++;
            txtName.Text = clean.ToString();
            txtName.SelectionStart = Math.Max(0, caret - removedBeforeCaret);
        }

        private void LoadCategories()
        {
            DataTable cats = Db.Query("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName");
            DataRow all = cats.NewRow();
            all["CategoryID"] = 0;
            all["CategoryName"] = "Все категории";
            cats.Rows.InsertAt(all, 0);
            cbCategory.DisplayMember = "CategoryName";
            cbCategory.ValueMember = "CategoryID";
            cbCategory.DataSource = cats;
        }

        private static string EscapeLike(string s)
        {
            return s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void SafeLoadCatalog()
        {
            try { LoadCatalog(); }
            catch (Exception ex) { Ui.Error("Ошибка при загрузке каталога: " + ex.Message); }
        }

        /// <summary>Фильтрация по нескольким параметрам. Значения передаются только параметрами запроса.</summary>
        private void LoadCatalog()
        {
            StringBuilder sql = new StringBuilder();
            sql.Append("SELECT m.MedicineID, m.MedicineName, c.CategoryName, m.Manufacturer, m.Price, m.IsPrescription, s.InStock ");
            sql.Append("FROM ((Medicines AS m INNER JOIN Categories AS c ON m.CategoryID = c.CategoryID) ");
            sql.Append("INNER JOIN vMedicineStock AS s ON s.MedicineID = m.MedicineID) WHERE 1 = 1");
            List<object> p = new List<object>();

            string name = txtName.Text.Trim();
            if (name.Length > 0)
            {
                sql.Append(" AND m.MedicineName LIKE ?");
                p.Add("%" + EscapeLike(name) + "%");
            }
            if (cbCategory.SelectedValue != null && Convert.ToInt32(cbCategory.SelectedValue) > 0)
            {
                sql.Append(" AND m.CategoryID = ?");
                p.Add(Convert.ToInt32(cbCategory.SelectedValue));
            }
            if (nudMin.Value > 0)
            {
                sql.Append(" AND m.Price >= ?");
                p.Add(nudMin.Value);
            }
            if (nudMax.Value > 0)
            {
                sql.Append(" AND m.Price <= ?");
                p.Add(nudMax.Value);
            }
            if (cbRx.SelectedIndex == 1)
            {
                sql.Append(" AND m.IsPrescription = ?");
                p.Add(true);
            }
            else if (cbRx.SelectedIndex == 2)
            {
                sql.Append(" AND m.IsPrescription = ?");
                p.Add(false);
            }
            if (chkInStock.Checked)
                sql.Append(" AND s.InStock > 0");
            sql.Append(" ORDER BY m.MedicineName");

            gridCatalog.DataSource = Db.Query(sql.ToString(), p.ToArray());
            Ui.Hide(gridCatalog, "MedicineID");
            Ui.Header(gridCatalog, "MedicineName", "Препарат");
            Ui.Header(gridCatalog, "CategoryName", "Категория");
            Ui.Header(gridCatalog, "Manufacturer", "Производитель");
            Ui.Header(gridCatalog, "Price", "Цена, руб.");
            Ui.Header(gridCatalog, "IsPrescription", "Рецептурный");
            Ui.Header(gridCatalog, "InStock", "В наличии, шт.");
            Ui.Format(gridCatalog, "Price", "N2");
        }

        private void ResetFilters()
        {
            txtName.Clear();
            cbCategory.SelectedIndex = 0;
            nudMin.Value = 0;
            nudMax.Value = 0;
            cbRx.SelectedIndex = 0;
            chkInStock.Checked = false;
            SafeLoadCatalog();
        }

        // ---------------- Корзина и заказ ----------------

        private void AddToCart()
        {
            if (gridCatalog.CurrentRow == null || gridCatalog.CurrentRow.DataBoundItem == null)
            {
                Ui.Warn("Выберите препарат в каталоге.");
                return;
            }
            DataRow row = ((DataRowView)gridCatalog.CurrentRow.DataBoundItem).Row;
            int id = Convert.ToInt32(row["MedicineID"]);
            int inStock = Convert.ToInt32(row["InStock"]);
            int qty = (int)nudQty.Value;

            DataRow existing = null;
            foreach (DataRow r in cart.Rows)
                if (Convert.ToInt32(r["MedicineID"]) == id) { existing = r; break; }

            int total = qty + (existing == null ? 0 : Convert.ToInt32(existing["Qty"]));
            if (total > inStock)
            {
                Ui.Warn("Недостаточно товара на складе. В наличии: " + inStock + " шт.");
                return;
            }

            if (existing != null) existing["Qty"] = total;
            else cart.Rows.Add(id, Convert.ToString(row["MedicineName"]), Convert.ToDecimal(row["Price"]), qty);
            UpdateTotal();
        }

        private void RemoveFromCart()
        {
            if (gridCart.CurrentRow == null || gridCart.CurrentRow.DataBoundItem == null) return;
            ((DataRowView)gridCart.CurrentRow.DataBoundItem).Row.Delete();
            cart.AcceptChanges();
            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal sum = 0;
            foreach (DataRow r in cart.Rows) sum += Convert.ToDecimal(r["LineSum"]);
            lblTotal.Text = "Итого: " + sum.ToString("N2") + " руб.";
        }

        private void PlaceOrder()
        {
            if (cart.Rows.Count == 0)
            {
                Ui.Warn("Корзина пуста.");
                return;
            }
            if (!Ui.Confirm("Оформить заказ на сумму: " + lblTotal.Text.Replace("Итого: ", "") + " ?")) return;

            List<KeyValuePair<int, int>> lines = new List<KeyValuePair<int, int>>();
            foreach (DataRow r in cart.Rows)
                lines.Add(new KeyValuePair<int, int>(Convert.ToInt32(r["MedicineID"]), Convert.ToInt32(r["Qty"])));

            try
            {
                int orderId = Db.CreateOrder(Session.UserId, lines);
                cart.Clear();
                UpdateTotal();
                Ui.Info("Заказ №" + orderId + " оформлен.");
                LoadCatalog();
                LoadOrders();
            }
            catch (Exception ex)
            {
                Ui.Error(ex.Message);
                try { LoadCatalog(); } catch { }
            }
        }

        // ---------------- Вкладка «Мои заказы» ----------------

        private void BuildOrdersTab(TabPage page)
        {
            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            page.Controls.Add(split);

            gridOrders = new DataGridView();
            Ui.StyleGrid(gridOrders);
            split.Panel1.Controls.Add(gridOrders);

            gridItems = new DataGridView();
            Ui.StyleGrid(gridItems);
            split.Panel2.Controls.Add(gridItems);

            gridOrders.SelectionChanged += delegate { LoadOrderItems(); };
        }

        private void LoadOrders()
        {
            gridOrders.DataSource = Db.Query(
                "SELECT OrderID, OrderDate, OrderStatus, OrderTotal AS Total " +
                "FROM vOrderTotals WHERE UserID = ? ORDER BY OrderID DESC",
                Session.UserId);
            Ui.Header(gridOrders, "OrderID", "№ заказа");
            Ui.Header(gridOrders, "OrderDate", "Дата");
            Ui.Header(gridOrders, "OrderStatus", "Статус");
            Ui.Header(gridOrders, "Total", "Сумма, руб.");
            Ui.Format(gridOrders, "Total", "N2");
            Ui.Format(gridOrders, "OrderDate", "dd.MM.yyyy HH:mm");
            LoadOrderItems();
        }

        private void LoadOrderItems()
        {
            if (gridOrders.CurrentRow == null || gridOrders.CurrentRow.DataBoundItem == null)
            {
                gridItems.DataSource = null;
                return;
            }
            int orderId = Convert.ToInt32(((DataRowView)gridOrders.CurrentRow.DataBoundItem).Row["OrderID"]);
            gridItems.DataSource = Db.Query(
                "SELECT m.MedicineName, i.Quantity, i.UnitPrice, i.LineSum " +
                "FROM OrderItems AS i INNER JOIN Medicines AS m ON m.MedicineID = i.MedicineID " +
                "WHERE i.OrderID = ? ORDER BY m.MedicineName", orderId);
            Ui.Header(gridItems, "MedicineName", "Препарат");
            Ui.Header(gridItems, "Quantity", "Количество");
            Ui.Header(gridItems, "UnitPrice", "Цена, руб.");
            Ui.Header(gridItems, "LineSum", "Сумма, руб.");
            Ui.Format(gridItems, "UnitPrice", "N2");
            Ui.Format(gridItems, "LineSum", "N2");
        }
    }
}

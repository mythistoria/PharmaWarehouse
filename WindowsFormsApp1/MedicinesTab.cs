using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: препараты (добавление, редактирование, удаление).</summary>
    public class MedicinesTab : CrudTab
    {
        private TextBox txtName = new TextBox();
        private ComboBox cbCategory = new ComboBox();
        private TextBox txtManufacturer = new TextBox();
        private NumericUpDown nudPrice = new NumericUpDown();
        private TextBox txtStorage = new TextBox();
        private CheckBox chkRx = new CheckBox();

        protected override string IdColumn { get { return "MedicineID"; } }

        /// <summary>Создаёт вкладку управления каталогом препаратов.</summary>
        public MedicinesTab()
        {
            txtName.MaxLength = 100;
            txtManufacturer.MaxLength = 100;
            txtStorage.MaxLength = 150;
            cbCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            nudPrice.DecimalPlaces = 2;
            nudPrice.Maximum = 10000000;
            chkRx.Text = "Рецептурный";

            Ui.AddField(fields, "Название", txtName);
            Ui.AddField(fields, "Категория", cbCategory);
            Ui.AddField(fields, "Производитель", txtManufacturer);
            Ui.AddField(fields, "Цена, руб.", nudPrice);
            Ui.AddField(fields, "Условия хранения", txtStorage);
            Ui.AddField(fields, "", chkRx);
            BuildLayout();
            ReloadCategories();
            RefreshData();
        }

        private void ReloadCategories()
        {
            DataTable cats = Db.Query("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName");
            cbCategory.DisplayMember = "CategoryName";
            cbCategory.ValueMember = "CategoryID";
            cbCategory.DataSource = cats;
        }

        protected override DataTable LoadTable()
        {
            return Db.Query(
                "SELECT m.MedicineID, m.MedicineName, m.CategoryID, c.CategoryName, m.Manufacturer, m.Price, m.StorageConditions, m.IsPrescription " +
                "FROM Medicines AS m INNER JOIN Categories AS c ON m.CategoryID = c.CategoryID ORDER BY m.MedicineName");
        }

        protected override void ConfigureGrid()
        {
            Ui.Hide(grid, "MedicineID");
            Ui.Hide(grid, "CategoryID");
            Ui.Header(grid, "MedicineName", "Препарат");
            Ui.Header(grid, "CategoryName", "Категория");
            Ui.Header(grid, "Manufacturer", "Производитель");
            Ui.Header(grid, "Price", "Цена, руб.");
            Ui.Header(grid, "StorageConditions", "Условия хранения");
            Ui.Header(grid, "IsPrescription", "Рецептурный");
            Ui.Format(grid, "Price", "N2");
        }

        protected override void FillFields(DataRow row)
        {
            txtName.Text = Convert.ToString(row["MedicineName"]);
            cbCategory.SelectedValue = Convert.ToInt32(row["CategoryID"]);
            txtManufacturer.Text = Convert.ToString(row["Manufacturer"]);
            nudPrice.Value = Convert.ToDecimal(row["Price"]);
            txtStorage.Text = Convert.ToString(row["StorageConditions"]);
            chkRx.Checked = !(row["IsPrescription"] is DBNull) && Convert.ToBoolean(row["IsPrescription"]);
        }

        protected override void ClearFields()
        {
            txtName.Clear();
            if (cbCategory.Items.Count > 0) cbCategory.SelectedIndex = 0;
            txtManufacturer.Clear();
            nudPrice.Value = 0;
            txtStorage.Clear();
            chkRx.Checked = false;
        }

        protected override string ValidateFields()
        {
            if (txtName.Text.Trim().Length == 0) return "Укажите название препарата.";
            if (cbCategory.SelectedValue == null) return "Выберите категорию.";
            if (nudPrice.Value <= 0) return "Цена должна быть больше нуля.";
            return null;
        }

        protected override void InsertRecord()
        {
            Db.Exec("INSERT INTO Medicines (MedicineName, CategoryID, Manufacturer, Price, StorageConditions, IsPrescription) VALUES (?, ?, ?, ?, ?, ?)",
                txtName.Text.Trim(), Convert.ToInt32(cbCategory.SelectedValue), Ui.NullIfEmpty(txtManufacturer.Text),
                nudPrice.Value, Ui.NullIfEmpty(txtStorage.Text), chkRx.Checked);
        }

        protected override void UpdateRecord(int id)
        {
            UpdateChangedFields("Medicines", id,
                new KeyValuePair<string, object>("MedicineName", txtName.Text.Trim()),
                new KeyValuePair<string, object>("CategoryID", Convert.ToInt32(cbCategory.SelectedValue)),
                new KeyValuePair<string, object>("Manufacturer", Ui.NullIfEmpty(txtManufacturer.Text)),
                new KeyValuePair<string, object>("Price", nudPrice.Value),
                new KeyValuePair<string, object>("StorageConditions", Ui.NullIfEmpty(txtStorage.Text)),
                new KeyValuePair<string, object>("IsPrescription", chkRx.Checked));
        }

        protected override void DeleteRecord(int id)
        {
            Db.Exec("DELETE FROM Medicines WHERE MedicineID = ?", id);
        }
    }
}

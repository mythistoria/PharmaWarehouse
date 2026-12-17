using System;
using System.Data;
using System.Windows.Forms;
using PharmaWarehouse.Application.Catalog;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: препараты (добавление, редактирование, удаление).</summary>
    public class MedicinesTab : CrudTab
    {
        private readonly ICatalogService catalogService;
        private MedicineRecord selectedMedicine;
        private TextBox txtName = new TextBox();
        private ComboBox cbCategory = new ComboBox();
        private TextBox txtManufacturer = new TextBox();
        private NumericUpDown nudPrice = new NumericUpDown();
        private TextBox txtStorage = new TextBox();
        private CheckBox chkRx = new CheckBox();

        protected override string IdColumn { get { return "MedicineID"; } }

        /// <summary>Создаёт вкладку управления каталогом препаратов.</summary>
        public MedicinesTab(ICatalogService catalogService)
        {
            if (catalogService == null) throw new ArgumentNullException("catalogService");
            this.catalogService = catalogService;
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
            RefreshData();
        }

        private void ReloadCategories()
        {
            cbCategory.DisplayMember = "CategoryName";
            cbCategory.ValueMember = "CategoryId";
            cbCategory.DataSource = catalogService.GetCategories();
        }

        public override void RefreshData()
        {
            ReloadCategories();
            base.RefreshData();
        }

        protected override DataTable LoadTable()
        {
            DataTable table = new DataTable();
            table.Columns.Add("MedicineID", typeof(int));
            table.Columns.Add("MedicineName", typeof(string));
            table.Columns.Add("CategoryID", typeof(int));
            table.Columns.Add("CategoryName", typeof(string));
            table.Columns.Add("Manufacturer", typeof(string));
            table.Columns.Add("Price", typeof(decimal));
            table.Columns.Add("StorageConditions", typeof(string));
            table.Columns.Add("IsPrescription", typeof(bool));
            foreach (MedicineRecord medicine in catalogService.GetAllMedicines())
                table.Rows.Add(medicine.MedicineId, medicine.MedicineName, medicine.CategoryId, medicine.CategoryName,
                    medicine.Manufacturer == null ? (object)DBNull.Value : medicine.Manufacturer, medicine.Price,
                    medicine.StorageConditions == null ? (object)DBNull.Value : medicine.StorageConditions, medicine.IsPrescription);
            return table;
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
            selectedMedicine = new MedicineRecord(Convert.ToInt32(row["MedicineID"]),
                Convert.ToString(row["MedicineName"]), Convert.ToInt32(row["CategoryID"]),
                Convert.ToString(row["CategoryName"]), ReadNullableString(row, "Manufacturer"),
                Convert.ToDecimal(row["Price"]), ReadNullableString(row, "StorageConditions"),
                Convert.ToBoolean(row["IsPrescription"]));
            txtName.Text = selectedMedicine.MedicineName;
            cbCategory.SelectedValue = selectedMedicine.CategoryId;
            txtManufacturer.Text = selectedMedicine.Manufacturer ?? string.Empty;
            nudPrice.Value = selectedMedicine.Price;
            txtStorage.Text = selectedMedicine.StorageConditions ?? string.Empty;
            chkRx.Checked = selectedMedicine.IsPrescription;
        }

        protected override void ClearFields()
        {
            selectedMedicine = null;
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
            catalogService.CreateMedicine(CreateDraft());
        }

        protected override void UpdateRecord(int id)
        {
            if (selectedMedicine == null || selectedMedicine.MedicineId != id)
                throw new InvalidOperationException("Не удалось определить исходные данные препарата. Выберите запись повторно.");
            catalogService.UpdateMedicine(selectedMedicine, CreateDraft());
        }

        protected override void DeleteRecord(int id)
        {
            catalogService.DeleteMedicine(id);
        }

        private MedicineDraft CreateDraft()
        {
            return new MedicineDraft(txtName.Text, Convert.ToInt32(cbCategory.SelectedValue), txtManufacturer.Text,
                nudPrice.Value, txtStorage.Text, chkRx.Checked);
        }

        private static string ReadNullableString(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? null : Convert.ToString(row[columnName]);
        }
    }
}

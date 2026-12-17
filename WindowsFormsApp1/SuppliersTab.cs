using System;
using System.Data;
using System.Windows.Forms;
using PharmaWarehouse.Application.Suppliers;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: поставщики (добавление, редактирование, удаление).</summary>
    public class SuppliersTab : CrudTab
    {
        private readonly ISupplierService supplierService;
        private SupplierRecord selectedSupplier;
        private TextBox txtName = new TextBox();
        private TextBox txtPhone = new TextBox();
        private TextBox txtEmail = new TextBox();

        protected override string IdColumn { get { return "SupplierID"; } }

        /// <summary>Создаёт вкладку управления поставщиками.</summary>
        public SuppliersTab(ISupplierService supplierService)
        {
            if (supplierService == null) throw new ArgumentNullException("supplierService");
            this.supplierService = supplierService;
            txtName.MaxLength = 100;
            txtPhone.MaxLength = 30;
            txtEmail.MaxLength = 80;
            Ui.AddField(fields, "Название", txtName);
            Ui.AddField(fields, "Телефон", txtPhone);
            Ui.AddField(fields, "E-mail", txtEmail);
            BuildLayout();
            RefreshData();
        }

        protected override DataTable LoadTable()
        {
            DataTable table = new DataTable();
            table.Columns.Add("SupplierID", typeof(int));
            table.Columns.Add("SupplierName", typeof(string));
            table.Columns.Add("Phone", typeof(string));
            table.Columns.Add("Email", typeof(string));
            foreach (SupplierRecord supplier in supplierService.GetAll())
                table.Rows.Add(supplier.SupplierId, supplier.SupplierName,
                    supplier.Phone == null ? (object)DBNull.Value : supplier.Phone,
                    supplier.Email == null ? (object)DBNull.Value : supplier.Email);
            return table;
        }

        protected override void ConfigureGrid()
        {
            Ui.Hide(grid, "SupplierID");
            Ui.Header(grid, "SupplierName", "Поставщик");
            Ui.Header(grid, "Phone", "Телефон");
            Ui.Header(grid, "Email", "E-mail");
        }

        protected override void FillFields(DataRow row)
        {
            selectedSupplier = new SupplierRecord(Convert.ToInt32(row["SupplierID"]),
                Convert.ToString(row["SupplierName"]), ReadNullableString(row, "Phone"), ReadNullableString(row, "Email"));
            txtName.Text = selectedSupplier.SupplierName;
            txtPhone.Text = selectedSupplier.Phone ?? string.Empty;
            txtEmail.Text = selectedSupplier.Email ?? string.Empty;
        }

        protected override void ClearFields()
        {
            selectedSupplier = null;
            txtName.Clear();
            txtPhone.Clear();
            txtEmail.Clear();
        }

        protected override string ValidateFields()
        {
            if (txtName.Text.Trim().Length == 0) return "Укажите название поставщика.";
            string email = txtEmail.Text.Trim();
            if (email.Length > 0 && (email.IndexOf('@') < 1 || email.IndexOf(' ') >= 0))
                return "Некорректный адрес электронной почты.";
            return null;
        }

        protected override void InsertRecord()
        {
            supplierService.CreateSupplier(txtName.Text, txtPhone.Text, txtEmail.Text);
        }

        protected override void UpdateRecord(int id)
        {
            if (selectedSupplier == null || selectedSupplier.SupplierId != id)
                throw new InvalidOperationException("Не удалось определить исходные данные поставщика. Выберите запись повторно.");
            supplierService.UpdateSupplier(selectedSupplier, txtName.Text, txtPhone.Text, txtEmail.Text);
        }

        protected override void DeleteRecord(int id)
        {
            supplierService.DeleteSupplier(id);
        }

        private static string ReadNullableString(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? null : Convert.ToString(row[columnName]);
        }
    }
}

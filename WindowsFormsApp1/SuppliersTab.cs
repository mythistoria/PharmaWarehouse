using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: поставщики (добавление, редактирование, удаление).</summary>
    public class SuppliersTab : CrudTab
    {
        private TextBox txtName = new TextBox();
        private TextBox txtPhone = new TextBox();
        private TextBox txtEmail = new TextBox();

        protected override string IdColumn { get { return "SupplierID"; } }

        /// <summary>Создаёт вкладку управления поставщиками.</summary>
        public SuppliersTab()
        {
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
            return Db.Query("SELECT SupplierID, SupplierName, Phone, Email FROM Suppliers ORDER BY SupplierName");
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
            txtName.Text = Convert.ToString(row["SupplierName"]);
            txtPhone.Text = Convert.ToString(row["Phone"]);
            txtEmail.Text = Convert.ToString(row["Email"]);
        }

        protected override void ClearFields()
        {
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
            Db.Exec("INSERT INTO Suppliers (SupplierName, Phone, Email) VALUES (?, ?, ?)",
                txtName.Text.Trim(), Ui.NullIfEmpty(txtPhone.Text), Ui.NullIfEmpty(txtEmail.Text));
        }

        protected override void UpdateRecord(int id)
        {
            UpdateChangedFields("Suppliers", id,
                new KeyValuePair<string, object>("SupplierName", txtName.Text.Trim()),
                new KeyValuePair<string, object>("Phone", Ui.NullIfEmpty(txtPhone.Text)),
                new KeyValuePair<string, object>("Email", Ui.NullIfEmpty(txtEmail.Text)));
        }

        protected override void DeleteRecord(int id)
        {
            Db.Exec("DELETE FROM Suppliers WHERE SupplierID = ?", id);
        }
    }
}

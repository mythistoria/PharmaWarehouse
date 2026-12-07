using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: партии на складе. В таблице есть вычисляемое поле «Дней до окончания срока годности».</summary>
    public class BatchesTab : CrudTab
    {
        private ComboBox cbMedicine = new ComboBox();
        private ComboBox cbSupplier = new ComboBox();
        private TextBox txtSeries = new TextBox();
        private NumericUpDown nudQty = new NumericUpDown();
        private DateTimePicker dtpReceipt = new DateTimePicker();
        private DateTimePicker dtpExpiry = new DateTimePicker();

        protected override string IdColumn { get { return "BatchID"; } }

        /// <summary>Создаёт вкладку управления складскими партиями.</summary>
        public BatchesTab()
        {
            cbMedicine.DropDownStyle = ComboBoxStyle.DropDownList;
            cbSupplier.DropDownStyle = ComboBoxStyle.DropDownList;
            txtSeries.MaxLength = 30;
            nudQty.Maximum = 1000000;
            dtpReceipt.Format = DateTimePickerFormat.Short;
            dtpExpiry.Format = DateTimePickerFormat.Short;

            Ui.AddField(fields, "Препарат", cbMedicine);
            Ui.AddField(fields, "Поставщик", cbSupplier);
            Ui.AddField(fields, "Серия", txtSeries);
            Ui.AddField(fields, "Количество", nudQty);
            Ui.AddField(fields, "Дата поступления", dtpReceipt);
            Ui.AddField(fields, "Срок годности до", dtpExpiry);
            BuildLayout();

            grid.DataBindingComplete += delegate { ColorRows(); };
            ReloadLookups();
            RefreshData();
        }

        private void ReloadLookups()
        {
            cbMedicine.DisplayMember = "MedicineName";
            cbMedicine.ValueMember = "MedicineID";
            cbMedicine.DataSource = Db.Query("SELECT MedicineID, MedicineName FROM Medicines ORDER BY MedicineName");
            cbSupplier.DisplayMember = "SupplierName";
            cbSupplier.ValueMember = "SupplierID";
            cbSupplier.DataSource = Db.Query("SELECT SupplierID, SupplierName FROM Suppliers ORDER BY SupplierName");
        }

        public override void RefreshData()
        {
            ReloadLookups();
            base.RefreshData();
        }

        protected override DataTable LoadTable()
        {
            return Db.Query(
                "SELECT b.BatchID, b.MedicineID, b.SupplierID, m.MedicineName, s.SupplierName, b.SeriesNumber, b.Quantity, " +
                "b.ReceiptDate, b.ExpiryDate, b.DaysLeft " +
                "FROM (vBatchesCalc AS b INNER JOIN Medicines AS m ON m.MedicineID = b.MedicineID) " +
                "INNER JOIN Suppliers AS s ON s.SupplierID = b.SupplierID ORDER BY b.ExpiryDate");
        }

        protected override void ConfigureGrid()
        {
            Ui.Hide(grid, "BatchID");
            Ui.Hide(grid, "MedicineID");
            Ui.Hide(grid, "SupplierID");
            Ui.Header(grid, "MedicineName", "Препарат");
            Ui.Header(grid, "SupplierName", "Поставщик");
            Ui.Header(grid, "SeriesNumber", "Серия");
            Ui.Header(grid, "Quantity", "Кол-во");
            Ui.Header(grid, "ReceiptDate", "Поступление");
            Ui.Header(grid, "ExpiryDate", "Годен до");
            Ui.Header(grid, "DaysLeft", "Дней до окончания срока");
            Ui.Format(grid, "ReceiptDate", "dd.MM.yyyy");
            Ui.Format(grid, "ExpiryDate", "dd.MM.yyyy");
        }

        /// <summary>Красным выделены просроченные партии, жёлтым — со сроком менее 30 дней.</summary>
        private void ColorRows()
        {
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.DataBoundItem == null) continue;
                object v = ((DataRowView)r.DataBoundItem).Row["DaysLeft"];
                if (v is DBNull) continue;
                int days = Convert.ToInt32(v);
                if (days < 0) r.DefaultCellStyle.BackColor = Color.FromArgb(255, 205, 205);
                else if (days < 30) r.DefaultCellStyle.BackColor = Color.FromArgb(255, 245, 190);
                else r.DefaultCellStyle.BackColor = SystemColors.Window;
            }
        }

        protected override void FillFields(DataRow row)
        {
            cbMedicine.SelectedValue = Convert.ToInt32(row["MedicineID"]);
            cbSupplier.SelectedValue = Convert.ToInt32(row["SupplierID"]);
            txtSeries.Text = Convert.ToString(row["SeriesNumber"]);
            nudQty.Value = Convert.ToDecimal(row["Quantity"]);
            dtpReceipt.Value = Convert.ToDateTime(row["ReceiptDate"]);
            dtpExpiry.Value = Convert.ToDateTime(row["ExpiryDate"]);
        }

        protected override void ClearFields()
        {
            if (cbMedicine.Items.Count > 0) cbMedicine.SelectedIndex = 0;
            if (cbSupplier.Items.Count > 0) cbSupplier.SelectedIndex = 0;
            txtSeries.Clear();
            nudQty.Value = 0;
            dtpReceipt.Value = DateTime.Today;
            dtpExpiry.Value = DateTime.Today.AddYears(2);
        }

        protected override string ValidateFields()
        {
            if (cbMedicine.SelectedValue == null) return "Выберите препарат.";
            if (cbSupplier.SelectedValue == null) return "Выберите поставщика.";
            if (txtSeries.Text.Trim().Length == 0) return "Укажите номер серии.";
            if (nudQty.Value <= 0) return "Количество должно быть больше нуля.";
            if (dtpExpiry.Value.Date <= dtpReceipt.Value.Date) return "Срок годности должен быть позже даты поступления.";
            return null;
        }

        protected override void InsertRecord()
        {
            Db.Exec("INSERT INTO Batches (MedicineID, SupplierID, SeriesNumber, Quantity, ReceiptDate, ExpiryDate) VALUES (?, ?, ?, ?, ?, ?)",
                Convert.ToInt32(cbMedicine.SelectedValue), Convert.ToInt32(cbSupplier.SelectedValue), txtSeries.Text.Trim(),
                (int)nudQty.Value, dtpReceipt.Value.Date, dtpExpiry.Value.Date);
        }

        protected override void UpdateRecord(int id)
        {
            UpdateChangedFields("Batches", id,
                new KeyValuePair<string, object>("MedicineID", Convert.ToInt32(cbMedicine.SelectedValue)),
                new KeyValuePair<string, object>("SupplierID", Convert.ToInt32(cbSupplier.SelectedValue)),
                new KeyValuePair<string, object>("SeriesNumber", txtSeries.Text.Trim()),
                new KeyValuePair<string, object>("Quantity", (int)nudQty.Value),
                new KeyValuePair<string, object>("ReceiptDate", dtpReceipt.Value.Date),
                new KeyValuePair<string, object>("ExpiryDate", dtpExpiry.Value.Date));
        }

        protected override void DeleteRecord(int id)
        {
            Db.Exec("DELETE FROM Batches WHERE BatchID = ?", id);
        }
    }
}

using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using PharmaWarehouse.Application.Inventory;

namespace WindowsFormsApp1
{
    /// <summary>Администратор: партии на складе. В таблице есть вычисляемое поле «Дней до окончания срока годности».</summary>
    public class BatchesTab : CrudTab
    {
        private readonly IBatchService batchService;
        private BatchRecord selectedBatch;
        private ComboBox cbMedicine = new ComboBox();
        private ComboBox cbSupplier = new ComboBox();
        private TextBox txtSeries = new TextBox();
        private NumericUpDown nudQty = new NumericUpDown();
        private DateTimePicker dtpReceipt = new DateTimePicker();
        private DateTimePicker dtpExpiry = new DateTimePicker();

        protected override string IdColumn { get { return "BatchID"; } }

        /// <summary>Создаёт вкладку управления складскими партиями.</summary>
        public BatchesTab(IBatchService batchService)
        {
            if (batchService == null) throw new ArgumentNullException("batchService");
            this.batchService = batchService;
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
            cbMedicine.ValueMember = "MedicineId";
            cbMedicine.DataSource = batchService.GetMedicines();
            cbSupplier.DisplayMember = "SupplierName";
            cbSupplier.ValueMember = "SupplierId";
            cbSupplier.DataSource = batchService.GetSuppliers();
        }

        public override void RefreshData()
        {
            ReloadLookups();
            base.RefreshData();
        }

        protected override DataTable LoadTable()
        {
            DataTable table = new DataTable();
            table.Columns.Add("BatchID", typeof(int));
            table.Columns.Add("MedicineID", typeof(int));
            table.Columns.Add("SupplierID", typeof(int));
            table.Columns.Add("MedicineName", typeof(string));
            table.Columns.Add("SupplierName", typeof(string));
            table.Columns.Add("SeriesNumber", typeof(string));
            table.Columns.Add("Quantity", typeof(int));
            table.Columns.Add("ReceiptDate", typeof(DateTime));
            table.Columns.Add("ExpiryDate", typeof(DateTime));
            table.Columns.Add("DaysLeft", typeof(int));
            foreach (BatchRecord batch in batchService.GetAll())
                table.Rows.Add(batch.BatchId, batch.MedicineId, batch.SupplierId, batch.MedicineName,
                    batch.SupplierName, batch.SeriesNumber, batch.Quantity, batch.ReceiptDate, batch.ExpiryDate,
                    batch.DaysLeft.HasValue ? (object)batch.DaysLeft.Value : DBNull.Value);
            return table;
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
            selectedBatch = new BatchRecord(Convert.ToInt32(row["BatchID"]), Convert.ToInt32(row["MedicineID"]),
                Convert.ToInt32(row["SupplierID"]), Convert.ToString(row["MedicineName"]),
                Convert.ToString(row["SupplierName"]), Convert.ToString(row["SeriesNumber"]),
                Convert.ToInt32(row["Quantity"]), Convert.ToDateTime(row["ReceiptDate"]),
                Convert.ToDateTime(row["ExpiryDate"]), ReadNullableInt(row, "DaysLeft"));
            cbMedicine.SelectedValue = selectedBatch.MedicineId;
            cbSupplier.SelectedValue = selectedBatch.SupplierId;
            txtSeries.Text = selectedBatch.SeriesNumber;
            nudQty.Value = Convert.ToDecimal(row["Quantity"]);
            dtpReceipt.Value = Convert.ToDateTime(row["ReceiptDate"]);
            dtpExpiry.Value = Convert.ToDateTime(row["ExpiryDate"]);
        }

        protected override void ClearFields()
        {
            selectedBatch = null;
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
            batchService.CreateBatch(CreateDraft());
        }

        protected override void UpdateRecord(int id)
        {
            if (selectedBatch == null || selectedBatch.BatchId != id)
                throw new InvalidOperationException("Не удалось определить исходные данные партии. Выберите запись повторно.");
            batchService.UpdateBatch(selectedBatch, CreateDraft());
        }

        protected override void DeleteRecord(int id)
        {
            batchService.DeleteBatch(id);
        }

        private BatchDraft CreateDraft()
        {
            return new BatchDraft(Convert.ToInt32(cbMedicine.SelectedValue), Convert.ToInt32(cbSupplier.SelectedValue),
                txtSeries.Text, (int)nudQty.Value, dtpReceipt.Value, dtpExpiry.Value);
        }

        private static int? ReadNullableInt(DataRow row, string columnName)
        {
            return row.IsNull(columnName) ? (int?)null : Convert.ToInt32(row[columnName]);
        }
    }
}

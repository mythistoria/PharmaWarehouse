using System;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Данные складской партии, включая вычисляемый остаток срока годности.</summary>
    public sealed class BatchRecord
    {
        public int BatchId { get; private set; }
        public int MedicineId { get; private set; }
        public int SupplierId { get; private set; }
        public string MedicineName { get; private set; }
        public string SupplierName { get; private set; }
        public string SeriesNumber { get; private set; }
        public int Quantity { get; private set; }
        public DateTime ReceiptDate { get; private set; }
        public DateTime ExpiryDate { get; private set; }
        public int? DaysLeft { get; private set; }

        public BatchRecord(int batchId, int medicineId, int supplierId, string medicineName, string supplierName,
            string seriesNumber, int quantity, DateTime receiptDate, DateTime expiryDate, int? daysLeft)
        {
            BatchId = batchId;
            MedicineId = medicineId;
            SupplierId = supplierId;
            MedicineName = medicineName;
            SupplierName = supplierName;
            SeriesNumber = seriesNumber;
            Quantity = quantity;
            ReceiptDate = receiptDate;
            ExpiryDate = expiryDate;
            DaysLeft = daysLeft;
        }
    }

    /// <summary>Команда создания или изменения складской партии.</summary>
    public sealed class BatchDraft
    {
        public int MedicineId { get; private set; }
        public int SupplierId { get; private set; }
        public string SeriesNumber { get; private set; }
        public int Quantity { get; private set; }
        public DateTime ReceiptDate { get; private set; }
        public DateTime ExpiryDate { get; private set; }

        public BatchDraft(int medicineId, int supplierId, string seriesNumber, int quantity,
            DateTime receiptDate, DateTime expiryDate)
        {
            MedicineId = medicineId;
            SupplierId = supplierId;
            SeriesNumber = seriesNumber;
            Quantity = quantity;
            ReceiptDate = receiptDate;
            ExpiryDate = expiryDate;
        }
    }

    /// <summary>Препарат для выбора при создании складской партии.</summary>
    public sealed class BatchMedicineOption
    {
        public int MedicineId { get; private set; }
        public string MedicineName { get; private set; }

        public BatchMedicineOption(int medicineId, string medicineName)
        {
            MedicineId = medicineId;
            MedicineName = medicineName;
        }
    }

    /// <summary>Поставщик для выбора при создании складской партии.</summary>
    public sealed class BatchSupplierOption
    {
        public int SupplierId { get; private set; }
        public string SupplierName { get; private set; }

        public BatchSupplierOption(int supplierId, string supplierName)
        {
            SupplierId = supplierId;
            SupplierName = supplierName;
        }
    }
}

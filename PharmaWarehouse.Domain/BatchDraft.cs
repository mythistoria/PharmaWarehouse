using System;

namespace PharmaWarehouse.Domain
{
    /// <summary>Проверенные данные складской партии.</summary>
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
            if (medicineId <= 0) throw new ArgumentOutOfRangeException("medicineId");
            if (supplierId <= 0) throw new ArgumentOutOfRangeException("supplierId");
            if (string.IsNullOrWhiteSpace(seriesNumber))
                throw new ArgumentException("Укажите номер серии.", "seriesNumber");
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");

            DateTime normalizedReceiptDate = receiptDate.Date;
            DateTime normalizedExpiryDate = expiryDate.Date;
            if (normalizedExpiryDate <= normalizedReceiptDate)
                throw new ArgumentException("Срок годности должен быть позже даты поступления.", "expiryDate");

            MedicineId = medicineId;
            SupplierId = supplierId;
            SeriesNumber = seriesNumber.Trim();
            Quantity = quantity;
            ReceiptDate = normalizedReceiptDate;
            ExpiryDate = normalizedExpiryDate;
        }
    }
}

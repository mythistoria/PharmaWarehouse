using System;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Партия, срок годности которой истёк или приближается.</summary>
    public sealed class ExpiringBatchAlert
    {
        public string SeriesNumber { get; private set; }
        public string MedicineName { get; private set; }
        public string SupplierName { get; private set; }
        public int Quantity { get; private set; }
        public DateTime ExpiryDate { get; private set; }
        public int? DaysLeft { get; private set; }

        public ExpiringBatchAlert(string seriesNumber, string medicineName, string supplierName,
            int quantity, DateTime expiryDate, int? daysLeft)
        {
            SeriesNumber = seriesNumber;
            MedicineName = medicineName;
            SupplierName = supplierName;
            Quantity = quantity;
            ExpiryDate = expiryDate;
            DaysLeft = daysLeft;
        }
    }

    /// <summary>Препарат, доступный остаток которого не превышает заданный порог.</summary>
    public sealed class LowStockAlert
    {
        public string MedicineName { get; private set; }
        public decimal Price { get; private set; }
        public int InStock { get; private set; }

        public LowStockAlert(string medicineName, decimal price, int inStock)
        {
            MedicineName = medicineName;
            Price = price;
            InStock = inStock;
        }
    }
}

using System;

namespace PharmaWarehouse.Domain
{
    /// <summary>Одна товарная позиция заказа.</summary>
    public sealed class OrderLine
    {
        public int MedicineId { get; private set; }
        public int Quantity { get; private set; }

        public OrderLine(int medicineId, int quantity)
        {
            if (medicineId <= 0) throw new ArgumentOutOfRangeException("medicineId");
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");

            MedicineId = medicineId;
            Quantity = quantity;
        }
    }
}

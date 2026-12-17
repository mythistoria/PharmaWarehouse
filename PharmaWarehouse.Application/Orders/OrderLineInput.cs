namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Входные данные одной позиции заказа для прикладного сценария.</summary>
    public sealed class OrderLineInput
    {
        public int MedicineId { get; private set; }
        public int Quantity { get; private set; }

        public OrderLineInput(int medicineId, int quantity)
        {
            MedicineId = medicineId;
            Quantity = quantity;
        }
    }
}

namespace PharmaWarehouse.Application.Suppliers
{
    /// <summary>Данные поставщика для отображения и безопасного обновления.</summary>
    public sealed class SupplierRecord
    {
        public int SupplierId { get; private set; }
        public string SupplierName { get; private set; }
        public string Phone { get; private set; }
        public string Email { get; private set; }

        public SupplierRecord(int supplierId, string supplierName, string phone, string email)
        {
            SupplierId = supplierId;
            SupplierName = supplierName;
            Phone = phone;
            Email = email;
        }
    }
}

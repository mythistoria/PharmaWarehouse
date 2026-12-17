using System.Collections.Generic;

namespace PharmaWarehouse.Application.Suppliers
{
    /// <summary>Порт хранения поставщиков, реализуемый инфраструктурным слоем.</summary>
    public interface ISupplierRepository
    {
        IList<SupplierRecord> GetAll();
        void Create(SupplierRecord supplier);
        void Update(SupplierRecord original, SupplierRecord updated);
        void Delete(int supplierId);
    }
}

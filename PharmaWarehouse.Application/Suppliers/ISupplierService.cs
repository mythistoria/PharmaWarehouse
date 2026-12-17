using System.Collections.Generic;

namespace PharmaWarehouse.Application.Suppliers
{
    /// <summary>Сценарии приложения для управления поставщиками.</summary>
    public interface ISupplierService
    {
        IList<SupplierRecord> GetAll();
        void CreateSupplier(string name, string phone, string email);
        void UpdateSupplier(SupplierRecord original, string name, string phone, string email);
        void DeleteSupplier(int supplierId);
    }
}

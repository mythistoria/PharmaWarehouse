using System.Collections.Generic;

namespace PharmaWarehouse.Application.Catalog
{
    /// <summary>Порт чтения категорий, поиска и управления препаратами.</summary>
    public interface ICatalogRepository
    {
        IList<CatalogCategory> GetCategories();
        IList<MedicineCatalogItem> Search(CatalogFilter filter);
        IList<MedicineRecord> GetAllMedicines();
        void CreateMedicine(MedicineDraft medicine);
        void UpdateMedicine(MedicineRecord original, MedicineDraft updated);
        void DeleteMedicine(int medicineId);
    }
}

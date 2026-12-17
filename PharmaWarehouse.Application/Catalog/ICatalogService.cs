using System.Collections.Generic;

namespace PharmaWarehouse.Application.Catalog
{
    /// <summary>Сценарии просмотра каталога и управления препаратами.</summary>
    public interface ICatalogService
    {
        IList<CatalogCategory> GetCategories();
        IList<MedicineCatalogItem> Search(CatalogFilter filter);
        IList<MedicineRecord> GetAllMedicines();
        void CreateMedicine(MedicineDraft medicine);
        void UpdateMedicine(MedicineRecord original, MedicineDraft updated);
        void DeleteMedicine(int medicineId);
    }
}

using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Catalog
{
    /// <summary>Координирует запросы пользовательского каталога.</summary>
    public sealed class CatalogService : ICatalogService
    {
        private readonly ICatalogRepository repository;

        public CatalogService(ICatalogRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public IList<CatalogCategory> GetCategories()
        {
            return repository.GetCategories();
        }

        public IList<MedicineCatalogItem> Search(CatalogFilter filter)
        {
            if (filter == null) throw new ArgumentNullException("filter");
            return repository.Search(filter);
        }

        public IList<MedicineRecord> GetAllMedicines()
        {
            return repository.GetAllMedicines();
        }

        public void CreateMedicine(MedicineDraft medicine)
        {
            repository.CreateMedicine(ValidateAndNormalize(medicine));
        }

        public void UpdateMedicine(MedicineRecord original, MedicineDraft updated)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (original.MedicineId <= 0) throw new ArgumentOutOfRangeException("original");
            MedicineDraft normalized = ValidateAndNormalize(updated);
            if (HasSameValues(original, normalized)) return;
            repository.UpdateMedicine(original, normalized);
        }

        public void DeleteMedicine(int medicineId)
        {
            if (medicineId <= 0) throw new ArgumentOutOfRangeException("medicineId");
            repository.DeleteMedicine(medicineId);
        }

        private static MedicineDraft ValidateAndNormalize(MedicineDraft medicine)
        {
            if (medicine == null) throw new ArgumentNullException("medicine");
            if (string.IsNullOrWhiteSpace(medicine.MedicineName))
                throw new ArgumentException("Укажите название препарата.", "medicine.MedicineName");
            if (medicine.CategoryId <= 0) throw new ArgumentOutOfRangeException("medicine.CategoryId");
            if (medicine.Price <= 0m || medicine.Price > 10000000m)
                throw new ArgumentOutOfRangeException("medicine.Price", "Цена должна быть больше нуля и не превышать 10 000 000 руб.");

            string name = medicine.MedicineName.Trim();
            string manufacturer = NormalizeOptional(medicine.Manufacturer);
            string storage = NormalizeOptional(medicine.StorageConditions);
            if (name.Length > 100) throw new ArgumentException("Название препарата не должно превышать 100 символов.", "medicine.MedicineName");
            if (manufacturer != null && manufacturer.Length > 100)
                throw new ArgumentException("Производитель не должен превышать 100 символов.", "medicine.Manufacturer");
            if (storage != null && storage.Length > 150)
                throw new ArgumentException("Условия хранения не должны превышать 150 символов.", "medicine.StorageConditions");

            return new MedicineDraft(name, medicine.CategoryId, manufacturer, medicine.Price, storage, medicine.IsPrescription);
        }

        private static string NormalizeOptional(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool HasSameValues(MedicineRecord original, MedicineDraft updated)
        {
            return string.Equals(original.MedicineName, updated.MedicineName, StringComparison.Ordinal) &&
                   original.CategoryId == updated.CategoryId &&
                   string.Equals(original.Manufacturer, updated.Manufacturer, StringComparison.Ordinal) &&
                   original.Price == updated.Price &&
                   string.Equals(original.StorageConditions, updated.StorageConditions, StringComparison.Ordinal) &&
                   original.IsPrescription == updated.IsPrescription;
        }
    }
}

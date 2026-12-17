namespace PharmaWarehouse.Application.Catalog
{
    /// <summary>Параметры поиска препаратов в каталоге.</summary>
    public sealed class CatalogFilter
    {
        public string Name { get; private set; }
        public int? CategoryId { get; private set; }
        public decimal? MinimumPrice { get; private set; }
        public decimal? MaximumPrice { get; private set; }
        public bool? IsPrescription { get; private set; }
        public bool InStockOnly { get; private set; }

        public CatalogFilter(string name, int? categoryId, decimal? minimumPrice, decimal? maximumPrice,
            bool? isPrescription, bool inStockOnly)
        {
            Name = name ?? string.Empty;
            CategoryId = categoryId;
            MinimumPrice = minimumPrice;
            MaximumPrice = maximumPrice;
            IsPrescription = isPrescription;
            InStockOnly = inStockOnly;
        }
    }

    /// <summary>Категория препаратов, доступная в пользовательском фильтре.</summary>
    public sealed class CatalogCategory
    {
        public int CategoryId { get; private set; }
        public string CategoryName { get; private set; }

        public CatalogCategory(int categoryId, string categoryName)
        {
            CategoryId = categoryId;
            CategoryName = categoryName;
        }
    }

    /// <summary>Отображаемые данные препарата в каталоге.</summary>
    public sealed class MedicineCatalogItem
    {
        public int MedicineId { get; private set; }
        public string MedicineName { get; private set; }
        public string CategoryName { get; private set; }
        public string Manufacturer { get; private set; }
        public decimal Price { get; private set; }
        public bool IsPrescription { get; private set; }
        public int InStock { get; private set; }

        public MedicineCatalogItem(int medicineId, string medicineName, string categoryName, string manufacturer,
            decimal price, bool isPrescription, int inStock)
        {
            MedicineId = medicineId;
            MedicineName = medicineName;
            CategoryName = categoryName;
            Manufacturer = manufacturer;
            Price = price;
            IsPrescription = isPrescription;
            InStock = inStock;
        }
    }

    /// <summary>Команда создания или изменения препарата.</summary>
    public sealed class MedicineDraft
    {
        public string MedicineName { get; private set; }
        public int CategoryId { get; private set; }
        public string Manufacturer { get; private set; }
        public decimal Price { get; private set; }
        public string StorageConditions { get; private set; }
        public bool IsPrescription { get; private set; }

        public MedicineDraft(string medicineName, int categoryId, string manufacturer, decimal price,
            string storageConditions, bool isPrescription)
        {
            MedicineName = medicineName;
            CategoryId = categoryId;
            Manufacturer = manufacturer;
            Price = price;
            StorageConditions = storageConditions;
            IsPrescription = isPrescription;
        }
    }

    /// <summary>Полные данные препарата для административного списка и конкурентного обновления.</summary>
    public sealed class MedicineRecord
    {
        public int MedicineId { get; private set; }
        public string MedicineName { get; private set; }
        public int CategoryId { get; private set; }
        public string CategoryName { get; private set; }
        public string Manufacturer { get; private set; }
        public decimal Price { get; private set; }
        public string StorageConditions { get; private set; }
        public bool IsPrescription { get; private set; }

        public MedicineRecord(int medicineId, string medicineName, int categoryId, string categoryName,
            string manufacturer, decimal price, string storageConditions, bool isPrescription)
        {
            MedicineId = medicineId;
            MedicineName = medicineName;
            CategoryId = categoryId;
            CategoryName = categoryName;
            Manufacturer = manufacturer;
            Price = price;
            StorageConditions = storageConditions;
            IsPrescription = isPrescription;
        }
    }
}

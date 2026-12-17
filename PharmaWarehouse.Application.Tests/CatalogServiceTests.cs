using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Catalog;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class CatalogServiceTests
    {
        [TestMethod]
        public void Search_RequiresFilter()
        {
            CatalogService service = new CatalogService(new CapturingCatalogRepository());

            Assert.ThrowsExactly<ArgumentNullException>(() => service.Search(null));
        }

        [TestMethod]
        public void Search_PassesFiltersToRepository()
        {
            CapturingCatalogRepository repository = new CapturingCatalogRepository();
            CatalogService service = new CatalogService(repository);
            CatalogFilter filter = new CatalogFilter("парацетамол", 4, 10m, 100m, false, true);

            service.Search(filter);

            Assert.AreSame(filter, repository.LastFilter);
        }

        [TestMethod]
        public void CreateMedicine_NormalizesOptionalFieldsBeforePersistence()
        {
            CapturingCatalogRepository repository = new CapturingCatalogRepository();
            CatalogService service = new CatalogService(repository);

            service.CreateMedicine(new MedicineDraft("  Препарат  ", 3, "  Производитель ", 125m, "  Хранить в сухом месте  ", false));

            Assert.AreEqual("Препарат", repository.CreatedMedicine.MedicineName);
            Assert.AreEqual("Производитель", repository.CreatedMedicine.Manufacturer);
            Assert.AreEqual("Хранить в сухом месте", repository.CreatedMedicine.StorageConditions);
        }

        [TestMethod]
        public void CreateMedicine_RejectsInvalidPriceBeforePersistence()
        {
            CapturingCatalogRepository repository = new CapturingCatalogRepository();
            CatalogService service = new CatalogService(repository);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                service.CreateMedicine(new MedicineDraft("Препарат", 3, null, 0m, null, false)));
            Assert.IsNull(repository.CreatedMedicine);
        }

        private sealed class CapturingCatalogRepository : ICatalogRepository
        {
            public CatalogFilter LastFilter { get; private set; }
            public MedicineDraft CreatedMedicine { get; private set; }

            public IList<CatalogCategory> GetCategories()
            {
                return new List<CatalogCategory>();
            }

            public IList<MedicineCatalogItem> Search(CatalogFilter filter)
            {
                LastFilter = filter;
                return new List<MedicineCatalogItem>();
            }

            public IList<MedicineRecord> GetAllMedicines() { return new List<MedicineRecord>(); }
            public void CreateMedicine(MedicineDraft medicine) { CreatedMedicine = medicine; }
            public void UpdateMedicine(MedicineRecord original, MedicineDraft updated) { }
            public void DeleteMedicine(int medicineId) { }
        }
    }
}

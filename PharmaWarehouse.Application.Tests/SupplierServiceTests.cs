using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Suppliers;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class SupplierServiceTests
    {
        [TestMethod]
        public void CreateSupplier_TrimsValuesAndNormalizesOptionalFields()
        {
            CapturingSupplierRepository repository = new CapturingSupplierRepository();
            SupplierService service = new SupplierService(repository);

            service.CreateSupplier("  Поставщик  ", "  +7 900 000 00 00  ", "  ");

            Assert.AreEqual("Поставщик", repository.CreatedSupplier.SupplierName);
            Assert.AreEqual("+7 900 000 00 00", repository.CreatedSupplier.Phone);
            Assert.IsNull(repository.CreatedSupplier.Email);
        }

        [TestMethod]
        public void CreateSupplier_RejectsInvalidEmailBeforePersistence()
        {
            CapturingSupplierRepository repository = new CapturingSupplierRepository();
            SupplierService service = new SupplierService(repository);

            Assert.ThrowsExactly<ArgumentException>(() => service.CreateSupplier("Поставщик", null, "invalid"));
            Assert.IsNull(repository.CreatedSupplier);
        }

        [TestMethod]
        public void UpdateSupplier_SkipsUnchangedValues()
        {
            CapturingSupplierRepository repository = new CapturingSupplierRepository();
            SupplierService service = new SupplierService(repository);
            SupplierRecord original = new SupplierRecord(5, "Поставщик", null, null);

            service.UpdateSupplier(original, "Поставщик", null, null);

            Assert.IsNull(repository.UpdatedSupplier);
        }

        private sealed class CapturingSupplierRepository : ISupplierRepository
        {
            public SupplierRecord CreatedSupplier { get; private set; }
            public SupplierRecord UpdatedSupplier { get; private set; }

            public IList<SupplierRecord> GetAll()
            {
                return new List<SupplierRecord>();
            }

            public void Create(SupplierRecord supplier)
            {
                CreatedSupplier = supplier;
            }

            public void Update(SupplierRecord original, SupplierRecord updated)
            {
                UpdatedSupplier = updated;
            }

            public void Delete(int supplierId)
            {
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Inventory;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class InventoryAlertServiceTests
    {
        [TestMethod]
        public void GetExpiringBatches_UsesInclusiveThirtyDayWindow()
        {
            CapturingInventoryAlertRepository repository = new CapturingInventoryAlertRepository();
            InventoryAlertService service = new InventoryAlertService(repository);

            service.GetExpiringBatches(new DateTime(2026, 12, 18, 15, 30, 0));

            Assert.AreEqual(new DateTime(2027, 1, 17), repository.ExpiryDateLimit);
        }

        [TestMethod]
        public void GetLowStockMedicines_RejectsNegativeThresholdBeforeQuery()
        {
            CapturingInventoryAlertRepository repository = new CapturingInventoryAlertRepository();
            InventoryAlertService service = new InventoryAlertService(repository);

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => service.GetLowStockMedicines(-1));
            Assert.IsNull(repository.LowStockThreshold);
        }

        private sealed class CapturingInventoryAlertRepository : IInventoryAlertRepository
        {
            public DateTime? ExpiryDateLimit { get; private set; }
            public int? LowStockThreshold { get; private set; }

            public IList<ExpiringBatchAlert> GetExpiringBatches(DateTime expiryDateLimit)
            {
                ExpiryDateLimit = expiryDateLimit;
                return new List<ExpiringBatchAlert>();
            }

            public IList<LowStockAlert> GetLowStockMedicines(int threshold)
            {
                LowStockThreshold = threshold;
                return new List<LowStockAlert>();
            }
        }
    }
}

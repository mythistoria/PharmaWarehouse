using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Inventory;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class BatchServiceTests
    {
        [TestMethod]
        public void CreateBatch_TrimsSeriesAndStoresDateOnly()
        {
            CapturingBatchRepository repository = new CapturingBatchRepository();
            BatchService service = new BatchService(repository);
            BatchDraft draft = new BatchDraft(2, 3, "  A-17  ", 5,
                new DateTime(2026, 12, 1, 13, 30, 0), new DateTime(2027, 12, 1, 8, 15, 0));

            service.CreateBatch(draft);

            Assert.AreEqual("A-17", repository.CreatedBatch.SeriesNumber);
            Assert.AreEqual(new DateTime(2026, 12, 1), repository.CreatedBatch.ReceiptDate);
            Assert.AreEqual(new DateTime(2027, 12, 1), repository.CreatedBatch.ExpiryDate);
        }

        [TestMethod]
        public void CreateBatch_RejectsExpiryNotAfterReceipt()
        {
            CapturingBatchRepository repository = new CapturingBatchRepository();
            BatchService service = new BatchService(repository);
            BatchDraft draft = new BatchDraft(2, 3, "A-17", 5, DateTime.Today, DateTime.Today);

            Assert.ThrowsExactly<ArgumentException>(() => service.CreateBatch(draft));
            Assert.IsNull(repository.CreatedBatch);
        }

        private sealed class CapturingBatchRepository : IBatchRepository
        {
            public BatchDraft CreatedBatch { get; private set; }

            public IList<BatchMedicineOption> GetMedicines() { return new List<BatchMedicineOption>(); }
            public IList<BatchSupplierOption> GetSuppliers() { return new List<BatchSupplierOption>(); }
            public IList<BatchRecord> GetAll() { return new List<BatchRecord>(); }
            public void Create(BatchDraft batch) { CreatedBatch = batch; }
            public void Update(BatchRecord original, BatchDraft updated) { }
            public void Delete(int batchId) { }
        }
    }
}

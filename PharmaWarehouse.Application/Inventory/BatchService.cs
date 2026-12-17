using System;
using System.Collections.Generic;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Проверяет команды складских партий и передаёт их репозиторию.</summary>
    public sealed class BatchService : IBatchService
    {
        private readonly IBatchRepository repository;

        public BatchService(IBatchRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public IList<BatchMedicineOption> GetMedicines()
        {
            return repository.GetMedicines();
        }

        public IList<BatchSupplierOption> GetSuppliers()
        {
            return repository.GetSuppliers();
        }

        public IList<BatchRecord> GetAll()
        {
            return repository.GetAll();
        }

        public void CreateBatch(BatchDraft batch)
        {
            repository.Create(ValidateAndNormalize(batch));
        }

        public void UpdateBatch(BatchRecord original, BatchDraft updated)
        {
            if (original == null) throw new ArgumentNullException("original");
            if (original.BatchId <= 0) throw new ArgumentOutOfRangeException("original");
            BatchDraft normalized = ValidateAndNormalize(updated);
            if (HasSameValues(original, normalized)) return;
            repository.Update(original, normalized);
        }

        public void DeleteBatch(int batchId)
        {
            if (batchId <= 0) throw new ArgumentOutOfRangeException("batchId");
            repository.Delete(batchId);
        }

        private static BatchDraft ValidateAndNormalize(BatchDraft batch)
        {
            if (batch == null) throw new ArgumentNullException("batch");
            PharmaWarehouse.Domain.BatchDraft domainBatch = new PharmaWarehouse.Domain.BatchDraft(
                batch.MedicineId, batch.SupplierId, batch.SeriesNumber,
                batch.Quantity, batch.ReceiptDate, batch.ExpiryDate);

            return new BatchDraft(domainBatch.MedicineId, domainBatch.SupplierId, domainBatch.SeriesNumber,
                domainBatch.Quantity, domainBatch.ReceiptDate, domainBatch.ExpiryDate);
        }

        private static bool HasSameValues(BatchRecord original, BatchDraft updated)
        {
            return original.MedicineId == updated.MedicineId &&
                   original.SupplierId == updated.SupplierId &&
                   string.Equals(original.SeriesNumber, updated.SeriesNumber, StringComparison.Ordinal) &&
                   original.Quantity == updated.Quantity &&
                   original.ReceiptDate.Date == updated.ReceiptDate &&
                   original.ExpiryDate.Date == updated.ExpiryDate;
        }
    }
}

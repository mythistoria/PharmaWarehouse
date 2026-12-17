using System;
using System.Collections.Generic;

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
            if (batch.MedicineId <= 0) throw new ArgumentOutOfRangeException("batch.MedicineId");
            if (batch.SupplierId <= 0) throw new ArgumentOutOfRangeException("batch.SupplierId");
            if (string.IsNullOrWhiteSpace(batch.SeriesNumber))
                throw new ArgumentException("Укажите номер серии.", "batch.SeriesNumber");
            if (batch.Quantity <= 0) throw new ArgumentOutOfRangeException("batch.Quantity");
            if (batch.ExpiryDate.Date <= batch.ReceiptDate.Date)
                throw new ArgumentException("Срок годности должен быть позже даты поступления.", "batch.ExpiryDate");

            return new BatchDraft(batch.MedicineId, batch.SupplierId, batch.SeriesNumber.Trim(), batch.Quantity,
                batch.ReceiptDate.Date, batch.ExpiryDate.Date);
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

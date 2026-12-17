using System.Collections.Generic;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Порт чтения и управления складскими партиями.</summary>
    public interface IBatchRepository
    {
        IList<BatchMedicineOption> GetMedicines();
        IList<BatchSupplierOption> GetSuppliers();
        IList<BatchRecord> GetAll();
        void Create(BatchDraft batch);
        void Update(BatchRecord original, BatchDraft updated);
        void Delete(int batchId);
    }
}

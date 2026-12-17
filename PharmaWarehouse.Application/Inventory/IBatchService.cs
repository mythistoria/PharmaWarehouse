using System.Collections.Generic;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Сценарии приложения для складских партий.</summary>
    public interface IBatchService
    {
        IList<BatchMedicineOption> GetMedicines();
        IList<BatchSupplierOption> GetSuppliers();
        IList<BatchRecord> GetAll();
        void CreateBatch(BatchDraft batch);
        void UpdateBatch(BatchRecord original, BatchDraft updated);
        void DeleteBatch(int batchId);
    }
}

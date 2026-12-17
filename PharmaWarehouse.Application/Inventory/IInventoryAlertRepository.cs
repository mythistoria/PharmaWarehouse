using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Порт чтения складских предупреждений.</summary>
    public interface IInventoryAlertRepository
    {
        IList<ExpiringBatchAlert> GetExpiringBatches(DateTime expiryDateLimit);
        IList<LowStockAlert> GetLowStockMedicines(int threshold);
    }
}

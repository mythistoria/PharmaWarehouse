using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Сценарии получения предупреждений о сроках годности и низком остатке.</summary>
    public interface IInventoryAlertService
    {
        IList<ExpiringBatchAlert> GetExpiringBatches(DateTime asOfDate);
        IList<LowStockAlert> GetLowStockMedicines(int threshold);
    }
}

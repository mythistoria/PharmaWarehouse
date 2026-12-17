using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Inventory
{
    /// <summary>Определяет порог истечения срока и проверяет параметры складских предупреждений.</summary>
    public sealed class InventoryAlertService : IInventoryAlertService
    {
        private readonly IInventoryAlertRepository repository;

        public InventoryAlertService(IInventoryAlertRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public IList<ExpiringBatchAlert> GetExpiringBatches(DateTime asOfDate)
        {
            DateTime date = asOfDate.Date;
            if (date > DateTime.MaxValue.Date.AddDays(-30))
                throw new ArgumentOutOfRangeException("asOfDate");
            return repository.GetExpiringBatches(date.AddDays(30));
        }

        public IList<LowStockAlert> GetLowStockMedicines(int threshold)
        {
            if (threshold < 0) throw new ArgumentOutOfRangeException("threshold");
            return repository.GetLowStockMedicines(threshold);
        }
    }
}

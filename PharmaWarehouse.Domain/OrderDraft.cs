using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PharmaWarehouse.Domain
{
    /// <summary>Проверенный набор данных, необходимых для оформления или изменения заказа.</summary>
    public sealed class OrderDraft
    {
        public int CustomerId { get; private set; }
        public IList<OrderLine> Lines { get; private set; }

        public OrderDraft(int customerId, IEnumerable<OrderLine> lines)
        {
            if (customerId <= 0) throw new ArgumentOutOfRangeException("customerId");
            if (lines == null) throw new ArgumentNullException("lines");

            List<OrderLine> validatedLines = new List<OrderLine>();
            HashSet<int> medicineIds = new HashSet<int>();
            foreach (OrderLine line in lines)
            {
                if (line == null) throw new ArgumentException("Позиция заказа не может быть пустой.", "lines");
                if (!medicineIds.Add(line.MedicineId))
                    throw new ArgumentException("Каждый препарат должен встречаться в заказе только один раз.", "lines");
                validatedLines.Add(line);
            }
            if (validatedLines.Count == 0)
                throw new ArgumentException("Добавьте хотя бы один препарат в заказ.", "lines");

            CustomerId = customerId;
            Lines = new ReadOnlyCollection<OrderLine>(validatedLines);
        }
    }
}

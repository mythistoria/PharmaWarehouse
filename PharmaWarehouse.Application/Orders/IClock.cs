using System;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Источник текущего времени для прикладных сценариев.</summary>
    public interface IClock
    {
        DateTime Now { get; }
    }
}

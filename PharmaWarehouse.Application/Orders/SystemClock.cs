using System;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Системная реализация часов.</summary>
    public sealed class SystemClock : IClock
    {
        public DateTime Now { get { return DateTime.Now; } }
    }
}

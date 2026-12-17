namespace PharmaWarehouse.Domain
{
    /// <summary>Состояние заказа в предметной области.</summary>
    public enum OrderStatus
    {
        New,
        Completed,
        Cancelled
    }

    /// <summary>Правила допустимых переходов между состояниями заказа.</summary>
    public static class OrderStatusRules
    {
        public static bool CanTransition(OrderStatus current, OrderStatus next)
        {
            return current == OrderStatus.New &&
                (next == OrderStatus.Completed || next == OrderStatus.Cancelled);
        }
    }
}

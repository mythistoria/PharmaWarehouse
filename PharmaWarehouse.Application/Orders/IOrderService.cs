using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Сценарии приложения для управления заказами.</summary>
    public interface IOrderService
    {
        IList<OrderCustomerOption> GetCustomers();
        IList<OrderMedicineOption> GetMedicines();
        IList<OrderSummary> GetOrders(int? customerId);
        IList<OrderItemView> GetOrderItems(int orderId);
        OrderEditorData GetOrderForEdit(int orderId);
        int CreateOrder(int customerId, IList<OrderLineInput> lines);
        void UpdateOrder(int orderId, int customerId, DateTime orderDate, IList<OrderLineInput> lines);
        void UpdateOrderDetails(int orderId, int customerId, DateTime orderDate);
        void ChangeStatus(int orderId, OrderStatusChoice currentStatus, OrderStatusChoice newStatus);
        void CancelOrder(int orderId);
    }
}

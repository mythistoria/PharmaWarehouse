using System;
using System.Collections.Generic;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Порт хранения заказов, реализуемый инфраструктурным слоем.</summary>
    public interface IOrderRepository
    {
        IList<OrderCustomerOption> GetCustomers();
        IList<OrderMedicineOption> GetMedicines();
        IList<OrderSummary> GetOrders(int? customerId);
        IList<OrderItemView> GetOrderItems(int orderId);
        OrderEditorData GetOrderForEdit(int orderId);
        int Create(OrderDraft order, DateTime orderDate);
        void Update(int orderId, OrderDraft order, DateTime orderDate);
        void UpdateDetails(int orderId, int customerId, DateTime orderDate);
        void ChangeStatus(int orderId, OrderStatus currentStatus, OrderStatus newStatus);
        void Cancel(int orderId);
    }
}

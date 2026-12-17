using System;
using System.Collections.Generic;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Проверяет команды и координирует прикладные сценарии заказов.</summary>
    public sealed class OrderService : IOrderService
    {
        private readonly IOrderRepository repository;
        private readonly IClock clock;

        public OrderService(IOrderRepository repository, IClock clock)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            if (clock == null) throw new ArgumentNullException("clock");
            this.repository = repository;
            this.clock = clock;
        }

        public IList<OrderCustomerOption> GetCustomers()
        {
            return repository.GetCustomers();
        }

        public IList<OrderMedicineOption> GetMedicines()
        {
            return repository.GetMedicines();
        }

        public IList<OrderSummary> GetOrders(int? customerId)
        {
            if (customerId.HasValue && customerId.Value <= 0)
                throw new ArgumentOutOfRangeException("customerId");
            return repository.GetOrders(customerId);
        }

        public IList<OrderItemView> GetOrderItems(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            return repository.GetOrderItems(orderId);
        }

        public OrderEditorData GetOrderForEdit(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            return repository.GetOrderForEdit(orderId);
        }

        public int CreateOrder(int customerId, IList<OrderLineInput> lines)
        {
            OrderDraft draft = CreateDraft(customerId, lines);
            return repository.Create(draft, clock.Now);
        }

        public void UpdateOrder(int orderId, int customerId, DateTime orderDate, IList<OrderLineInput> lines)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            repository.Update(orderId, CreateDraft(customerId, lines), orderDate);
        }

        public void UpdateOrderDetails(int orderId, int customerId, DateTime orderDate)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            if (customerId <= 0) throw new ArgumentOutOfRangeException("customerId");
            repository.UpdateDetails(orderId, customerId, orderDate);
        }

        public void ChangeStatus(int orderId, OrderStatusChoice currentStatus, OrderStatusChoice newStatus)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            OrderStatus current = ToDomainStatus(currentStatus);
            OrderStatus next = ToDomainStatus(newStatus);
            if (current == next) return;
            if (!OrderStatusRules.CanTransition(current, next))
                throw new InvalidOperationException("Недопустимый переход статуса заказа.");

            if (next == OrderStatus.Cancelled)
                repository.Cancel(orderId);
            else
                repository.ChangeStatus(orderId, current, next);
        }

        public void CancelOrder(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException("orderId");
            repository.Cancel(orderId);
        }

        private static OrderStatus ToDomainStatus(OrderStatusChoice status)
        {
            switch (status)
            {
                case OrderStatusChoice.New: return OrderStatus.New;
                case OrderStatusChoice.Completed: return OrderStatus.Completed;
                case OrderStatusChoice.Cancelled: return OrderStatus.Cancelled;
                default: throw new ArgumentOutOfRangeException("status");
            }
        }

        private static OrderDraft CreateDraft(int customerId, IList<OrderLineInput> lines)
        {
            if (lines == null) throw new ArgumentNullException("lines");
            List<OrderLine> domainLines = new List<OrderLine>();
            foreach (OrderLineInput line in lines)
            {
                if (line == null) throw new ArgumentException("Позиция заказа не может быть пустой.", "lines");
                domainLines.Add(new OrderLine(line.MedicineId, line.Quantity));
            }
            return new OrderDraft(customerId, domainLines);
        }
    }
}

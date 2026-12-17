using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Orders;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class OrderServiceTests
    {
        [TestMethod]
        public void CreateOrder_UsesCurrentTimeAndValidatedLines()
        {
            DateTime now = new DateTime(2026, 12, 17, 12, 30, 0);
            CapturingOrderRepository repository = new CapturingOrderRepository();
            OrderService service = new OrderService(repository, new FixedClock(now));
            List<OrderLineInput> lines = new List<OrderLineInput>
            {
                new OrderLineInput(12, 3),
                new OrderLineInput(18, 2)
            };

            int orderId = service.CreateOrder(7, lines);

            Assert.AreEqual(42, orderId);
            Assert.AreEqual(now, repository.LastOrderDate);
            Assert.AreEqual(7, repository.LastDraft.CustomerId);
            Assert.AreEqual(2, repository.LastDraft.Lines.Count);
            Assert.AreEqual(12, repository.LastDraft.Lines[0].MedicineId);
            Assert.AreEqual(3, repository.LastDraft.Lines[0].Quantity);
        }

        [TestMethod]
        public void CreateOrder_RejectsDuplicateMedicineBeforePersistence()
        {
            CapturingOrderRepository repository = new CapturingOrderRepository();
            OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));
            List<OrderLineInput> lines = new List<OrderLineInput>
            {
                new OrderLineInput(12, 1),
                new OrderLineInput(12, 2)
            };

            Assert.ThrowsExactly<ArgumentException>(() => service.CreateOrder(7, lines));
            Assert.IsNull(repository.LastDraft);
        }

        [TestMethod]
        public void UpdateOrder_PassesAnArbitraryDateToRepository()
        {
            DateTime futureDate = new DateTime(2035, 6, 10, 9, 15, 0);
            CapturingOrderRepository repository = new CapturingOrderRepository();
            OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));

            service.UpdateOrder(42, 7, futureDate, new List<OrderLineInput> { new OrderLineInput(12, 1) });

            Assert.AreEqual(futureDate, repository.LastOrderDate);
        }

        [TestMethod]
        public void ChangeStatus_CancelsOnlyThroughInventoryRestoringRepositoryOperation()
        {
            CapturingOrderRepository repository = new CapturingOrderRepository();
            OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));

            service.ChangeStatus(42, OrderStatusChoice.New, OrderStatusChoice.Cancelled);

            Assert.AreEqual(42, repository.CancelledOrderId);
            Assert.AreEqual(0, repository.StatusChangeCount);
        }

        [TestMethod]
        public void ChangeStatus_RejectsInvalidTransition()
        {
            CapturingOrderRepository repository = new CapturingOrderRepository();
            OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));

            Assert.ThrowsExactly<InvalidOperationException>(
                () => service.ChangeStatus(42, OrderStatusChoice.Completed, OrderStatusChoice.New));
            Assert.AreEqual(0, repository.StatusChangeCount);
            Assert.AreEqual(0, repository.CancelledOrderId);
        }

        [TestMethod]
        public void OrderDraft_RejectsEmptyLinesAndDuplicateMedicine()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new OrderDraft(7, new List<OrderLine>()));
            Assert.ThrowsExactly<ArgumentException>(() => new OrderDraft(7, new List<OrderLine>
            {
                new OrderLine(12, 1),
                new OrderLine(12, 4)
            }));
        }

        private sealed class FixedClock : IClock
        {
            public DateTime Now { get; private set; }

            public FixedClock(DateTime now)
            {
                Now = now;
            }
        }

        private sealed class CapturingOrderRepository : IOrderRepository
        {
            public OrderDraft LastDraft { get; private set; }
            public DateTime LastOrderDate { get; private set; }
            public int CancelledOrderId { get; private set; }
            public int StatusChangeCount { get; private set; }

            public IList<OrderCustomerOption> GetCustomers()
            {
                return new List<OrderCustomerOption>();
            }

            public IList<OrderMedicineOption> GetMedicines()
            {
                return new List<OrderMedicineOption>();
            }

            public IList<OrderSummary> GetOrders(int? customerId)
            {
                return new List<OrderSummary>();
            }

            public IList<OrderItemView> GetOrderItems(int orderId)
            {
                return new List<OrderItemView>();
            }

            public OrderEditorData GetOrderForEdit(int orderId)
            {
                return null;
            }

            public int Create(OrderDraft order, DateTime orderDate)
            {
                LastDraft = order;
                LastOrderDate = orderDate;
                return 42;
            }

            public void Update(int orderId, OrderDraft order, DateTime orderDate)
            {
                LastDraft = order;
                LastOrderDate = orderDate;
            }

            public void UpdateDetails(int orderId, int customerId, DateTime orderDate)
            {
                LastOrderDate = orderDate;
            }

            public void ChangeStatus(int orderId, OrderStatus currentStatus, OrderStatus newStatus)
            {
                StatusChangeCount++;
            }

            public void Cancel(int orderId)
            {
                CancelledOrderId = orderId;
            }
        }
    }
}

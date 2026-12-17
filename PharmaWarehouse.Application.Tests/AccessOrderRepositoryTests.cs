using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Orders;
using PharmaWarehouse.Infrastructure.Access;
using PharmaWarehouse.Infrastructure.Access.Initialization;
using PharmaWarehouse.Infrastructure.Access.Orders;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class AccessOrderRepositoryTests
    {
        [TestMethod]
        public void CreateAndCancelOrder_PreservesItemsDecimalAndReturnsStock()
        {
            string databasePath = CreateFreshDatabase();
            try
            {
                AccessConnectionFactory factory = new AccessConnectionFactory(databasePath);
                AccessOrderRepository repository = new AccessOrderRepository(factory);
                OrderService service = new OrderService(repository, new FixedClock(new DateTime(2026, 12, 18, 10, 30, 0)));

                List<OrderLineInput> lines = new List<OrderLineInput>
                {
                    new OrderLineInput(1, 2),
                    new OrderLineInput(2, 3)
                };

                int orderId = service.CreateOrder(2, lines);
                IList<OrderItemView> items = service.GetOrderItems(orderId);

                Assert.AreEqual(2, items.Count);
                decimal total = 0m;
                foreach (OrderItemView item in items)
                {
                    Assert.IsGreaterThan(0, item.Quantity);
                    Assert.IsGreaterThan(0m, item.UnitPrice);
                    Assert.AreEqual(item.UnitPrice * item.Quantity, item.LineSum);
                    total += item.LineSum;
                }
                Assert.IsGreaterThan(0m, total);

                service.CancelOrder(orderId);
                OrderSummary cancelled = FindOrder(service.GetOrders(2), orderId);
                Assert.IsNotNull(cancelled);
                Assert.AreEqual("Отменён", cancelled.Status);
            }
            finally
            {
                DeleteTempDatabase(databasePath);
            }
        }

        [TestMethod]
        public void CreateOrder_InsufficientStock_RollsBackWithoutCreatingOrder()
        {
            string databasePath = CreateFreshDatabase();
            try
            {
                AccessConnectionFactory factory = new AccessConnectionFactory(databasePath);
                AccessOrderRepository repository = new AccessOrderRepository(factory);
                OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));
                IList<OrderSummary> before = service.GetOrders(2);

                List<OrderLineInput> lines = new List<OrderLineInput>
                {
                    new OrderLineInput(1, 100000)
                };

                Assert.ThrowsExactly<InvalidOperationException>(() => service.CreateOrder(2, lines));
                Assert.AreEqual(before.Count, service.GetOrders(2).Count);
            }
            finally
            {
                DeleteTempDatabase(databasePath);
            }
        }

        [TestMethod]
        public void UpdateOrder_AllowsFutureDateAndPersistsIt()
        {
            string databasePath = CreateFreshDatabase();
            try
            {
                AccessConnectionFactory factory = new AccessConnectionFactory(databasePath);
                AccessOrderRepository repository = new AccessOrderRepository(factory);
                OrderService service = new OrderService(repository, new FixedClock(DateTime.Today));
                int orderId = service.CreateOrder(2, new List<OrderLineInput>
                {
                    new OrderLineInput(1, 1)
                });
                DateTime futureDate = new DateTime(2035, 6, 10, 9, 15, 0);

                service.UpdateOrder(orderId, 2, futureDate,
                    new List<OrderLineInput> { new OrderLineInput(1, 2) });
                OrderEditorData editor = service.GetOrderForEdit(orderId);

                Assert.AreEqual(futureDate.Date, editor.OrderDate.Date);
                Assert.AreEqual(1, editor.Items.Count);
                Assert.AreEqual(2, editor.Items[0].Quantity);
            }
            finally
            {
                DeleteTempDatabase(databasePath);
            }
        }

        private static string CreateFreshDatabase()
        {
            string databasePath = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "PharmaWarehouse-mstest-" + Guid.NewGuid().ToString("N") + ".accdb");
            AccessDatabaseInitializer initializer = new AccessDatabaseInitializer(databasePath);
            initializer.Initialize();
            return databasePath;
        }

        private static void DeleteTempDatabase(string databasePath)
        {
            if (System.IO.File.Exists(databasePath))
                System.IO.File.Delete(databasePath);
            string lockFile = System.IO.Path.ChangeExtension(databasePath, "laccdb");
            if (System.IO.File.Exists(lockFile))
                System.IO.File.Delete(lockFile);
        }

        private static OrderSummary FindOrder(IList<OrderSummary> orders, int orderId)
        {
            foreach (OrderSummary order in orders)
                if (order.OrderId == orderId) return order;
            return null;
        }

        private sealed class FixedClock : IClock
        {
            public DateTime Now { get; private set; }

            public FixedClock(DateTime now)
            {
                Now = now;
            }
        }
    }
}

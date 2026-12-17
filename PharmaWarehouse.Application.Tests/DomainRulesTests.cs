using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Domain;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class DomainRulesTests
    {
        [TestMethod]
        public void OrderLine_PositiveValuesAreAccepted()
        {
            OrderLine line = new OrderLine(12, 3);

            Assert.AreEqual(12, line.MedicineId);
            Assert.AreEqual(3, line.Quantity);
        }

        [TestMethod]
        public void OrderLine_RejectsNonPositiveValues()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new OrderLine(0, 1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new OrderLine(12, 0));
        }

        [TestMethod]
        public void OrderDraft_RejectsEmptyAndDuplicateLines()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new OrderDraft(7, new List<OrderLine>()));
            Assert.ThrowsExactly<ArgumentException>(() => new OrderDraft(7, new List<OrderLine>
            {
                new OrderLine(12, 1),
                new OrderLine(12, 2)
            }));
        }

        [TestMethod]
        public void OrderStatusRules_AllowOnlyValidTransitions()
        {
            Assert.IsTrue(OrderStatusRules.CanTransition(OrderStatus.New, OrderStatus.Completed));
            Assert.IsTrue(OrderStatusRules.CanTransition(OrderStatus.New, OrderStatus.Cancelled));
            Assert.IsFalse(OrderStatusRules.CanTransition(OrderStatus.Completed, OrderStatus.New));
            Assert.IsFalse(OrderStatusRules.CanTransition(OrderStatus.Cancelled, OrderStatus.Completed));
        }

        [TestMethod]
        public void BatchDraft_NormalizesSeriesAndDates()
        {
            BatchDraft batch = new BatchDraft(2, 3, "  A-17  ", 5,
                new DateTime(2026, 12, 1, 13, 30, 0),
                new DateTime(2027, 12, 1, 8, 15, 0));

            Assert.AreEqual("A-17", batch.SeriesNumber);
            Assert.AreEqual(new DateTime(2026, 12, 1), batch.ReceiptDate);
            Assert.AreEqual(new DateTime(2027, 12, 1), batch.ExpiryDate);
        }

        [TestMethod]
        public void BatchDraft_RejectsInvalidBatchValues()
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                new BatchDraft(0, 3, "A-17", 5, DateTime.Today, DateTime.Today.AddDays(1)));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                new BatchDraft(2, 3, "A-17", 0, DateTime.Today, DateTime.Today.AddDays(1)));
            Assert.ThrowsExactly<ArgumentException>(() =>
                new BatchDraft(2, 3, "A-17", 5, DateTime.Today, DateTime.Today));
        }
    }
}

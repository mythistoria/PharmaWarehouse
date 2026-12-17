using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Orders
{
    /// <summary>Клиент, доступный при оформлении заказа.</summary>
    public sealed class OrderCustomerOption
    {
        public int CustomerId { get; private set; }
        public string FullName { get; private set; }

        public OrderCustomerOption(int customerId, string fullName)
        {
            CustomerId = customerId;
            FullName = fullName;
        }
    }

    /// <summary>Препарат, доступный для выбора в заказе.</summary>
    public sealed class OrderMedicineOption
    {
        public int MedicineId { get; private set; }
        public string MedicineName { get; private set; }
        public decimal Price { get; private set; }

        public OrderMedicineOption(int medicineId, string medicineName, decimal price)
        {
            MedicineId = medicineId;
            MedicineName = medicineName;
            Price = price;
        }
    }

    /// <summary>Сводные данные заказа для списка в интерфейсе.</summary>
    public sealed class OrderSummary
    {
        public int OrderId { get; private set; }
        public int CustomerId { get; private set; }
        public DateTime OrderDate { get; private set; }
        public string CustomerName { get; private set; }
        public string Organization { get; private set; }
        public string Status { get; private set; }
        public decimal Total { get; private set; }

        public OrderSummary(int orderId, int customerId, DateTime orderDate, string customerName,
            string organization, string status, decimal total)
        {
            OrderId = orderId;
            CustomerId = customerId;
            OrderDate = orderDate;
            CustomerName = customerName;
            Organization = organization;
            Status = status;
            Total = total;
        }
    }

    /// <summary>Строка заказа для просмотра или редактирования.</summary>
    public sealed class OrderItemView
    {
        public int MedicineId { get; private set; }
        public string MedicineName { get; private set; }
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal LineSum { get; private set; }

        public OrderItemView(int medicineId, string medicineName, int quantity, decimal unitPrice, decimal lineSum)
        {
            MedicineId = medicineId;
            MedicineName = medicineName;
            Quantity = quantity;
            UnitPrice = unitPrice;
            LineSum = lineSum;
        }
    }

    /// <summary>Данные заказа и его строк для формы редактирования.</summary>
    public sealed class OrderEditorData
    {
        public int CustomerId { get; private set; }
        public DateTime OrderDate { get; private set; }
        public string CustomerName { get; private set; }
        public IList<OrderItemView> Items { get; private set; }

        public OrderEditorData(int customerId, DateTime orderDate, string customerName, IList<OrderItemView> items)
        {
            CustomerId = customerId;
            OrderDate = orderDate;
            CustomerName = customerName;
            Items = items;
        }
    }
}

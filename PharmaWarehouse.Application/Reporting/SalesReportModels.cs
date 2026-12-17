using System;
using System.Collections.Generic;

namespace PharmaWarehouse.Application.Reporting
{
    /// <summary>Продажи одного препарата за выбранный период.</summary>
    public sealed class MedicineSalesLine
    {
        public string MedicineName { get; private set; }
        public int UnitsSold { get; private set; }
        public decimal Revenue { get; private set; }

        public MedicineSalesLine(string medicineName, int unitsSold, decimal revenue)
        {
            MedicineName = medicineName;
            UnitsSold = unitsSold;
            Revenue = revenue;
        }
    }

    /// <summary>Итоги отчёта о продажах за включительный диапазон дат.</summary>
    public sealed class SalesReportResult
    {
        public int OrderCount { get; private set; }
        public decimal TotalRevenue { get; private set; }
        public IList<MedicineSalesLine> MedicineLines { get; private set; }

        public SalesReportResult(int orderCount, decimal totalRevenue, IList<MedicineSalesLine> medicineLines)
        {
            OrderCount = orderCount;
            TotalRevenue = totalRevenue;
            MedicineLines = medicineLines;
        }
    }

    /// <summary>Выручка по одному препарату.</summary>
    public sealed class MedicineRevenuePoint
    {
        public string MedicineName { get; private set; }
        public decimal Revenue { get; private set; }

        public MedicineRevenuePoint(string medicineName, decimal revenue)
        {
            MedicineName = medicineName;
            Revenue = revenue;
        }
    }

    /// <summary>Выручка за календарный месяц.</summary>
    public sealed class MonthlyRevenuePoint
    {
        public DateTime Month { get; private set; }
        public decimal Revenue { get; private set; }

        public MonthlyRevenuePoint(DateTime month, decimal revenue)
        {
            Month = month;
            Revenue = revenue;
        }
    }

    /// <summary>Данные двух диаграмм и общая выручка за выбранный период.</summary>
    public sealed class SalesAnalyticsResult
    {
        public IList<MedicineRevenuePoint> TopMedicines { get; private set; }
        public IList<MonthlyRevenuePoint> MonthlyRevenue { get; private set; }
        public decimal TotalRevenue { get; private set; }

        public SalesAnalyticsResult(IList<MedicineRevenuePoint> topMedicines,
            IList<MonthlyRevenuePoint> monthlyRevenue, decimal totalRevenue)
        {
            TopMedicines = topMedicines;
            MonthlyRevenue = monthlyRevenue;
            TotalRevenue = totalRevenue;
        }
    }
}

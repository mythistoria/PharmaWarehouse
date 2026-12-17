using System;

namespace PharmaWarehouse.Application.Reporting
{
    /// <summary>Порт запросов отчёта и аналитики продаж.</summary>
    public interface ISalesReportingRepository
    {
        SalesReportResult GetReport(DateTime fromInclusive, DateTime toExclusive);
        SalesAnalyticsResult GetAnalytics(DateTime fromInclusive, DateTime toExclusive);
    }
}

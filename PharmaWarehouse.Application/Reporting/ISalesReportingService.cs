using System;

namespace PharmaWarehouse.Application.Reporting
{
    /// <summary>Сценарии подготовки отчёта и аналитики продаж.</summary>
    public interface ISalesReportingService
    {
        SalesReportResult GetReport(DateTime fromInclusive, DateTime throughInclusive);
        SalesAnalyticsResult GetAnalytics(DateTime fromInclusive, DateTime throughInclusive);
    }
}

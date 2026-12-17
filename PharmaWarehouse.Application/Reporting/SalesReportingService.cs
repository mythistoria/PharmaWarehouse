using System;

namespace PharmaWarehouse.Application.Reporting
{
    /// <summary>Проверяет диапазон дат и делегирует запросы отчётности репозиторию.</summary>
    public sealed class SalesReportingService : ISalesReportingService
    {
        private readonly ISalesReportingRepository repository;

        public SalesReportingService(ISalesReportingRepository repository)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            this.repository = repository;
        }

        public SalesReportResult GetReport(DateTime fromInclusive, DateTime throughInclusive)
        {
            DateTime from = NormalizeStart(fromInclusive, throughInclusive);
            return repository.GetReport(from, GetExclusiveEnd(throughInclusive));
        }

        public SalesAnalyticsResult GetAnalytics(DateTime fromInclusive, DateTime throughInclusive)
        {
            DateTime from = NormalizeStart(fromInclusive, throughInclusive);
            return repository.GetAnalytics(from, GetExclusiveEnd(throughInclusive));
        }

        private static DateTime NormalizeStart(DateTime fromInclusive, DateTime throughInclusive)
        {
            DateTime from = fromInclusive.Date;
            if (from > throughInclusive.Date)
                throw new ArgumentException("Начальная дата не может быть позже конечной.", "fromInclusive");
            return from;
        }

        private static DateTime GetExclusiveEnd(DateTime throughInclusive)
        {
            DateTime endDate = throughInclusive.Date;
            if (endDate == DateTime.MaxValue.Date)
                throw new ArgumentOutOfRangeException("throughInclusive");
            return endDate.AddDays(1);
        }
    }
}

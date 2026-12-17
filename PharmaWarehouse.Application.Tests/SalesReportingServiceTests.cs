using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Reporting;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class SalesReportingServiceTests
    {
        [TestMethod]
        public void GetReport_UsesWholeInclusiveDateRange()
        {
            CapturingSalesReportingRepository repository = new CapturingSalesReportingRepository();
            SalesReportingService service = new SalesReportingService(repository);

            service.GetReport(new DateTime(2026, 12, 1, 13, 30, 0), new DateTime(2026, 12, 31, 8, 15, 0));

            Assert.AreEqual(new DateTime(2026, 12, 1), repository.FromInclusive);
            Assert.AreEqual(new DateTime(2027, 1, 1), repository.ToExclusive);
        }

        [TestMethod]
        public void GetAnalytics_RejectsReversedRangeBeforeQuery()
        {
            CapturingSalesReportingRepository repository = new CapturingSalesReportingRepository();
            SalesReportingService service = new SalesReportingService(repository);

            Assert.ThrowsExactly<ArgumentException>(() => service.GetAnalytics(
                new DateTime(2026, 12, 2), new DateTime(2026, 12, 1)));
            Assert.IsNull(repository.FromInclusive);
        }

        private sealed class CapturingSalesReportingRepository : ISalesReportingRepository
        {
            public DateTime? FromInclusive { get; private set; }
            public DateTime? ToExclusive { get; private set; }

            public SalesReportResult GetReport(DateTime fromInclusive, DateTime toExclusive)
            {
                CaptureRange(fromInclusive, toExclusive);
                return new SalesReportResult(0, 0m, new System.Collections.Generic.List<MedicineSalesLine>());
            }

            public SalesAnalyticsResult GetAnalytics(DateTime fromInclusive, DateTime toExclusive)
            {
                CaptureRange(fromInclusive, toExclusive);
                return new SalesAnalyticsResult(
                    new System.Collections.Generic.List<MedicineRevenuePoint>(),
                    new System.Collections.Generic.List<MonthlyRevenuePoint>(), 0m);
            }

            private void CaptureRange(DateTime fromInclusive, DateTime toExclusive)
            {
                FromInclusive = fromInclusive;
                ToExclusive = toExclusive;
            }
        }
    }
}

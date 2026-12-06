using System;
using System.Threading.Tasks;
using TimeMirror.Core.Models;

namespace TimeMirror.Core.Interfaces.Services;

public interface IAnalyticsService
{
    // Gets historical analytics for the selected half-open date range.
    Task<AnalyticsSummary> GetAnalyticsAsync(
        int userId, DateTime start, DateTime endExclusive);
}

using System.Collections.Concurrent;
using TransitDesk.Core.Domain;

namespace TransitDesk.Core.Repository.InMemory;

public class InMemoryIncidentRepository : IIncidentRepository
{
    private readonly ConcurrentQueue<IncidentReport> _reports = new();

    public void Add(IncidentReport report)
    {
        _reports.Enqueue(report);
    }

    public IReadOnlyList<IncidentReport> GetAll()
    {
        return _reports
            .OrderByDescending(report => report.ReportedAtUtc)
            .ToList();
    }
}
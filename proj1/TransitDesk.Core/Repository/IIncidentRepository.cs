using TransitDesk.Core.Domain;

namespace TransitDesk.Core.Repository;

public interface IIncidentRepository
{
    void Add(IncidentReport report);
    IReadOnlyList<IncidentReport> GetAll();
}
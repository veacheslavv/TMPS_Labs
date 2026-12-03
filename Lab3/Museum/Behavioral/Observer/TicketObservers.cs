using Museum.Abstractions;
using Museum.Models;

namespace Museum.Behavioral.Observer;

public sealed class AdmissionDisplay(INotifier output) : ITicketObserver
{
    public void OnTicketChanged(TicketChange change) =>
        output.Notify($"[Admission] Occupied places: {change.Occupied}");
}

public sealed class SalesAudit(INotifier output) : ITicketObserver
{
    public void OnTicketChanged(TicketChange change)
    {
        var action = change.Sold ? "Sold" : "Cancelled";
        output.Notify($"[Audit] {action}: {change.Visitor}, {change.Price:0.00} MDL");
    }
}

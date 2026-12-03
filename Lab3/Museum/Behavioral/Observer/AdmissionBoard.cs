using Museum.Models;

namespace Museum.Behavioral.Observer;

public interface ITicketObserver
{
    void OnTicketChanged(TicketChange change);
}

public interface ITicketSubscriptions
{
    void Subscribe(ITicketObserver observer);
    void Unsubscribe(ITicketObserver observer);
}

public interface IAdmissionBoard
{
    void Update(Ticket ticket, bool sold, int occupied);
}

public sealed class AdmissionBoard : IAdmissionBoard, ITicketSubscriptions
{
    private readonly HashSet<ITicketObserver> _observers = new();

    public void Subscribe(ITicketObserver observer) => _observers.Add(observer);

    public void Unsubscribe(ITicketObserver observer) => _observers.Remove(observer);

    public void Update(Ticket ticket, bool sold, int occupied)
    {
        var change = new TicketChange(ticket.Visitor, ticket.Price, sold, occupied);
        foreach (var observer in _observers.ToArray())
            observer.OnTicketChanged(change);
    }
}

using Museum.Models;

namespace Museum.Abstractions;

// Proxy Pattern (Lab 2): общий интерфейс для настоящего сервиса и его заместителя
public interface ITicketService
{
    void Sell(string visitor, IDiscount discount);
    List<Ticket> GetTickets();
    decimal Total();
}

public interface IReversibleTicketService : ITicketService
{
    Ticket? TrySell(string visitor, IDiscount discount);
    bool Cancel(Ticket ticket);
}

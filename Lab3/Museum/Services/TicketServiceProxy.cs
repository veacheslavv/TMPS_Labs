using Museum.Abstractions;
using Museum.Models;

namespace Museum.Services;

// Proxy Pattern (Lab 2): защищающий заместитель TicketService.
// Клиент работает с тем же интерфейсом ITicketService, но прокси сначала проверяет,
// не заполнен ли музей, и только потом передаёт вызов настоящему сервису
public class TicketServiceProxy : IReversibleTicketService
{
    private readonly ITicketService _real;
    private readonly INotifier _notifier;
    private readonly int _capacity;

    public TicketServiceProxy(ITicketService real, INotifier notifier, int capacity)
    {
        _real = real;
        _notifier = notifier;
        _capacity = capacity;
    }

    public void Sell(string visitor, IDiscount discount)
    {
        if (HasCapacity(visitor))
            _real.Sell(visitor, discount);
    }

    public Ticket? TrySell(string visitor, IDiscount discount) =>
        HasCapacity(visitor) ? ReversibleService.TrySell(visitor, discount) : null;

    public bool Cancel(Ticket ticket) => ReversibleService.Cancel(ticket);

    private IReversibleTicketService ReversibleService =>
        _real as IReversibleTicketService ??
        throw new InvalidOperationException("The wrapped service does not support reversals.");

    private bool HasCapacity(string visitor)
    {
        if (_real.GetTickets().Count >= _capacity)
        {
            _notifier.Notify($"{visitor}: refused, museum is full ({_capacity}/{_capacity})");
            return false;
        }
        return true;
    }

    public List<Ticket> GetTickets() => _real.GetTickets();
    public decimal Total() => _real.Total();
}

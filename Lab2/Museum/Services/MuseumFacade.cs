using Museum.Abstractions;
using Museum.Infrastructure;

namespace Museum.Services;

// Facade Pattern (Lab 2): один простой класс вместо ручной сборки всей системы.
// Клиенту не нужно знать про ConsoleNotifier, TicketList, TicketService, прокси и конфиг
public class MuseumFacade
{
    private readonly INotifier _notifier;
    private readonly ITicketService _tickets;

    public MuseumFacade()
    {
        _notifier = new ConsoleNotifier();
        var real = new TicketService(_notifier, new TicketList());
        _tickets = new TicketServiceProxy(real, _notifier, MuseumConfig.Instance.DailyCapacity);
    }

    public void BuyTicket(string visitor, IDiscount discount) =>
        _tickets.Sell(visitor, discount);

    public void BuySeasonTicket(string visitor, ISeasonFactory season)
    {
        _notifier.Notify(season.CreateGreeting(visitor));
        _tickets.Sell(visitor, season.CreateDiscount());
    }

    public void PrintReport()
    {
        _notifier.Notify($"--- {MuseumConfig.Instance.MuseumName}: daily report ---");
        foreach (var t in _tickets.GetTickets())
            _notifier.Notify($"  {t}");
        _notifier.Notify($"  Tickets: {_tickets.GetTickets().Count}, revenue: {_tickets.Total():0.00} MDL");
    }
}

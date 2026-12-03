using Museum.Abstractions;
using Museum.Behavioral.Command;
using Museum.Behavioral.Mediator;
using Museum.Behavioral.Observer;
using Museum.Infrastructure;
using Museum.Pricing;
using Museum.Services;

namespace Museum.Client;

public static class BookingConsole
{
    public static void Run(bool interactive)
    {
        Console.WriteLine("\n=== LAB 3: MUSEUM BOOKING ===");
        INotifier output = new ConsoleNotifier();
        ITicketStorage storage = new TicketList();
        IReversibleTicketService office = new TicketServiceProxy(
            new TicketService(output, storage), output, MuseumConfig.Instance.DailyCapacity);
        var board = new AdmissionBoard();
        IBookingMediator mediator = new BookingMediator(office, board);
        IBookingDesk desk = new BookingDesk(mediator);
        ITicketSubscriptions subscriptions = board;
        ITicketObserver audit = new SalesAudit(output);
        subscriptions.Subscribe(new AdmissionDisplay(output));
        subscriptions.Subscribe(audit);
        var history = new CommandHistory();

        if (!interactive)
        {
            history.Execute(new SellTicketCommand(desk, "Alina", new HolidayBonus(new StudentDiscount())));
            subscriptions.Unsubscribe(audit);
            Console.WriteLine("Sales audit unsubscribed.");
            history.Execute(new SellTicketCommand(desk, "Victor", new NoDiscount()));
            Console.WriteLine("Undoing the most recent sale.");
            history.UndoLast();
            return;
        }

        Console.WriteLine("Commands: sell <visitor>, undo, audit on, audit off, quit");
        while (Console.ReadLine()?.Trim() is { } line && line != "quit")
        {
            if (line.StartsWith("sell ", StringComparison.Ordinal) && line.Length > 5)
            {
                IMuseumCommand sale = new SellTicketCommand(desk, line[5..], new HolidayBonus(new StudentDiscount()));
                history.Execute(sale);
            }
            else if (line == "undo")
            {
                if (!history.UndoLast())
                    Console.WriteLine("No sale could be undone.");
            }
            else if (line == "audit on")
            {
                subscriptions.Subscribe(audit);
                Console.WriteLine("Sales audit subscribed.");
            }
            else if (line == "audit off")
            {
                subscriptions.Unsubscribe(audit);
                Console.WriteLine("Sales audit unsubscribed.");
            }
            else
            {
                Console.WriteLine("Commands: sell <visitor>, undo, audit on, audit off, quit");
            }
        }
    }
}

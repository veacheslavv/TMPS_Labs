using Museum.Abstractions;
using Museum.Behavioral.Command;
using Museum.Behavioral.Mediator;
using Museum.Behavioral.Observer;
using Museum.Infrastructure;
using Museum.Models;
using Museum.Pricing;
using Museum.Services;

var tests = new (string Name, Action Run)[]
{
    (nameof(Observer_NotifiesBothSubscribers), Observer_NotifiesBothSubscribers),
    (nameof(Observer_UnsubscribesAndResubscribes), Observer_UnsubscribesAndResubscribes),
    (nameof(Command_UndoRestoresTicketsAndRevenue), Command_UndoRestoresTicketsAndRevenue),
    (nameof(Command_OnlySuccessfulSalesEnterLifoHistory), Command_OnlySuccessfulSalesEnterLifoHistory),
    (nameof(Mediator_ForwardsSuccessfulChangesToAdmission), Mediator_ForwardsSuccessfulChangesToAdmission),
    (nameof(Mediator_SuppressesUpdatesForRejectedChanges), Mediator_SuppressesUpdatesForRejectedChanges),
    (nameof(Integration_CommandMediatorAndObserversUseLab2Patterns), Integration_CommandMediatorAndObserversUseLab2Patterns)
};

var failures = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {ex.Message}");
    }
}
Console.WriteLine($"{tests.Length - failures}/{tests.Length} passed");
return failures == 0 ? 0 : 1;

static void Observer_NotifiesBothSubscribers()
{
    var board = new AdmissionBoard();
    var display = new RecordingNotifier();
    var audit = new RecordingNotifier();
    board.Subscribe(new AdmissionDisplay(display));
    board.Subscribe(new SalesAudit(audit));
    board.Update(new Ticket("Ana", "Student", 50m), sold: true, occupied: 2);
    Equal("[Admission] Occupied places: 2", display.Messages.Single());
    Equal(true, audit.Messages.Single().StartsWith("[Audit] Sold: Ana, "));
}

static void Observer_UnsubscribesAndResubscribes()
{
    var board = new AdmissionBoard();
    var first = new RecordingObserver();
    var second = new RecordingObserver();
    var ticket = new Ticket("Ana", "Standard", 100m);
    board.Subscribe(first);
    board.Subscribe(second);
    board.Subscribe(second);
    board.Update(ticket, sold: true, occupied: 1);
    board.Unsubscribe(second);
    board.Update(ticket, sold: false, occupied: 0);
    board.Subscribe(second);
    board.Update(ticket, sold: true, occupied: 1);
    Equal(3, first.Changes.Count);
    Equal(2, second.Changes.Count);
    Equal(true, second.Changes.All(change => change.Sold));
}

static void Command_UndoRestoresTicketsAndRevenue()
{
    var office = CreateOffice();
    var desk = CreateDesk(office, new RecordingAdmission());
    office.Sell("Ion", new NoDiscount());
    var original = office.GetTickets().Single();
    var history = new CommandHistory();
    Equal(true, history.Execute(new SellTicketCommand(desk, "Ion", new StudentDiscount())));
    Equal(150m, office.Total());
    Equal(true, history.UndoLast());
    Equal(original, office.GetTickets().Single());
    Equal(100m, office.Total());
    Equal(false, history.UndoLast());
}

static void Command_OnlySuccessfulSalesEnterLifoHistory()
{
    var office = CreateOffice(capacity: 2);
    var desk = CreateDesk(office, new RecordingAdmission());
    var history = new CommandHistory();
    Equal(true, history.Execute(new SellTicketCommand(desk, "Ana", new NoDiscount())));
    Equal(true, history.Execute(new SellTicketCommand(desk, "Ion", new NoDiscount())));
    Equal(false, history.Execute(new SellTicketCommand(desk, "Maria", new NoDiscount())));
    Equal(true, history.UndoLast());
    Equal("Ana", office.GetTickets().Single().Visitor);
    Equal(true, history.UndoLast());
    Equal(false, history.UndoLast());
}

static void Mediator_ForwardsSuccessfulChangesToAdmission()
{
    var office = CreateOffice();
    var admission = new RecordingAdmission();
    var desk = CreateDesk(office, admission);
    var sold = desk.Book("Ana", new StudentDiscount())!;
    Equal(sold, office.GetTickets().Single());
    Equal(true, desk.Cancel(sold));
    Equal(new TicketChange("Ana", 50m, true, 1), admission.Updates[0]);
    Equal(new TicketChange("Ana", 50m, false, 0), admission.Updates[1]);
}

static void Mediator_SuppressesUpdatesForRejectedChanges()
{
    var office = CreateOffice(capacity: 1);
    var admission = new RecordingAdmission();
    var desk = CreateDesk(office, admission);
    var sold = desk.Book("Ana", new NoDiscount())!;
    Equal<Ticket?>(null, desk.Book("Ion", new NoDiscount()));
    Equal(false, desk.Cancel(sold.Clone()));
    Equal(1, admission.Updates.Count);
    Equal(sold, office.GetTickets().Single());
}

static void Integration_CommandMediatorAndObserversUseLab2Patterns()
{
    var office = CreateOffice(capacity: 1);
    var board = new AdmissionBoard();
    var observer = new RecordingObserver();
    board.Subscribe(observer);
    var history = new CommandHistory();
    var desk = CreateDesk(office, board);
    var discount = new HolidayBonus(new StudentDiscount());
    Equal(true, history.Execute(new SellTicketCommand(desk, "Ana", discount)));
    Equal(false, history.Execute(new SellTicketCommand(desk, "Ion", discount)));
    Equal(true, history.UndoLast());
    Equal(true, history.Execute(new SellTicketCommand(desk, "Ion", discount)));
    Equal(new TicketChange("Ana", 45m, true, 1), observer.Changes[0]);
    Equal(new TicketChange("Ana", 45m, false, 0), observer.Changes[1]);
    Equal(new TicketChange("Ion", 45m, true, 1), observer.Changes[2]);
    Equal(3, observer.Changes.Count);
}

static IBookingDesk CreateDesk(IReversibleTicketService office, IAdmissionBoard admission) =>
    new BookingDesk(new BookingMediator(office, admission));

static IReversibleTicketService CreateOffice(int capacity = 3)
{
    var log = new RecordingNotifier();
    return new TicketServiceProxy(new TicketService(log, new TicketList()), log, capacity);
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected '{expected}', got '{actual}'.");
}

sealed class RecordingNotifier : INotifier
{
    public List<string> Messages { get; } = new();
    public void Notify(string message) => Messages.Add(message);
}

sealed class RecordingObserver : ITicketObserver
{
    public List<TicketChange> Changes { get; } = new();
    public void OnTicketChanged(TicketChange change) => Changes.Add(change);
}

sealed class RecordingAdmission : IAdmissionBoard
{
    public List<TicketChange> Updates { get; } = new();
    public void Update(Ticket ticket, bool sold, int occupied) =>
        Updates.Add(new TicketChange(ticket.Visitor, ticket.Price, sold, occupied));
}

# Laboratory Work 3 — Behavioral Design Patterns

**Student** Veaceslav Morari  
**Group** FAF-243  
**Instructor** Daniel Istrati

## Domain

The museum application sells admission tickets, calculates discounts and reports the day's revenue. The lab adds a booking desk where the operator can sell a ticket and undo the last successful sale. The admission display shows occupancy changes, and a sales audit can subscribe or unsubscribe while the program is running. The same console demo still includes Labs 0–2.

## Observer

The admission desk has two consumers of the same sale or cancellation. The gate needs the updated count while the sales audit records the visitor, amount and action. `AdmissionBoard` publishes a value snapshot through `ITicketObserver`. Consumers subscribe independently using `ITicketSubscriptions`.

```mermaid
classDiagram
    class IAdmissionBoard {
        <<interface>>
        +Update(Ticket ticket, bool sold, int occupied)
    }
    class ITicketSubscriptions {
        <<interface>>
        +Subscribe(ITicketObserver observer)
        +Unsubscribe(ITicketObserver observer)
    }
    class ITicketObserver {
        <<interface>>
        +OnTicketChanged(TicketChange change)
    }
    class AdmissionBoard {
        <<Subject>>
        +Update(Ticket ticket, bool sold, int occupied)
        +Subscribe(ITicketObserver observer)
        +Unsubscribe(ITicketObserver observer)
    }
    class AdmissionDisplay {
        <<ConcreteObserver>>
        +OnTicketChanged(TicketChange change)
    }
    class SalesAudit {
        <<ConcreteObserver>>
        +OnTicketChanged(TicketChange change)
    }
    IAdmissionBoard <|.. AdmissionBoard
    ITicketSubscriptions <|.. AdmissionBoard
    ITicketObserver <|.. AdmissionDisplay
    ITicketObserver <|.. SalesAudit
    AdmissionBoard o-- "0..*" ITicketObserver : subscribers
    AdmissionBoard ..> TicketChange : publishes
```

```csharp
    private readonly HashSet<ITicketObserver> _observers = new();

    public void Subscribe(ITicketObserver observer) => _observers.Add(observer);

    public void Unsubscribe(ITicketObserver observer) => _observers.Remove(observer);

    public void Update(Ticket ticket, bool sold, int occupied)
    {
        var change = new TicketChange(ticket.Visitor, ticket.Price, sold, occupied);
        foreach (var observer in _observers.ToArray())
            observer.OnTicketChanged(change);
    }
```

The hash set gives each subscriber one notification per change. Iterating a snapshot allows a subscriber to change its subscription during a callback, with that change taking effect on the next notification. [AdmissionBoard.cs](Museum/Behavioral/Observer/AdmissionBoard.cs)

| Unit test | What it checks |
| --- | --- |
| `Observer_NotifiesBothSubscribers` | The display receives the occupancy and the audit receives the sale. |
| `Observer_UnsubscribesAndResubscribes` | Duplicate subscriptions deliver once and unsubscribed observers miss the cancellation, then receive updates again after resubscribing. |

## Command

The operator needs to reverse a recent sale and free its place. The console creates a `SellTicketCommand` that remembers the exact ticket returned by its receiver, `IBookingDesk`. `CommandHistory` invokes commands through `IMuseumCommand` and maintains a last-in, first-out stack of successful actions.

```mermaid
classDiagram
    class IMuseumCommand {
        <<interface>>
        +Execute() bool
        +Undo() bool
    }
    class SellTicketCommand {
        <<ConcreteCommand>>
        +Execute() bool
        +Undo() bool
    }
    class CommandHistory {
        <<Invoker>>
        +Execute(IMuseumCommand command) bool
        +UndoLast() bool
    }
    class IBookingDesk {
        <<interface>>
        +Book(string visitor, IDiscount discount) Ticket
        +Cancel(Ticket ticket) bool
    }
    class BookingDesk {
        <<Receiver>>
        +Book(string visitor, IDiscount discount) Ticket
        +Cancel(Ticket ticket) bool
    }
    IMuseumCommand <|.. SellTicketCommand
    IBookingDesk <|.. BookingDesk
    CommandHistory o-- "0..*" IMuseumCommand : successful commands
    SellTicketCommand --> IBookingDesk : receiver
    SellTicketCommand --> Ticket : remembers for undo
```

```csharp
    public bool Execute()
    {
        if (_ticket is not null)
            return false;

        _ticket = desk.Book(visitor, discount);
        return _ticket is not null;
    }

    public bool Undo()
    {
        if (_ticket is null || !desk.Cancel(_ticket))
            return false;

        _ticket = null;
        return true;
    }
```

The command retains the returned ticket object, which makes it possible to undo the intended sale when two tickets have the same visitor name. The receiver coordinates the transaction and the ticket office owns pricing and cancellation. [BookingCommands.cs](Museum/Behavioral/Command/BookingCommands.cs)

| Unit test | What it checks |
| --- | --- |
| `Command_UndoRestoresTicketsAndRevenue` | Undo removes the newly sold ticket, preserves the earlier ticket with the same visitor name, and restores revenue. |
| `Command_OnlySuccessfulSalesEnterLifoHistory` | A capacity refusal adds no history entry. Undo handles the most recent successful sale first and returns false on empty history. |

## Mediator

The booking desk takes requests, the ticket office manages sales and the admission board distributes occupancy changes. `BookingMediator` coordinates the three through their interfaces. The booking desk only knows `IBookingMediator`. The mediator calls the ticket office and forwards a successful result to admission.

```mermaid
classDiagram
    class IBookingMediator {
        <<interface>>
        +RequestSale(string visitor, IDiscount discount) Ticket
        +RequestCancellation(Ticket ticket) bool
    }
    class BookingMediator {
        <<ConcreteMediator>>
        +RequestSale(string visitor, IDiscount discount) Ticket
        +RequestCancellation(Ticket ticket) bool
    }
    class BookingDesk {
        <<Colleague>>
        +Book(string visitor, IDiscount discount) Ticket
        +Cancel(Ticket ticket) bool
    }
    class IReversibleTicketService {
        <<interface>>
        +TrySell(string visitor, IDiscount discount) Ticket
        +Cancel(Ticket ticket) bool
        +GetTickets() List~Ticket~
    }
    class TicketServiceProxy {
        <<Colleague>>
    }
    class IAdmissionBoard {
        <<interface>>
        +Update(Ticket ticket, bool sold, int occupied)
    }
    class AdmissionBoard {
        <<Colleague>>
    }
    IBookingMediator <|.. BookingMediator
    IReversibleTicketService <|.. TicketServiceProxy
    IAdmissionBoard <|.. AdmissionBoard
    BookingDesk --> IBookingMediator : requests changes
    BookingMediator --> IReversibleTicketService : ticket office
    BookingMediator --> IAdmissionBoard : admission
```

```csharp
    public Ticket? RequestSale(string visitor, IDiscount discount)
    {
        var ticket = ticketOffice.TrySell(visitor, discount);
        if (ticket is not null)
            admission.Update(ticket, sold: true, occupied: ticketOffice.GetTickets().Count);
        return ticket;
    }

    public bool RequestCancellation(Ticket ticket)
    {
        if (!ticketOffice.Cancel(ticket))
            return false;

        admission.Update(ticket, sold: false, occupied: ticketOffice.GetTickets().Count);
        return true;
    }
```

The mediator coordinates when the board receives an update and the office decides whether the operation succeeds. The board gets occupancy after the operation, so it reports the count stored by the ticket office. [BookingMediator.cs](Museum/Behavioral/Mediator/BookingMediator.cs)

| Unit test | What it checks |
| --- | --- |
| `Mediator_ForwardsSuccessfulChangesToAdmission` | The desk routes sale and cancellation through the mediator and admission receives the updated counts of one and zero. |
| `Mediator_SuppressesUpdatesForRejectedChanges` | A refused sale and cancellation of a ticket clone leave admission and storage unchanged. |

## Interaction and extension

The console invokes the sale through `CommandHistory`. The command asks `BookingDesk` to book the visitor. The mediator calls the Lab 2 protection proxy, the service computes the Lab 2 decorated discount, and the admission board notifies the subscribed observers once the sale succeeds. Undo follows the same route through cancellation. `Integration_CommandMediatorAndObserversUseLab2Patterns` follows that sequence at a capacity of one and verifies that undo reopens a place and that the decorated price is 45 MDL.

An additional observer can implement `ITicketObserver` and register with `ITicketSubscriptions`. An additional command can implement `IMuseumCommand` and use the existing invoker. The mediator can work with any office and admission implementation supplied through their interfaces. The interactive commands `audit on` and `audit off` demonstrate runtime behavior changes.

The .NET 8 test run passed all seven tests. [Test source](Museum/Tests/Program.cs) · [Test log](TEST-RESULTS.txt)

## Other behavioral patterns

| Pattern | Intent and a possible museum example |
| --- | --- |
| Chain of Responsibility | Pass a request between ordered handlers, such as automatic handling and escalation for refunds. |
| Interpreter | Evaluate a small grammar, such as a query language for ticket reports. |
| Iterator | Traverse a collection through an iterator, such as reading tickets grouped by day. |
| Memento | Capture a private snapshot for restoration, such as an unpublished booking schedule. |
| State | Delegate behavior to the current state, such as Draft, Open and Closed for an exhibition. |
| Strategy | Select an interchangeable algorithm, such as a policy for calculating a discount. |
| Template Method | Keep a workflow skeleton in a base class and let subclasses customize its steps, such as formatting different export reports. |
| Visitor | Add operations to a stable object hierarchy via double dispatch, such as applying a tax calculation to different ticket products. |

## Conclusions

The difficult part was keeping undo consistent with the capacity check and the observer notifications. Holding the exact ticket makes cancellation unambiguous and publishing after the operation keeps the displayed count aligned with storage. For a persistent application I would assign stable ticket identifiers and store sales and cancellations in a transaction. An audit delivery failure could then be retried independently of the sale.

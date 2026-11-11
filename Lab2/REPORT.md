# Laboratory Work 2: Structural Design Patterns

## Topic and Goal

The semester project is a museum management system. In Laboratory Work 0 the base of the system was built with three SOLID principles, and in Laboratory Work 1 the code was split into a folder structure and three creational patterns were added: Singleton, Prototype and Abstract Factory. In this laboratory work three structural design patterns are applied: Decorator, Proxy and Facade. Structural patterns describe how classes and objects are combined into bigger structures while the structures stay flexible. The goal is to add new behavior to existing classes without changing them, to control access to the ticket service, and to give the client one simple entry point to the whole system.

## Project Overview

The project is written in C# (.NET 8) and keeps the folder structure from Laboratory Work 1. Six new files were added: the interface `ITicketService`, three classes in `Pricing` for the Decorator, and two classes in `Services` for the Facade and the Proxy. Only two existing classes were touched: `TicketService` now implements `ITicketService`, and `MuseumConfig` got a new property `DailyCapacity`.

```
Museum/
├── Program.cs                         — entry point, demo of all patterns
├── Museum.csproj                      — project configuration (.NET 8)
│
├── Abstractions/                      — interfaces (contracts)
│   ├── IDiscount.cs                   — discount interface (Lab 0, OCP)
│   ├── INotifier.cs                   — notification interface (Lab 0, DIP)
│   ├── ITicketStorage.cs              — ticket storage interface (Lab 0, DIP)
│   ├── ISeasonFactory.cs              — abstract factory interface (Lab 1)
│   └── ITicketService.cs              — ticket service interface (Lab 2, for Proxy)
│
├── Models/
│   └── Ticket.cs                      — ticket with Clone() method (Lab 1, Prototype)
│
├── Pricing/                           — discount implementations
│   ├── NoDiscount.cs                  — no discount (Lab 0)
│   ├── StudentDiscount.cs             — student -50% (Lab 0)
│   ├── SeniorDiscount.cs              — senior -30% (Lab 0)
│   ├── NightDiscount.cs               — night -40% (Lab 1)
│   ├── DiscountDecorator.cs           — base discount decorator (Lab 2, Decorator)
│   ├── HolidayBonus.cs                — holiday -10% on top of another (Lab 2, Decorator)
│   └── LoyaltyBonus.cs                — loyalty -15% on top of another (Lab 2, Decorator)
│
├── Factories/                         — season factories
│   ├── RegularSeasonFactory.cs        — regular season (Lab 1, Abstract Factory)
│   └── NightMuseumFactory.cs          — museum night (Lab 1, Abstract Factory)
│
├── Infrastructure/                    — infrastructure implementations
│   ├── ConsoleNotifier.cs             — prints to the console (Lab 0)
│   └── TicketList.cs                  — keeps tickets in a list (Lab 0)
│
└── Services/                          — business logic
    ├── MuseumConfig.cs                — museum configuration (Lab 1, Singleton)
    ├── PriceCalculator.cs             — price calculator (Lab 0, SRP)
    ├── TicketService.cs               — ticket sales service (Lab 0, SRP + DIP)
    ├── MuseumFacade.cs                — simple interface to the system (Lab 2, Facade)
    └── TicketServiceProxy.cs          — capacity control (Lab 2, Proxy)
```

The SOLID principles and the creational patterns from the previous laboratory works are preserved, and the new patterns are built on top of them. The Decorator works because of the interface `IDiscount` from Laboratory Work 0. The Proxy reuses `MuseumConfig` from Laboratory Work 1 to read the capacity, and the Facade uses the season factories from Laboratory Work 1.

## Decorator

This pattern adds new behavior to an object by wrapping it in another object that has the same interface. The wrapper does its own work and then passes the call to the wrapped object. Because the wrapper has the same type as the object inside it, wrappers can be put inside each other in any order and any number of times. This is an alternative to inheritance: instead of creating a class for every combination, each piece of behavior is written once and combined at runtime.

In the museum the problem is that discounts can be combined. A student can come on a holiday, a senior can be a loyal visitor and come on a holiday too. With inheritance this would need classes like `StudentHolidayDiscount`, `SeniorHolidayLoyaltyDiscount` and so on, and their number grows very fast. With the Decorator only two new classes are needed. The base class `DiscountDecorator` implements `IDiscount` and keeps a reference to another `IDiscount`:

```csharp
public abstract class DiscountDecorator : IDiscount
{
    protected readonly IDiscount Inner;

    protected DiscountDecorator(IDiscount inner) => Inner = inner;

    public virtual string Name => Inner.Name;
    public virtual decimal Apply(decimal price) => Inner.Apply(price);
}
```

`HolidayBonus` first lets the inner discount calculate the price and then takes another 10% off. It also adds its own part to the name. `LoyaltyBonus` does the same with 15%:

```csharp
public class HolidayBonus : DiscountDecorator
{
    public HolidayBonus(IDiscount inner) : base(inner) { }

    public override string Name => $"{Inner.Name} + Holiday -10%";
    public override decimal Apply(decimal price) => Inner.Apply(price) * 0.9m;
}
```

In `Program.cs` the expression `new LoyaltyBonus(new HolidayBonus(new SeniorDiscount()))` builds a chain of three objects. The price 100 MDL goes through the senior discount (70 MDL), then the holiday bonus (63 MDL), then the loyalty bonus (53.55 MDL). For `TicketService` and `PriceCalculator` this chain is just one more `IDiscount`, so they did not need any changes. This is the Open/Closed Principle from Laboratory Work 0 in action.

```mermaid
classDiagram
    class IDiscount {
        <<interface>>
        +string Name
        +Apply(decimal price) decimal
    }
    class NoDiscount
    class StudentDiscount
    class SeniorDiscount
    class NightDiscount
    class DiscountDecorator {
        <<abstract>>
        #IDiscount Inner
        +string Name
        +Apply(decimal price) decimal
    }
    class HolidayBonus {
        +string Name
        +Apply(decimal price) decimal
    }
    class LoyaltyBonus {
        +string Name
        +Apply(decimal price) decimal
    }

    IDiscount <|.. NoDiscount
    IDiscount <|.. StudentDiscount
    IDiscount <|.. SeniorDiscount
    IDiscount <|.. NightDiscount
    IDiscount <|.. DiscountDecorator
    DiscountDecorator o-- IDiscount : wraps
    DiscountDecorator <|-- HolidayBonus
    DiscountDecorator <|-- LoyaltyBonus
    PriceCalculator ..> IDiscount : uses
```

The important link in the diagram is the arrow from `DiscountDecorator` back to `IDiscount`. The decorator both *is* an `IDiscount` and *has* an `IDiscount`, and that is what makes the chain possible.

## Proxy

This pattern puts a substitute object in front of the real one. The substitute has the same interface, so the client does not notice the difference, but every call goes through the proxy first. The proxy can check access rights, delay the creation of a heavy object, cache results or write logs, and then pass the call to the real object. In this project a protection proxy is used.

The museum can accept only a limited number of visitors per day. This rule should not be written inside `TicketService`, because the service already has its own responsibility: coordinating a sale. To place a proxy in front of the service, a common interface `ITicketService` was extracted, and `TicketService` now implements it:

```csharp
public interface ITicketService
{
    void Sell(string visitor, IDiscount discount);
    List<Ticket> GetTickets();
    decimal Total();
}
```

`TicketServiceProxy` implements the same interface and keeps a reference to the real service. In `Sell` it first checks how many tickets are already sold. If the limit is reached, the visitor is refused and the real service is not called at all. Otherwise the call is passed on. The methods `GetTickets` and `Total` are passed on without any checks:

```csharp
public void Sell(string visitor, IDiscount discount)
{
    if (_real.GetTickets().Count >= _capacity)
    {
        _notifier.Notify($"{visitor}: refused, museum is full ({_capacity}/{_capacity})");
        return;
    }
    _real.Sell(visitor, discount);
}
```

The capacity comes from `MuseumConfig.Instance.DailyCapacity`, which is 3. In `Program.cs` four visitors try to buy a ticket through the proxy: Andrei, Olga and Mihai get their tickets, and Cristina is refused. The variable has the type `ITicketService`, so the code that sells tickets looks exactly the same as it would with the real service.

```mermaid
classDiagram
    class ITicketService {
        <<interface>>
        +Sell(string visitor, IDiscount discount)
        +GetTickets() List~Ticket~
        +Total() decimal
    }
    class TicketService {
        -INotifier _notifier
        -ITicketStorage _storage
        -PriceCalculator _calc
        +Sell(string visitor, IDiscount discount)
        +GetTickets() List~Ticket~
        +Total() decimal
    }
    class TicketServiceProxy {
        -ITicketService _real
        -INotifier _notifier
        -int _capacity
        +Sell(string visitor, IDiscount discount)
        +GetTickets() List~Ticket~
        +Total() decimal
    }

    ITicketService <|.. TicketService
    ITicketService <|.. TicketServiceProxy
    TicketServiceProxy o-- ITicketService : _real
    TicketServiceProxy ..> MuseumConfig : DailyCapacity
    Program ..> ITicketService : uses
```

The sequence below shows what happens when the fourth visitor tries to buy a ticket after three were already sold:

```mermaid
sequenceDiagram
    participant C as Program
    participant P as TicketServiceProxy
    participant S as TicketService
    participant N as ConsoleNotifier

    C->>P: Sell("Mihai", NoDiscount)
    P->>S: GetTickets().Count = 2
    P->>S: Sell("Mihai", NoDiscount)
    S->>N: Notify("Mihai: Standard, 100.00 MDL")

    C->>P: Sell("Cristina", NoDiscount)
    P->>S: GetTickets().Count = 3
    P->>N: Notify("Cristina: refused, museum is full (3/3)")
    Note over P,S: the real service is not called
```

## Facade

This pattern gives one simple class in front of a complex subsystem. The subsystem still exists and can still be used directly, but most clients only need a few common operations, and the facade offers exactly those. The client talks to one object and does not need to know how many classes are behind it or in which order they must be created.

After the previous laboratory works, selling a ticket correctly needs several steps: create a `ConsoleNotifier`, create a `TicketList`, create a `TicketService` with both of them, wrap the service in a `TicketServiceProxy` with the capacity from `MuseumConfig`, and for a season ticket also ask a factory for a greeting and a discount. `MuseumFacade` does all of this in its constructor and gives three short methods:

```csharp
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

    public void PrintReport() { ... }
}
```

In `Program.cs` the client creates the facade with `new MuseumFacade()` and calls only `BuyTicket`, `BuySeasonTicket` and `PrintReport`. It does not import anything from `Infrastructure` and does not know that a proxy exists. Because the facade uses the proxy inside, the capacity limit still works: Victor, Sergiu and Diana get tickets and Radu is refused. Sergiu's ticket also shows that the Decorator works through the facade, because a `LoyaltyBonus` is passed as a normal discount.

```mermaid
classDiagram
    class MuseumFacade {
        -INotifier _notifier
        -ITicketService _tickets
        +MuseumFacade()
        +BuyTicket(string visitor, IDiscount discount)
        +BuySeasonTicket(string visitor, ISeasonFactory season)
        +PrintReport()
    }

    Program ..> MuseumFacade : uses

    class ISeasonFactory {
        <<interface>>
    }

    MuseumFacade ..> ConsoleNotifier : creates
    MuseumFacade ..> TicketList : creates
    MuseumFacade ..> TicketService : creates
    MuseumFacade ..> TicketServiceProxy : creates
    MuseumFacade ..> MuseumConfig : reads capacity
    MuseumFacade ..> ISeasonFactory : greeting + discount
    TicketServiceProxy o-- TicketService
    TicketService o-- TicketList
    TicketService o-- ConsoleNotifier
```

The client has only one arrow, to `MuseumFacade`. All other arrows start from the facade, which means all knowledge about how the subsystem is assembled is kept in one place.

## Result

After running the program the following output is shown in the console:

```
Museum: National Museum of Moldova
Base price: 100 MDL, daily capacity: 3

=== TICKET SALES ===
Ana: Standard, 100.00 MDL
Ion: Student -50%, 50.00 MDL
Maria: Senior -30%, 70.00 MDL

Total revenue: 220.00 MDL

=== PROTOTYPE ===
Original: Ana: Standard, 100.00 MDL
Clone:    Ana (copy for archive): Standard, 100.00 MDL
Same object? False

=== ABSTRACT FACTORY ===
Welcome, Elena!
  Standard: 100.00 MDL
Welcome to Museum Night, Petru! Special program tonight.
  Night -40%: 60.00 MDL

=== SINGLETON CHECK ===
Same instance? True

=== DECORATOR ===
Student -50%: 50.00 MDL
Student -50% + Holiday -10%: 45.00 MDL
Senior -30% + Holiday -10% + Loyalty -15%: 53.55 MDL

=== PROXY ===
Andrei: Standard, 100.00 MDL
Olga: Standard, 100.00 MDL
Mihai: Standard, 100.00 MDL
Cristina: refused, museum is full (3/3)
Sold: 3, revenue: 300.00 MDL

=== FACADE ===
Victor: Student -50%, 50.00 MDL
Sergiu: Standard + Loyalty -15%, 85.00 MDL
Welcome to Museum Night, Diana! Special program tonight.
Diana: Night -40%, 60.00 MDL
Radu: refused, museum is full (3/3)
--- National Museum of Moldova: daily report ---
  Victor: Student -50%, 50.00 MDL
  Sergiu: Standard + Loyalty -15%, 85.00 MDL
  Diana: Night -40%, 60.00 MDL
  Tickets: 3, revenue: 195.00 MDL
```

The first part of the output is the same as in Laboratory Work 1 and shows that the SOLID principles and the creational patterns still work. The Decorator section shows three discounts: a plain student discount, the same discount wrapped in a holiday bonus, and a senior discount wrapped twice. The names grow with every wrapper and the prices are 50, 45 and 53.55 MDL. The Proxy section shows that only three tickets are sold and the fourth visitor is refused, while the revenue counts only the real sales. The Facade section shows a full working day through one class: two normal tickets, one museum night ticket with its greeting, one refusal from the hidden proxy, and a final report. On computers with Russian regional settings the decimal point may appear as a comma (100,00 instead of 100.00), but the values are the same.

## Conclusion

In this laboratory work three structural design patterns were added to the museum system. Decorator allows discounts to be combined in any order without creating a class for every combination, and it works only because all discounts share the interface `IDiscount`. Proxy adds a capacity limit in front of the ticket service without changing the service itself, and the client cannot tell the proxy from the real service. Facade hides the creation and connection of the notifier, storage, service, proxy and configuration behind three simple methods. All new code was added in new classes, and the existing classes needed only small changes, so the project keeps following the SOLID principles from Laboratory Work 0 and stays ready for the behavioral patterns in the next laboratory work.

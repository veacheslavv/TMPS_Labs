using Museum.Abstractions;
using Museum.Client;
using Museum.Factories;
using Museum.Infrastructure;
using Museum.Pricing;
using Museum.Services;

// Singleton: единственный экземпляр конфигурации музея (Lab 1)
var config = MuseumConfig.Instance;
Console.WriteLine($"Museum: {config.MuseumName}");
Console.WriteLine($"Base price: {config.BasePrice} MDL, daily capacity: {config.DailyCapacity}");

// Продажа билетов (SOLID из Lab 0)
Console.WriteLine("\n=== TICKET SALES ===");
var notifier = new ConsoleNotifier();
var service = new TicketService(notifier, new TicketList());

service.Sell("Ana",   new NoDiscount());
service.Sell("Ion",   new StudentDiscount());
service.Sell("Maria", new SeniorDiscount());

Console.WriteLine($"\nTotal revenue: {service.Total():0.00} MDL");

// Prototype: клонируем билет (Lab 1)
Console.WriteLine("\n=== PROTOTYPE ===");
var original = service.GetTickets()[0];
Console.WriteLine($"Original: {original}");

var clone = original.Clone();
clone.Visitor = "Ana (copy for archive)";
Console.WriteLine($"Clone:    {clone}");
Console.WriteLine($"Same object? {ReferenceEquals(original, clone)}");

// Abstract Factory: разные сезоны создают разные наборы (Lab 1)
Console.WriteLine("\n=== ABSTRACT FACTORY ===");
ServeVisitor("Elena", new RegularSeasonFactory());
ServeVisitor("Petru", new NightMuseumFactory());

void ServeVisitor(string name, ISeasonFactory factory)
{
    var discount = factory.CreateDiscount();
    var greeting = factory.CreateGreeting(name);
    var price = discount.Apply(MuseumConfig.Instance.BasePrice);
    Console.WriteLine(greeting);
    Console.WriteLine($"  {discount.Name}: {price:0.00} MDL");
}

// Singleton: проверка что экземпляр один (Lab 1)
Console.WriteLine("\n=== SINGLETON CHECK ===");
Console.WriteLine($"Same instance? {ReferenceEquals(config, MuseumConfig.Instance)}");

// Decorator: скидки оборачиваются друг в друга (Lab 2)
Console.WriteLine("\n=== DECORATOR ===");
IDiscount[] discounts =
{
    new StudentDiscount(),
    new HolidayBonus(new StudentDiscount()),
    new LoyaltyBonus(new HolidayBonus(new SeniorDiscount())),
};
foreach (var d in discounts)
    Console.WriteLine($"{d.Name}: {d.Apply(config.BasePrice):0.00} MDL");

// Proxy: прокси не даёт продать больше билетов, чем вмещает музей (Lab 2)
Console.WriteLine("\n=== PROXY ===");
ITicketService guarded = new TicketServiceProxy(
    new TicketService(notifier, new TicketList()), notifier, config.DailyCapacity);

foreach (var visitor in new[] { "Andrei", "Olga", "Mihai", "Cristina" })
    guarded.Sell(visitor, new NoDiscount());
Console.WriteLine($"Sold: {guarded.GetTickets().Count}, revenue: {guarded.Total():0.00} MDL");

// Facade: вся система через один простой класс (Lab 2)
Console.WriteLine("\n=== FACADE ===");
var museum = new MuseumFacade();
museum.BuyTicket("Victor", new StudentDiscount());
museum.BuyTicket("Sergiu", new LoyaltyBonus(new NoDiscount()));
museum.BuySeasonTicket("Diana", new NightMuseumFactory());
museum.BuyTicket("Radu", new NoDiscount());
museum.PrintReport();

BookingConsole.Run(args.Contains("--interactive", StringComparer.Ordinal));

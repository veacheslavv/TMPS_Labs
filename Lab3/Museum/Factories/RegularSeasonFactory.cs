using Museum.Abstractions;
using Museum.Pricing;

namespace Museum.Factories;

// Abstract Factory 

public class RegularSeasonFactory : ISeasonFactory
{
    public IDiscount CreateDiscount() => new NoDiscount();
    public string CreateGreeting(string visitor) => $"Welcome, {visitor}!";
}

using Museum.Abstractions;
using Museum.Pricing;

namespace Museum.Factories;

// Abstract Factory 

public class NightMuseumFactory : ISeasonFactory
{
    public IDiscount CreateDiscount() => new NightDiscount();
    public string CreateGreeting(string visitor) =>
        $"Welcome to Museum Night, {visitor}! Special program tonight.";
}

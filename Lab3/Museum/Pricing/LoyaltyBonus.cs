using Museum.Abstractions;

namespace Museum.Pricing;

// Decorator Pattern (Lab 2): скидка постоянного посетителя -15% поверх любой другой скидки
public class LoyaltyBonus : DiscountDecorator
{
    public LoyaltyBonus(IDiscount inner) : base(inner) { }

    public override string Name => $"{Inner.Name} + Loyalty -15%";
    public override decimal Apply(decimal price) => Inner.Apply(price) * 0.85m;
}

using Museum.Abstractions;

namespace Museum.Pricing;

// Decorator Pattern (Lab 2): праздничная скидка -10% поверх любой другой скидки
public class HolidayBonus : DiscountDecorator
{
    public HolidayBonus(IDiscount inner) : base(inner) { }

    public override string Name => $"{Inner.Name} + Holiday -10%";
    public override decimal Apply(decimal price) => Inner.Apply(price) * 0.9m;
}

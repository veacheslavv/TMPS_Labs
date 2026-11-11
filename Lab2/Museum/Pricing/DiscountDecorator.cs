using Museum.Abstractions;

namespace Museum.Pricing;

// Decorator Pattern (Lab 2): оборачивает другую скидку и сам тоже является скидкой,
// поэтому декораторы можно вкладывать друг в друга в любом порядке
public abstract class DiscountDecorator : IDiscount
{
    protected readonly IDiscount Inner;

    protected DiscountDecorator(IDiscount inner) => Inner = inner;

    public virtual string Name => Inner.Name;
    public virtual decimal Apply(decimal price) => Inner.Apply(price);
}

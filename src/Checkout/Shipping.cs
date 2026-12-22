namespace Checkout;

public sealed record ShippingRule(int Threshold, string Comparison)
{
    public void Validate()
    {
        if (Threshold is < 1 or > 100000 || Comparison is not (">" or ">="))
            throw new InvalidDataException("Expected a threshold of 1..100000 cents and > or >=.");
    }
}

public static class Shipping
{
    public static int Quote(int cents, ShippingRule? rule = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cents);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cents, 100000);
        if (rule is null) return 495;
        rule.Validate();
        bool free = rule.Comparison == ">=" ? cents >= rule.Threshold : cents > rule.Threshold;
        return free ? 0 : 495;
    }
}

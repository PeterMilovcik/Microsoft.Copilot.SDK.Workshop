using Checkout;

namespace Workshop.Tests;

public class RequirementTests
{
    [Theory]
    [InlineData(4999, 495)]
    [InlineData(5000, 0)]
    [InlineData(5001, 0)]
    public void ShippingPromise(int cents, int expected)
    {
        var proposed = new ShippingRule(5000, ">=");
        Assert.Equal(expected, Shipping.Quote(cents, proposed));
    }
}

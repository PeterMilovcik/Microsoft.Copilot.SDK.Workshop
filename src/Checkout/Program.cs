using Checkout;

if (args is not [var value] || !int.TryParse(value, out int cents) || cents is < 0 or > 100000)
{
    Console.Error.WriteLine("Usage: Checkout <subtotal in cents, 0..100000>");
    return 2;
}
Console.WriteLine($"Baseline shipping for {cents}: {Shipping.Quote(cents)} cents");
return 0;

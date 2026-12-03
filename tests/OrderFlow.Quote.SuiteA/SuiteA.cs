using System.Runtime.CompilerServices;
using OrderFlow.Domain;

namespace OrderFlow.Quote.SuiteA;

// Suite A over the quote engine. Each test should exercise an observable contract.

public class SuiteA_StructuralTests
{
    private static readonly QuoteRules Rules = new();

    private static List<OrderLine> Example1Lines() =>
    [
        new() { ProductName = "Standing desk", UnitPrice = 499m, Quantity = 2 },
        new() { ProductName = "Office chair", UnitPrice = 189m, Quantity = 1 },
        new() { ProductName = "Stapler", UnitPrice = 12.90m, Quantity = 1 },
        new() { ProductName = "Paper clip", UnitPrice = 0.10m, Quantity = 1 },
    ];

    [Fact]
    public void Promo_code_matching_ignores_case_and_surrounding_spaces()
    {
        var quote = Quoting.Calculate(Example1Lines(), CustomerTier.Regular, " welcome ", isFirstOrder: true, Rules);
        quote.Discount.Should().Be(180m);
    }

    [Fact]
    public void The_private_bonus_helper_gives_a_VIP_5_points()
    {
        decimal bonus = (decimal)Private("BonusFor").Invoke(null, [CustomerTier.VIP, Rules])!;

        bonus.Should().Be(0.05m);
    }

    [Fact]
    public void The_private_rounding_helper_rounds_half_a_cent_away_from_zero()
    {
        decimal rounded = (decimal)Private("Round").Invoke(null, [100.005m])!;

        rounded.Should().Be(100.01m);
    }

    [Fact]
    public void Parcels_are_computed_with_the_add_parcel_size_minus_one_formula()
    {
        string source = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "src", "OrderFlow.Domain", "Quoting.cs"));

        source.Should().Contain("return (totalQuantity + r.ParcelSize - 1) / r.ParcelSize;");
    }

    [Fact]
    public void The_message_for_a_quantity_out_of_range_is_exactly_as_written()
    {
        var lines = new List<OrderLine> { new() { ProductName = "Stapler", UnitPrice = 12.90m, Quantity = 0 } };

        Action act = () => Quoting.Calculate(lines, CustomerTier.Regular, null, isFirstOrder: false, Rules);

        act.Should().Throw<DomainException>().WithMessage("The quantity of Stapler must be between 1 and 100.");
    }

    [Fact]
    public void A_quote_prints_its_seven_amounts_in_order()
    {
        var lines = new List<OrderLine>
        {
            new() { ProductName = "Standing desk", UnitPrice = 499.00m, Quantity = 2 },
            new() { ProductName = "Office chair", UnitPrice = 189.00m, Quantity = 1 },
            new() { ProductName = "Stapler", UnitPrice = 12.90m, Quantity = 1 },
            new() { ProductName = "Paper clip", UnitPrice = 0.10m, Quantity = 1 },
        };

        OrderFlow.Domain.Quote quote = Quoting.Calculate(lines, CustomerTier.Regular, "WELCOME", isFirstOrder: true, Rules);

        quote.ToString().Should().Be(
            "Quote { Subtotal = 1200.00, Discount = 180.00, Net = 1020.00, Parcels = 1, Shipping = 50, Vat = 214.00, Total = 1284.00 }");
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}

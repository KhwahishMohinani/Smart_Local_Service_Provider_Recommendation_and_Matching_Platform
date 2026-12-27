namespace SmartService.Application.Catalogue;

public static class RateCardCalculator
{
    public const decimal CommissionPercent = 20m;

    public static RateCardBreakdown Calculate(decimal customerPrice)
    {
        var commissionAmount = decimal.Round(
            customerPrice * CommissionPercent / 100m,
            2,
            MidpointRounding.AwayFromZero);
        var partnerTakeHome = customerPrice - commissionAmount;

        return new RateCardBreakdown(
            customerPrice,
            CommissionPercent,
            commissionAmount,
            partnerTakeHome);
    }
}

public sealed record RateCardBreakdown(
    decimal CustomerPrice,
    decimal CommissionPercent,
    decimal CommissionAmount,
    decimal PartnerTakeHome);

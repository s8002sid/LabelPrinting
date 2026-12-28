using System;

namespace RateCalculator
{
    internal static class RateCalculation
    {
        public static decimal Calculate(decimal basePrice, decimal addition, decimal percentage)
        {
            if (basePrice < 0m)
                throw new ArgumentOutOfRangeException("basePrice", "Price cannot be negative.");
            if (addition < 0m)
                throw new ArgumentOutOfRangeException("addition", "Addition cannot be negative.");
            if (percentage < 0m)
                throw new ArgumentOutOfRangeException("percentage", "Percentage cannot be negative.");

            decimal amount = (basePrice + addition) * (1m + percentage / 100m);
            decimal rounded = Decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
            return Decimal.Ceiling(rounded / 5m) * 5m;
        }
    }
}

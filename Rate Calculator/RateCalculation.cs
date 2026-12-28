using System;

namespace RateCalculator
{
    internal static class RateCalculation
    {
        public static decimal Calculate(decimal basePrice, decimal addition, decimal percentage)
        {
            return Calculate(basePrice, addition, percentage, false);
        }

        public static decimal Calculate(decimal basePrice, decimal addition, decimal percentage, bool adjustEnding)
        {
            if (basePrice < 0m)
                throw new ArgumentOutOfRangeException("basePrice", "Price cannot be negative.");
            if (addition < 0m)
                throw new ArgumentOutOfRangeException("addition", "Addition cannot be negative.");
            if (percentage < 0m)
                throw new ArgumentOutOfRangeException("percentage", "Percentage cannot be negative.");

            decimal amount = (basePrice + addition) * (1m + percentage / 100m);
            decimal rounded = Decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
            if (adjustEnding && rounded % 100m == 99m)
                return rounded;
            if (adjustEnding && rounded > 100m)
            {
                decimal ending = rounded % 100m;
                if (ending < 10m)
                    return rounded - ending - 1m;
                if (ending >= 10m && ending <= 24m)
                    return rounded - ending + 25m;
            }
            decimal result = Decimal.Ceiling(rounded / 5m) * 5m;
            if (result >= 100m && result % 100m == 0m)
                return result - 1m;
            return result;
        }
    }
}

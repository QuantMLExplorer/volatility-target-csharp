using VolatilityEstimator.MarketData;

namespace VolatilityEstimator.SurfaceBuilders;

// À partir des cotations discrètes, construit une surface continue C(K, T) par interpolation bilinéaire.
// 1. Encadre T par deux échéances consécutives T₀ ≤ T ≤ T₁ (avec T₀ < T₁).
// 2. Sur chaque Tᵢ (i ∈ {0, 1}), encadre K par Kᵢ,₀ ≤ K ≤ Kᵢ,₁ et interpole en strike :
//      uᵢ       = (K - Kᵢ,₀) / (Kᵢ,₁ - Kᵢ,₀)
//      C(K, Tᵢ) = (1 - uᵢ) * C(Kᵢ,₀, Tᵢ) + uᵢ * C(Kᵢ,₁, Tᵢ)
// 3. Interpole ensuite en maturité entre les deux tranches :
//      w       = (T - T₀) / (T₁ - T₀)
//      C(K, T) = (1 - w) * C(K, T₀) + w * C(K, T₁)
public sealed class LinearInterpolationSurfaceBuilder : ICallPriceSurfaceBuilder
{
    private static int FindLowerIndex(double[] sortedValues, double value)
    {
        if (value < sortedValues[0] || value > sortedValues[^1])
            throw new ArgumentOutOfRangeException(nameof(value), value, "Valeur hors de la zone cotée.");

        int foundIndex = Array.BinarySearch(sortedValues, value);
        int lowerIndex = foundIndex >= 0 ? foundIndex : ~foundIndex - 1;
        return Math.Min(lowerIndex, sortedValues.Length - 2);
    }
    private static double InterpolateInStrike(double[] strikes, double[] prices, double strike)
    {
        int lowerStrike = FindLowerIndex(strikes, strike);
        int upperStrike = lowerStrike + 1;

        double weight = ComputeWeight(strikes[lowerStrike], strikes[upperStrike], strike);
        return (1 - weight) * prices[lowerStrike] + weight * prices[upperStrike];
    }

    private static double ComputeWeight(double lowerValue, double upperValue, double value)
        => (value - lowerValue) / (upperValue - lowerValue);

    public CallPriceFunction Build(CallMarketQuotes marketQuotes)
    {
        // Tableau : 1 ligne = 1 date d'expiration (triée),
        // contenant les cotations triées par strike croissant.
        var quotesByExpiry = marketQuotes.Quotes
            .GroupBy(quote => quote.ExpiryDate)
            .OrderBy(group => group.Key)
            .Select(group => group.OrderBy(quote => quote.Strike).ToArray())
            .ToArray();

        // Maturités en années (ordre croissant), alignées sur les lignes de quotesByExpiry
        double[] maturities = quotesByExpiry
            .Select(quotes => marketQuotes.MaturityInYears(quotes[0]))
            .ToArray();

        // tableau contenant directement le strike 
        double[][] strikesByExpiry = quotesByExpiry
            .Select(quotes => quotes.Select(quote => quote.Strike).ToArray())
            .ToArray();

        // tableau contenant directement le prices 
        double[][] pricesByExpiry = quotesByExpiry
            .Select(quotes => quotes.Select(quote => quote.CallPrice).ToArray())
            .ToArray();

        return (strike, maturity) =>
        {
            int lowerExpiry = FindLowerIndex(maturities, maturity);
            int upperExpiry = lowerExpiry + 1;

            double priceAtLowerExpiry = InterpolateInStrike(strikesByExpiry[lowerExpiry], pricesByExpiry[lowerExpiry], strike);
            double priceAtUpperExpiry = InterpolateInStrike(strikesByExpiry[upperExpiry], pricesByExpiry[upperExpiry], strike);

            double weight = ComputeWeight(maturities[lowerExpiry], maturities[upperExpiry], maturity);
            return (1 - weight) * priceAtLowerExpiry + weight * priceAtUpperExpiry;
        };
    }

}
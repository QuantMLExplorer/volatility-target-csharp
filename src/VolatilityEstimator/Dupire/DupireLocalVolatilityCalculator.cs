using VolatilityEstimator.SurfaceBuilders;

namespace VolatilityEstimator;

// Calcule la volatilité locale de Dupire σ_loc(K, T) par différences finies centrées
// à partir d'une surface de prix de calls C(K, T) (prix interpolé pour tout strike K et maturité T).
public sealed class DupireLocalVolatilityCalculator
{
    private readonly CallPriceFunction _surface;
    private readonly double _riskFreeRate;
    private readonly double _dividendYield;
    private readonly double _strikeStep;
    private readonly double _maturityStep;

    public DupireLocalVolatilityCalculator( CallPriceFunction surface, double riskFreeRate, double dividendYield, double strikeStep,  double maturityStep)
    {
        _surface = surface;
        _riskFreeRate = riskFreeRate;
        _dividendYield = dividendYield;
        _strikeStep = strikeStep;
        _maturityStep = maturityStep;
    }

    public double LocalVolatility(double strike, double maturity)
    {
        if (maturity <= 0)
            throw new ArgumentOutOfRangeException(nameof(maturity));
        if (maturity - _maturityStep <= 0)
            throw new ArgumentOutOfRangeException(nameof(maturity), "maturity doit être supérieur à maturityStep.");

        double price = _surface(strike, maturity);
        double priceStrikeUp = _surface(strike + _strikeStep, maturity);
        double priceStrikeDown = _surface(strike - _strikeStep, maturity);
        double priceMaturityUp = _surface(strike, maturity + _maturityStep);
        double priceMaturityDown = _surface(strike, maturity - _maturityStep);

        double dC_dK = (priceStrikeUp - priceStrikeDown) / (2.0 * _strikeStep);
        double d2C_dK2 = (priceStrikeUp - 2.0 * price + priceStrikeDown) / (_strikeStep * _strikeStep);
        double dC_dT = (priceMaturityUp - priceMaturityDown) / (2.0 * _maturityStep);

        // σ_loc²(K, T) = (∂C/∂T + (r - q)·K·∂C/∂K + q·C) / (0.5·K²·∂²C/∂K²)
        double numerator = dC_dT + (_riskFreeRate - _dividendYield) * strike * dC_dK + _dividendYield * price;
        double denominator = 0.5 * strike * strike * d2C_dK2;

        if (denominator <= 0 || numerator < 0)
            return double.NaN;

        return Math.Sqrt(numerator / denominator);
    }
}

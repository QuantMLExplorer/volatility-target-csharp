using VolatilityEstimator.MarketData;
using VolatilityEstimator.SurfaceBuilders;

namespace VolatilityEstimator;

// La volatilité locale σ_loc(K, T) décrit la volatilité instantanée implicite du marché en fonction du strike K et de la maturité T.
// Pour chaque date d'observation, on reconstruit la surface de prix de calls C(K, T) (prix d'un call pour tout K et T),
// puis on lit σ_loc(Spot, evaluationMaturity) ; T = 0 est exclu car la formule de Dupire n'y est pas définie.
public sealed class LocalVolatilityEstimator : IVolatilityEstimator
{
    private readonly CallMarketQuotes[] _marketQuotesByDate;     // Prix de calls observés sur le marché (+ spot), par date d'observation
    private readonly ICallPriceSurfaceBuilder _surfaceBuilder;   // Cotations discrètes -> surface C(K, T)
    private readonly double _riskFreeRate;                       // Taux sans risque annuel continu (r)
    private readonly double _dividendYield;                      // Rendement de dividende annuel continu (q)
    private readonly double _evaluationMaturity; 

    private readonly double _strikeStep;                         // Pas des différences finies en strike (dK)
    private readonly double _maturityStep;                       // Pas des différences finies en maturité (dT)

    public LocalVolatilityEstimator(CallMarketQuotes[] marketQuotesByDate, ICallPriceSurfaceBuilder surfaceBuilder, double riskFreeRate, double dividendYield,  double evaluationMaturity, double strikeStep, double maturityStep)
    {
        if (evaluationMaturity <= maturityStep)
            throw new ArgumentException("evaluationMaturity doit être supérieur à maturityStep.");

        _marketQuotesByDate = marketQuotesByDate;
        _surfaceBuilder = surfaceBuilder;
        _riskFreeRate = riskFreeRate;
        _dividendYield = dividendYield;
        _evaluationMaturity = evaluationMaturity;
        _strikeStep = strikeStep;
        _maturityStep = maturityStep;
    }

    // Retourne une volatilité locale par date d'observation, dans le même ordre que _marketQuotesByDate.
    public double[] Compute()
    {
        var result = new double[_marketQuotesByDate.Length];

        for (int i = 0; i < _marketQuotesByDate.Length; i++)
        {
            CallPriceFunction surface = _surfaceBuilder.Build(_marketQuotesByDate[i]);
            var calculator = new DupireLocalVolatilityCalculator(surface, _riskFreeRate, _dividendYield, _strikeStep, _maturityStep);

            result[i] = calculator.LocalVolatility(_marketQuotesByDate[i].Spot, _evaluationMaturity);
        }

        return result;
    }
}

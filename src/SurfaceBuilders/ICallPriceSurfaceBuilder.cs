using VolatilityEstimator.MarketData;

namespace VolatilityEstimator.SurfaceBuilders;

// À partir des cotations de marché, construit une surface de prix de calls :
// une fonction continue C(K, T) donnant le prix d'un call pour tout strike K et maturité T.
public interface ICallPriceSurfaceBuilder
{
    CallPriceFunction Build(CallMarketQuotes marketQuotes);
}

namespace VolatilityEstimator.MarketData;

// Prix d'un call observé à CallMarketQuotes.ObservationDate.
public sealed record CallQuote(double Strike, DateOnly ExpiryDate, double CallPrice);


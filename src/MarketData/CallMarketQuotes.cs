namespace VolatilityEstimator.MarketData;

// Prix de calls observés sur le marché à une date donnée, avec le spot du sous-jacent
public sealed record CallMarketQuotes(DateOnly ObservationDate, double Spot, IReadOnlyList<CallQuote> Quotes)
{
    public double MaturityInYears(CallQuote quote)
        => (quote.ExpiryDate.DayNumber - ObservationDate.DayNumber) / 365.0;
}





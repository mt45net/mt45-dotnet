using System;

namespace Mt45.Quotes;

public sealed record Quote
{
    public string Symbol { get; }
    public decimal Bid { get; }
    public decimal Ask { get; }
    public decimal Mid => Bid + Spread / 2m;
    public decimal Spread => Ask - Bid;

    public Quote(string symbol, decimal bid, decimal ask)
    {
        if (string.IsNullOrWhiteSpace(symbol) || symbol.Contains('\0'))
            throw new ArgumentException("A symbol is required", nameof(symbol));
        if (ask < bid)
            throw new ArgumentException("Crossed quote", nameof(ask));
        Symbol = symbol;
        Bid = bid;
        Ask = ask;
    }
}

public interface IQuoteSession : IDisposable
{
    void Connect(int timeoutMs);
    (double Bid, double Ask) Read(string symbol);
}

public static class Snapshot
{
    /// <summary>Owns a new session. Disposes it even when connect or read fails.</summary>
    public static Quote Take(IQuoteSession session, string symbol, int timeoutMs = 20000)
    {
        ArgumentNullException.ThrowIfNull(session);
        using (session)
        {
            if (timeoutMs <= 0) throw new ArgumentOutOfRangeException(nameof(timeoutMs));
            if (string.IsNullOrWhiteSpace(symbol) || symbol.Contains('\0'))
                throw new ArgumentException("Invalid symbol", nameof(symbol));
            session.Connect(timeoutMs);
            var (bid, ask) = session.Read(symbol);
            return new Quote(symbol, (decimal)bid, (decimal)ask);
        }
    }
}

using System;

namespace Mt45.Quotes;

internal static class SelfTests
{
    private sealed class Sample : IQuoteSession
    {
        internal int Timeout;
        internal int Disposals;
        internal bool FailConnect;
        internal bool FailRead;
        public void Connect(int timeoutMs)
        {
            Timeout = timeoutMs;
            if (FailConnect) throw new TimeoutException();
        }
        public (double Bid, double Ask) Read(string symbol) =>
            FailRead ? throw new TimeoutException() : (1.0842, 1.0844);
        public void Dispose() => Disposals++;
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Assertion failed");
    }

    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    internal static void Run()
    {
        var client = new Sample();
        var quote = Snapshot.Take(client, "EURUSD.a", 9000);
        Check(quote.Symbol == "EURUSD.a" && quote.Mid == 1.0843m && quote.Spread == 0.0002m);
        Check(client.Timeout == 9000 && client.Disposals == 1);
        Expect<ArgumentException>(() => new Quote("X", 3, 2));
        Expect<ArgumentException>(() => new Quote(" ", 1, 2));
        foreach (var failing in new[] { new Sample { FailConnect = true }, new Sample { FailRead = true } })
        {
            Expect<TimeoutException>(() => Snapshot.Take(failing, "X"));
            Check(failing.Disposals == 1);
        }
        var invalid = new Sample();
        Expect<ArgumentOutOfRangeException>(() => Snapshot.Take(invalid, "X", 0));
        Check(invalid.Disposals == 1 && invalid.Timeout == 0);
        Console.WriteLine("PASS: quote math, inputs, timeout and session cleanup");
    }
}

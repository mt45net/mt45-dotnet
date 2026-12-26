using System;
using System.Globalization;
using System.Text;
using System.Text.Json;
#if WITH_MT45
using Mt45DirectClient;
#endif

namespace Mt45.Quotes;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length == 0)
            {
                Print("fixture", new Quote("EURUSD", 1.0842m, 1.0844m));
                return 0;
            }
            if (args.Length == 1 && args[0] == "--test")
            {
                SelfTests.Run();
                return 0;
            }
            if (args.Length == 2 && args[0] == "--demo")
            {
#if WITH_MT45
                Print("broker", Snapshot.Take(new VendorSession(), args[1]));
                return 0;
#else
                Console.Error.WriteLine("Set MT45_SDK to the extracted SDK root and rebuild.");
                return 2;
#endif
            }
            Console.Error.WriteLine("Usage: dotnet run -- [--test | --demo SYMBOL]");
            return 2;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.GetType().Name +
                ": check build, SDK architecture, demo credentials and broker symbol.");
            return 1;
        }
    }

    private static void Print(string source, Quote q) =>
        Console.WriteLine(JsonSerializer.Serialize(new {
            source, symbol = q.Symbol, bid = q.Bid, ask = q.Ask, mid = q.Mid, spread = q.Spread
        }));
}

#if WITH_MT45
internal sealed class VendorSession : IQuoteSession
{
    private readonly Mt45NativeSession session;

    public VendorSession()
    {
        var platform = Required("MT45_PLATFORM").ToUpperInvariant();
        var login = ulong.Parse(Required("MT45_LOGIN"), CultureInfo.InvariantCulture);
        var host = Required("MT45_HOST");
        var port = int.Parse(Environment.GetEnvironmentVariable("MT45_PORT") ?? "443",
                             CultureInfo.InvariantCulture);
        if (platform is not ("MT4" or "MT5") || login == 0 || port is < 1 or > 65535)
            throw new ArgumentException("Invalid demo configuration");
        session = new Mt45NativeSession(platform, Secret("SDK license key"), login,
                                       Secret("Demo account password"), host, port);
    }

    private static string Required(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException(name);
        return value.Trim();
    }

    private static string Secret(string prompt)
    {
        if (Console.IsInputRedirected) throw new InvalidOperationException("Use a terminal");
        Console.Error.Write(prompt + ": ");
        var chars = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && chars.Length > 0) chars.Length--;
            else if (!char.IsControl(key.KeyChar)) chars.Append(key.KeyChar);
        }
        Console.Error.WriteLine();
        if (chars.Length == 0) throw new ArgumentException("Empty credential");
        return chars.ToString();
    }

    public void Connect(int timeoutMs) => session.Connect(timeoutMs);
    public (double Bid, double Ask) Read(string symbol) => session.GetQuote(symbol);
    public void Dispose() => session.Dispose();
}
#endif

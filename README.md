# MT4 and MT5 market data in C# · .NET 8

Use `Snapshot.Take` to read a broker quote into a decimal `Quote`. The example includes a disposable adapter for the [MT45.NET](https://mt45.net/) native SDK and a small test double. You can evaluate the output and cleanup behavior without the SDK.

[API guide](https://github.com/mt45net/mt45-sdk-docs/blob/main/API.md) · [Python equivalent](https://github.com/mt45net/mt45-python) · [中文指南](https://github.com/mt45net/mt45-sdk-docs/blob/main/README.zh-CN.md)

## Run without a broker

Install the .NET 8 SDK. Leave `MT45_SDK` unset for a stand-alone build.

```sh
git clone https://github.com/mt45net/mt45-dotnet.git
cd mt45-dotnet
dotnet run
dotnet run -- --test
```

```json
{"source":"fixture","symbol":"EURUSD","bid":1.0842,"ask":1.0844,"mid":1.0843,"spread":0.0002}
```

This synthetic snapshot can drive a dashboard unit test. `Mid` is the midpoint and `Spread` is ask minus bid in price units. Converting the SDK's doubles to decimals cannot recover precision already lost at the source.

## Connect to a demo server

Download [`Mt45Direct_SDK_v1.zip` (v4.21.1-LTS)](https://github.com/mt45net/mt45-sdk-docs/releases/latest/download/Mt45Direct_SDK_v1.zip) from [GitHub Releases](https://github.com/mt45net/mt45-sdk-docs/releases/latest) and request an evaluation key at [mt45.net](https://mt45.net/). Extract it outside this checkout. `MT45_SDK` must point to the directory containing `bindings` and the native folders. Only use a trusted SDK because its C# file is compiled into your local build.

**Windows x64 · PowerShell**

```powershell
$env:MT45_SDK = 'C:\SDK\MT45'
$env:MT45_PLATFORM = 'MT5'
$env:MT45_LOGIN = '12345678'
$env:MT45_HOST = 'demo.example.invalid'
$env:MT45_PORT = '443'
dotnet build -t:Rebuild
dotnet run --no-build -- --demo EURUSD
```

**Linux ARM64 · shell**

```sh
export MT45_SDK="$HOME/sdk/mt45"
export MT45_PLATFORM=MT4 MT45_LOGIN=12345678 MT45_HOST=demo.example.invalid
dotnet build -t:Rebuild
dotnet run --no-build -- --demo EURUSD
```

Replace the sample host and login with your demo server details. Verify the server and account yourself before connecting. The flag selects the broker adapter, it cannot verify account type. Enter the license and demo password at the hidden console prompts. Set `MT45_PORT` if your broker requires a port other than 443. A successful response has `source` set to `broker`.

## Integrate with your project

Use [Quotes.cs](Quotes.cs) as a small independent library. Implement `IQuoteSession` for another data source, or see the `VendorSession` adapter in [Program.cs](Program.cs).

```csharp
using Mt45.Quotes;

static decimal ReadSpread(IQuoteSession freshSession, string symbol)
{
    // Take connects and disposes the supplied fresh session.
    Quote q = Snapshot.Take(freshSession, symbol, timeoutMs: 20000);
    return q.Spread;
}
```

For polling, interact with the vendor binding directly. Keep a single session alive across reads and dispose it once. Only call the blocking methods off the UI thread. The example never submits or closes an order.

## How the build works

| Input | Behavior |
| --- | --- |
| `MT45_SDK` unset | No external reference. `--demo` returns exit code 2. |
| `MT45_SDK` set | The project links `bindings/csharp/Mt45NativeClient.cs` and copies the OS-specific native library to the output directory. |
| Changed SDK version or path | Clean output and rebuild. Use process architecture x64 on Windows or ARM64 on Linux. |

Do not publish `bin` or `obj`. The linked source and native binaries remain subject to the commercial SDK license. See [troubleshooting](https://github.com/mt45net/mt45-sdk-docs/blob/main/TROUBLESHOOTING.md) for loader errors, timeouts and symbol lookup problems. [Contact support](mailto:support@mt45.net).

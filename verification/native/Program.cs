using System;
using System.IO;
using System.Text.Json;

// Native comparison: the experimental managed copies on win-x64 behave exactly like the
// production libraries (browser branch inactive). CedarSharp resolves its pinned staging
// asset via CEDARSHARP_NATIVE_PATH (hash + manifest verified); DogwoodSharp resolves its asset
// from runtimes/win-x64/native beside the app (manifest + hash verified by the production code
// path). Both native directories are copied into the output directory at build time from the
// DogwoodNativeAssetDir / CedarNativeAssetDir properties (see docs/build.md); no machine-specific
// path is compiled into this runner.

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CEDARSHARP_NATIVE_PATH")))
{
    Environment.SetEnvironmentVariable("CEDARSHARP_NATIVE_PATH",
        Path.Combine(AppContext.BaseDirectory, "cedarsharp-native"));
}

var outPath = args.Length > 0 ? args[0] : "feas02-native-results.json";
var rep = Feas02.Scenario.Run(useGuard: true, rawDeep: 0, heapProbe: null);
File.WriteAllText(outPath, JsonSerializer.Serialize(rep.Results, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(rep.Text);
Console.WriteLine($"results written to {Path.GetFullPath(outPath)}");
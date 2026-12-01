using System.Text.Json;

// FEAS02 native comparison: the experimental managed copies on win-x64 behave exactly like the
// production libraries (browser branch inactive). CedarSharp resolves its pinned staging asset
// via CEDARSHARP_NATIVE_PATH (hash+manifest verified); DogwoodSharp via runtimes/win-x64/native
// beside the app (manifest+hash verified by the production code path).

Environment.SetEnvironmentVariable("CEDARSHARP_NATIVE_PATH",
    @"C:\Users\Laszlos\source\repos\CedarSharp\native\staging\win-x64\native");

var outPath = args.Length > 0 ? args[0] : "feas02-native-results.json";
var rep = Feas02.Scenario.Run(useGuard: true, rawDeep: 0, heapProbe: null);
File.WriteAllText(outPath, JsonSerializer.Serialize(rep.Results, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine(rep.Text);
Console.WriteLine($"results written to {Path.GetFullPath(outPath)}");

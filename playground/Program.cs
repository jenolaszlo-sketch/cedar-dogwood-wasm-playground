using CedarDogwoodPlayground;
using CedarDogwoodPlayground.Services;
using CedarSharp;
using DogwoodSharp;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<PlaygroundEngine>();

var host = builder.Build();

// The experimental managed bridges verify the shipped browser integrity manifest (and, in full
// mode, the served dotnet.native.wasm asset) relative to the app base URI. A repo-relative base
// href makes this work under a GitHub Pages project subpath as well as at a domain root.
var nav = host.Services.GetRequiredService<NavigationManager>();
CedarSharp.BrowserAssetIntegrity.BaseUriProvider = () => new Uri(nav.BaseUri);
DogwoodSharp.BrowserAssetIntegrity.BaseUriProvider = () => new Uri(nav.BaseUri);

await host.RunAsync();
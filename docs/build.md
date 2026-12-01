# Build and local execution

Everything the accepted feasibility result depends on is reproducible from this
repository. Build outputs, caches and the prebuilt static libraries are
deliberately not committed.

## 0. Toolchain

| Tool | Identity | Notes |
|---|---|---|
| .NET SDK | 10.0.401 | any 10.0.4xx SDK works |
| Rust (cedar bridge) | 1.94.0 | `cargo +1.94.0 build --release --target wasm32-unknown-emscripten --locked` |
| Rust (dogwood bridge) | 1.99.1 | `cargo +1.99.1 build --release --target wasm32-unknown-emscripten --locked` |
| Emscripten | 3.1.56 | provided by the .NET wasm SDK packs |

The two toolchains are pinned per bridge: rebuilding the cedar bridge with
1.99.1 would break the managed `ExpectedRust = "1.94.0"` identity check (see
`research-baseline/docs/FEAS02-README.md`, section F2).

## 1. Build the Rust static libraries (optional)

```powershell
cd research-baseline\native\cedar-native
cargo +1.94.0 build --release --target wasm32-unknown-emscripten --locked
# -> target\wasm32-unknown-emscripten\release\libcedarsharp_native.a

cd ..\dogwood-native
cargo +1.99.1 build --release --target wasm32-unknown-emscripten --locked
# -> target\wasm32-unknown-emscripten\release\libdogwoodsharp_bridge.a
```

Record the resulting SHA-256 values: they are written into the browser integrity
manifest by step 3 and must match what you build.

## 2. Publish the playground

```powershell
$env:NUGET_PACKAGES = "<your NuGet package cache>"
dotnet publish playground\CedarDogwoodPlayground.csproj -c Release `
  -p:CedarNativeStaticLib=<cedar staticlib path> `
  -p:DogwoodNativeStaticLib=<dogwood staticlib path> `
  -p:EmscriptenSdkToolsPath=<patched emsdk tools dir>\ `
  -o .\publish
```

Notes:

- `-p:EmscriptenSdkToolsPath` is **optional**. Supply it only if your wasm-opt
  rejects one of the flags the .NET wasm SDK passes (`--enable-bulk-memory-opt`
  on the bundled 3.1.56 toolchain is the known case). It must be passed as a
  global property: the workload pack assigns `EmscriptenSdkToolsPath` after the
  project body, so a project-file assignment cannot override it.
- A `local.build.props` file next to the root `Directory.Build.props` (gitignored)
  can carry the machine-specific defaults: `CedarNativeStaticLib`,
  `DogwoodNativeStaticLib`, `_CedarDogwoodEmsdkTools`, `DogwoodNativeAssetDir`,
  `CedarNativeAssetDir`.
- The app publishes ~41 MB of assets; the browser runtime module
  (`dotnet.native.<hash>.wasm`) is ~20.4 MB raw, ~3.7 MB brotli, ~5.9 MB gzip.

## 3. Post-publish: browser integrity manifest

The experimental bridges verify a shipped manifest and, in full mode, the served
runtime module before the first native call. Write it after every publish:

```powershell
pwsh research-baseline\tools\Write-IntegrityManifest.ps1 -Wwwroot .\publish\wwwroot
```

Without this step the bridges cannot start. The tool records the served wasm
hash, the pinned bridge identities and the staticlib provenance hashes.

## 4. Serve and use

```powershell
# root hosting
python research-baseline\tools\serve-root.py .\publish\wwwroot 5290
#   -> http://127.0.0.1:5290/

# GitHub-Pages-style subpath hosting (site-root must contain <subpath>/)
Copy-Item .\publish\wwwroot\* .\site\playground\ -Recurse -Force
python research-baseline\tools\serve_subpath.py .\site 5291 playground
#   -> http://127.0.0.1:5291/playground/
```

Any static file server works; both included servers negotiate precompressed
`.br`/`.gz` siblings and fall back to `index.html` for client routes.

## 5. Native comparison baseline (semantic verification)

```powershell
$env:CEDARSHARP_NATIVE_PATH = "<pinned cedar staging native dir>"   # or CedarNativeAssetDir
dotnet build verification\native\Feas02Native.csproj -c Release `
  -p:CedarNativeAssetDir=<cedar staging native dir> `
  -p:DogwoodNativeAssetDir=<pinned dogwood native asset dir> `
  -o .\native-run
dotnet .\native-run\Feas02Native.dll .\native-run\native-results.json
```

The native DLLs and their manifests are copied into the output directory by the
build; no machine-specific path is compiled in.

## 6. Browser verification

```powershell
# serve the published output, then:
node verification\browser\example-check.js http://127.0.0.1:5290 <outDir>
node verification\browser\screenshot.js    http://127.0.0.1:5290 <outDir>
node research-baseline\tools\probe-run.js   http://127.0.0.1:5290/verify 300000 <outLog>
node research-baseline\tools\compare-results.js <native-results.json> <browserLog>
```

`example-check.js` and `screenshot.js` require Playwright-core at
`D:/temp/pw/node_modules/playwright-core` and Chrome at its default Windows path
(edit the two paths at the top of the scripts for another machine). They are
verification tools; the application itself has no such dependency.

## What is intentionally not committed

- Build outputs (`bin/`, `obj/`, `publish/`) — reproducible.
- The two Rust static libraries (78 MB) — build products; identities are
  recorded in the integrity manifest and in
  `research-baseline/integrity/wasm-research-integrity.txt`.
- `local.build.props` — machine-specific, gitignored.
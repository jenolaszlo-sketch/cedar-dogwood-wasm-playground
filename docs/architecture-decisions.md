# Architecture decisions

`CEDAR-DOGWOOD-WASM-PLAYGROUND-01` — the standalone browser authorization
playground built on the accepted `CEDAR-DOGWOOD-WASM-FEAS-02` result.

## 1. Repository boundary

A **dedicated repository** (`jenolaszlo-sketch/cedar-dogwood-wasm-playground`)
was created rather than extending the canonical CedarSharp or DogwoodSharp
repositories. Rationale: the playground is a demonstration application, not core
library work; the core repositories are in maintenance mode after publication;
and an independent repository keeps the deployment story (static hosting under a
project subpath) separate from library releases. No canonical product source was
modified; the published packages and tags are untouched.

Layout:

```
playground/     the Blazor WebAssembly application (the deliverable)
src/            the experimental managed copies of CedarSharp, DogwoodSharp and
                DogwoodSharp.CedarSharp, plus the shared execution scenario
verification/   the native comparison runner and the browser verification tools
research-baseline/  the preserved WASM research evidence (documents, logs, native
                    Rust sources, tools, integrity record)
docs/           build, architecture and screenshot material
docs/screenshots/  captured screenshots of the running application
```

## 2. Published packages vs. pinned source

The published NuGet packages (`DogwoodSharp 0.1.0-preview.1`,
`DogwoodSharp.CedarSharp 0.1.0-experimental.1`) contain win-x64/linux-x64/osx-arm64
native images. They cannot be linked into a browser runtime, so the playground
uses the **experimental managed copies** from the accepted feasibility baseline,
whose only differences from canonical are the browser branch in each
`NativeBridge` and the browser asset-integrity classes. The public managed API is
unchanged. **Documented deviations from the accepted baseline:**

| Change | Reason |
|---|---|
| `InternalsVisibleTo` for `CedarDogwoodPlayground` added to the CedarSharp and DogwoodSharp experimental copies | the host must register the browser integrity asset fetcher before any bridge call |
| `Feas02Scenario.csproj` project-reference paths adjusted for the new layout | move only |
| `verification/native/Program.cs` no longer hardcodes a machine path; it uses `AppContext.BaseDirectory` and documented properties | portability of the committed baseline |

No implementation behaviour was altered, and no substitution was made silently:
the native bridges are the same accepted static libraries (SHA-256
`fa4b6984…` for cedar, `d62f466d…` for dogwood, recorded in the integrity
manifest).

## 3. Native integration

Both Rust bridges are statically linked into the browser runtime
(`NativeFileReference`) and their entry points are exported explicitly. Because
the wasm SDK builds the PInvoke table only from `[DllImport]` declarations, each
bridge carries private `[DllImport]` declarations for its own exports; a native
`NativeLibrary.Load` path is not used. The host prefetches the integrity manifest
and (in full mode) the fingerprinted runtime module asynchronously and hands the
bytes to the bridges through their synchronous seam — Mono wasm cannot block on
async waits.

## 4. Input handling and execution safety

- All user inputs pass the shared input guard (256 KiB per input, 64 bracket
  nesting depth, 64 JSON nesting depth) **before** any native call, because the
  upstream Cedar engine recurses without a depth limit and a wasm tab dies
  around ~500 nested parentheses.
- The guard is deliberately minimal and documented as such; it is not
  denial-of-service protection.
- Execution is single-threaded WebAssembly: no Web Worker or cancellation
  isolation is claimed. Typical requests finish in tens of milliseconds; the
  guard limits the pathological cases that would otherwise kill the tab.
- Diagnostic text is rendered as text only.

## 5. Verification architecture

- Semantic equivalence is checked by the **accepted 77-key browser-vs-native
  comparison**: the same shared scenario runs in the browser app (`/verify`) and
  on win-x64 (`verification/native`), and `compare-results.js` diffs the result
  maps (ignoring `env.*` timing/target keys). The playground's own examples are
  additionally executed in a real browser by `verification/browser`.
- Browser verification uses headless Chrome through Playwright-core; results,
  console/page errors, request URLs and resource metrics are recorded.
- Static hosting compatibility is verified with a GitHub-Pages-style subpath
  server and precompressed negotiation.

## 6. Differences from the published native packages

| Aspect | Published package | Browser build |
|---|---|---|
| Native asset | win-x64 / linux-x64 / osx-arm64 native images in the nupkg | `wasm32-unknown-emscripten` staticlibs linked into `dotnet.native.wasm` |
| Native resolution | RID-based filesystem lookup beside the app | statically linked PInvoke exports |
| Integrity | filesystem manifest + hash | shipped browser integrity manifest + served-wasm hash |
| Rust toolchain | production pinned build per RID | pinned 1.94.0 (cedar) / 1.99.1 (dogwood), lockfile enforced |

## 7. Known build-environment workaround

The .NET 10 wasm SDK bundles an Emscripten 3.1.56 toolchain whose `wasm-opt`
rejects `--enable-bulk-memory-opt`, a flag the SDK itself passes. The reference
build supplies a patched Emscripten tools directory via the
`-p:EmscriptenSdkToolsPath` global property. This is a build-environment
workaround, documented in `docs/build.md`; it does not change application
behaviour. A future SDK/Emscripten combination may not need it.
# Cedar / Dogwood Authorization Playground

> **Historical implementation — archived.** The canonical, deployed playground is
> **PolicySharp Playground**: <https://jenolaszlo-sketch.github.io/policy-playground/>
> (source: <https://github.com/jenolaszlo-sketch/policy-playground>). This repository
> is preserved for provenance. Its direct Cedar-vs-adapter comparison mode was
> reconciled into the canonical implementation.

A standalone, browser-based authorization playground: write Cedar policies or
schema-carrying Dogwood policy source, evaluate authorization requests, and
inspect the Cedar that Dogwood lowers to — entirely client-side.

Both the CedarSharp and DogwoodSharp native engines are compiled to
`wasm32-unknown-emscripten`, statically linked into the browser runtime, and
driven through their managed APIs. **All authorization computation happens in
your browser.** There is no backend API, database, user registration, API key,
external authorization service or analytics. Nothing you type is sent anywhere
unless you explicitly copy or export it.

> **Experimental technical demonstration.** This is not a security product, not a
> service, and not affiliated with or endorsed by the upstream Cedar or Dogwood
> projects. No production-readiness, security-certification or universal
> compatibility claim is made.

## What you can do

| Mode | Capabilities |
|---|---|
| **Cedar** | Editable policies, schema, entities, principal/action/resource and context; policy validation against a schema; policy checking (parse diagnostics); authorization evaluation with decision, determining policies and diagnostics. A clean allow, an *allow that contains evaluation errors*, an explicit deny and a failed operation are visibly different outcomes. |
| **Dogwood** | Editable Dogwood source and schema; parse, validate and lower to Cedar; the generated Cedar policy text and Cedar schema JSON are shown verbatim and are copyable; every lowered rule is mapped back to its Dogwood rule index. |
| **Compare** | Lower Dogwood to Cedar, evaluate the *same* request through the DogwoodSharp.CedarSharp adapter and directly against the lowered Cedar, and see whether the two agree. Disagreements are reported, never hidden, and agreement is stated per example, not as general language equivalence. |

The playground opens with a working example and explains each scenario. Ten
preconfigured scenarios cover resource ownership, role-based access, entity
hierarchy, explicit-deny precedence, context-dependent decisions, malformed
input handling, Dogwood-to-Cedar lowering, adapter fail-closed behavior,
allow-with-errors, and a Dogwood/Cedar agreement case.

## Screenshots

| Overview | Cedar mode |
|---|---|
| ![Overview](docs/screenshots/overview.png) | ![Cedar mode](docs/screenshots/cedar.png) |

| Dogwood mode | Comparison mode |
|---|---|
| ![Dogwood mode](docs/screenshots/dogwood.png) | ![Comparison mode](docs/screenshots/compare.png) |

Captured with headless Chrome against the published static output.

## Architecture

```
browser
  └── Blazor WebAssembly app (.NET 10)          playground/
        ├── CedarSharp managed wrapper          src/CedarSharp        (experimental copy, browser branch)
        ├── DogwoodSharp managed wrapper        src/DogwoodSharp       (experimental copy, browser branch)
        ├── DogwoodSharp.CedarSharp adapter     src/DogwoodSharp.CedarSharp
        └── shared execution scenario            src/Shared             (browser + native comparison)
              ├── libcedarsharp_native.a        wasm32-unknown-emscripten, Rust 1.94.0, --locked
              └── libdogwoodsharp_bridge.a      wasm32-unknown-emscripten, Rust 1.99.1, --locked
                   └── linked into dotnet.native.wasm at publish time
```

- Each Rust bridge is compiled for `wasm32-unknown-emscripten` with its own
  pinned toolchain and lockfile, then statically linked into the browser runtime
  as a `NativeFileReference`.
- The wasm SDK builds the PInvoke table only from `[DllImport]` attributes in
  the app's assemblies, so each bridge carries private `[DllImport]` declarations
  for its own exports; the browser path calls those directly.
- The host prefetches the shipped integrity manifest (and, in full mode, the
  served `dotnet.native.<hash>.wasm`) and hands the bytes to the bridges through
  their synchronous seam, because Mono wasm cannot block on async waits.
- `base href="./"` makes the published output host correctly both at a domain
  root and beneath a repository-name subpath (GitHub Pages project pages).

The experimental managed copies are preserved from the accepted feasibility
investigation (`CEDAR-DOGWOOD-WASM-RESEARCH-01` /
`CEDAR-DOGWOOD-WASM-FEAS-02`); their public API is unchanged. Two
friend-assembly entries were added so the playground host can reach the browser
integrity seam — no public API change. Differences from the published native
packages are documented in [`docs/architecture-decisions.md`](docs/architecture-decisions.md).

## Build and run locally

Prerequisites: .NET 10 SDK; the two Rust static libraries (or the pinned
toolchains to build them); optionally a patched Emscripten tools directory.

```powershell
# Full reproduction of the reference build (see docs/build.md for every option):
$env:NUGET_PACKAGES = "<your NuGet cache>"
dotnet publish playground\CedarDogwoodPlayground.csproj -c Release `
  -p:CedarNativeStaticLib=<path>\libcedarsharp_native.a `
  -p:DogwoodNativeStaticLib=<path>\libdogwoodsharp_bridge.a `
  -p:EmscriptenSdkToolsPath=<patched emsdk tools>\ `
  -o .\publish

# Post-publish step: ship the browser integrity manifest (provenance + asset hashes).
pwsh research-baseline\tools\Write-IntegrityManifest.ps1 -Wwwroot .\publish\wwwroot

# Serve statically (any static server works; the repo includes two):
python research-baseline\tools\serve-root.py .\publish\wwwroot 5290
#   -> http://127.0.0.1:5290/
```

The full step-by-step reproduction, including building both Rust bridges with
their pinned toolchains, is in [`docs/build.md`](docs/build.md).

## Verification

- **Semantic**: the accepted 77-key browser-vs-native result comparison is
  reproduced by the published application (`/verify` runs the shared scenario;
  `verification/native` produces the native baseline;
  `research-baseline/tools/compare-results.js` diffs them). Every bundled
  example is executed in a real browser by
  `verification/browser/example-check.js` and the rendered results are recorded.
- **Browser**: Chromium-based Chrome (headless, via Playwright-core) on every
  surface: startup, WASM initialization, all operations, example selection and
  reset, repeated execution, error recovery, console/page errors, and network
  activity (no backend authorization requests).
- **Static hosting**: verified through a GitHub-Pages-style subpath server with
  precompressed negotiation, base-path handling and SPA fallback.

Raw results are in [`docs/reviews/cedar-dogwood-wasm-playground-01/`](docs/reviews/cedar-dogwood-wasm-playground-01/).

## Toolchain and dependency identities

| Component | Identity |
|---|---|
| .NET SDK | 10.0.401 (research used the 10.0.15 runtime) |
| Blazor WebAssembly | `Microsoft.AspNetCore.Components.WebAssembly` 10.0.12 |
| WASM SDK pack | `Microsoft.NET.Sdk.WebAssembly.Pack` 10.0.15 |
| Emscripten | 3.1.56 (SDK-provided, with a local patched `wasm-opt`; see build notes) |
| CedarSharp bridge | Rust 1.94.0, Cedar 4.13.0 (language 4.5), ABI 1, `--locked` |
| DogwoodSharp bridge | Rust 1.99.1, Dogwood 1.1.2 @ `929f49e7`, Cedar 4.11.0, ABI 1, `--locked` |
| Browser verification | Playwright-core + headless Chrome |

## Privacy and local execution model

- All inputs stay in the browser. No network request other than the app's own
  static assets (and the integrity manifest/wasm the bridges verify) is made.
- User-controlled diagnostic text is rendered as text, never as HTML or script;
  no `eval` of user input, no dynamic code execution.
- Input guards reject oversized text and syntactically deep inputs **before**
  any native call: the upstream Cedar engine recurses without a depth limit and
  a wasm tab dies around ~500 nested parentheses. The guards are deliberately
  not comprehensive denial-of-service protection (wide-but-shallow expressions,
  large entity graphs and many-request exhaustion are not covered); the stated
  limits (256 KiB per input, 64 bracket depth, 64 JSON depth) are enforcement,
  not a security guarantee.
- Blazor WebAssembly runs single-threaded: an expensive authorization request
  blocks the UI thread for its duration. No Web Worker isolation is claimed.
  Typical evaluated requests complete in tens of milliseconds (see the
  performance measurements in the evidence package); a pathological input can
  still freeze the tab, which is why the input guards exist.

## Known limitations

- Only the documented capabilities are exposed; nothing is claimed beyond what
  the underlying libraries implement.
- The comparison mode demonstrates agreement or disagreement **per example**.
- Symbol packages, NativeAOT, offline/PWA operation, and policy persistence are
  out of scope.
- The Emscripten tools patch is a local build-environment workaround for a
  wasm-opt/emscripten flag mismatch; it is documented, not hidden.

## Relationship to CedarSharp and DogwoodSharp

The playground consumes the accepted experimental copies of those libraries
preserved in `src/`. The canonical repositories are unchanged by this project;
the published NuGet packages (`DogwoodSharp 0.1.0-preview.1`,
`DogwoodSharp.CedarSharp 0.1.0-experimental.1`) are the native (non-browser)
packages and cannot be linked into wasm, which is why the pinned source is used.

## Licensing and third-party attribution

This repository: Apache License 2.0 (see [`LICENSE`](LICENSE)).

Third-party components and their licences:

| Component | Licence |
|---|---|
| [Cedar](https://cedarpolicy.com/) (upstream policy engine) | Apache-2.0 |
| Rust crates in the pinned lockfiles (`cedar-policy` 4.13.0, `rhai`, `psm`, …) | as per each crate (MIT/Apache-2.0) |
| .NET runtime, Blazor WebAssembly, Emscripten toolchain | as per their respective licences |

The full third-party notices shipped with the CedarSharp native assets are
preserved in the research baseline
(`research-baseline/integrity/wasm-research-integrity.txt` records the whole
workspace). See [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

## Static hosting preparation

The published output is a static file set. For GitHub Pages project hosting,
publish `wwwroot` beneath the repository-name subpath; `base href="./"` handles
both root and subpath hosting, and the build emits brotli and gzip siblings for
precompressed negotiation. No public deployment is performed by this repository;
deployment is a separate commission (`CEDAR-DOGWOOD-WASM-DEPLOY-01`).
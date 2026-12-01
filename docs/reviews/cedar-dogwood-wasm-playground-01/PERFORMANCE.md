# CEDAR-DOGWOOD-WASM-PLAYGROUND-01 — Performance characterization

Date: 2026-12-01
Commission: `CEDAR-DOGWOOD-WASM-PLAYGROUND-01`

**These are observations, not production performance guarantees.** Environment:
headless Google Chrome (Playwright-core), Windows x64, local static file server
on loopback, .NET 10.0.401 SDK, Emscripten 3.1.56 (patched wasm-opt), Rust
1.94.0/1.99.1 bridges, published Release build. Timing comes from the browser's
own `performance` API; wall-clock values include loopback server latency.

## 1. Application size

| Measure | Value |
|---|---|
| Published `wwwroot` total (all files) | 43 171 951 B (41.2 MB, 163 files) |
| Uncompressed assets served (no precompression) | 28 415 305 B |
| Browser runtime module `dotnet.native.<hash>.wasm` | 21 397 202 B raw |
| … brotli | 3 838 626 B |
| … gzip | 6 218 339 B |
| App assembly `CedarDogwoodPlayground.<hash>.wasm` | 125 205 B |
| Total transfer with precompressed negotiation (subpath run) | 9 271 622 B (includes the integrity re-hash fetch of the runtime module, 3 838 926 B) |

## 2. Startup

| Measure | Value |
|---|---|
| HTML document load (`responseStart` → `load`) | 63 ms (loopback, 1 079 B) |
| Page initialization through the full scenario prefetch | `env.pageInitMs` = 1 428 ms |
| Full shared scenario (both engines, all operations) | `env.totalMs` = 1 423 ms (browser); 576 ms (native win-x64) |

## 3. Execution

| Measure | Browser | Native (win-x64) |
|---|---|---|
| Interleaved calls, per-library average | cedar 0.300 ms, dogwood 0.811 ms, adapter 1.733 ms | cedar 0.063 ms, dogwood 0.316 ms, adapter 0.335 ms |
| Repeated authorization: 400 calls total | 266.2 ms (0.666 ms/call) | 77.4 ms (0.194 ms/call) |
| Single Cedar authorize from the UI | ~35 ms (includes UI round trip) | — |
| Dogwood lower to Cedar from the UI | ~71 ms | — |
| Comparison (lower + adapter + direct Cedar) | ~140 ms | — |
| JavaScript heap delta after 400 calls | +1 221 855 B | — |
| Managed heap delta after 400 calls | +1 760 B | — |
| JS heap in use after the run | 8 002 022 B | — |

## 4. Interpretation

- First execution after startup pays runtime warm-up; the UI-measured single
  calls (~35 ms) include Blazor rendering, while the in-process averages
  (sub-millisecond) measure the engines alone.
- Repeated execution is stable and does not leak managed memory in the observed
  window (managed delta 1 760 B over 400 calls); the JS heap delta is dominated
  by interop marshalling buffers.
- Deep-input behaviour: Dogwood parses deep input gracefully (its own depth-32
  diagnostic) while raw Cedar recursion without the guard kills the wasm tab
  around ~500 nested parentheses; the input guards exist for exactly this reason
  and are documented, not claimed away.

No optimization program was initiated: no measured behaviour prevents practical
demonstration.
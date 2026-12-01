# CEDAR-DOGWOOD-WASM-PLAYGROUND-01 — Terminal report

Date: 2026-12-01
Commission: `CEDAR-DOGWOOD-WASM-PLAYGROUND-01`

## 1. Terminal disposition

**A — PLAYGROUND IMPLEMENTED AND VERIFIED; READY FOR STATIC DEPLOYMENT.**

A working, standalone, browser-based authorization playground was implemented on
the accepted WASM feasibility architecture, every bundled example was verified by
actual browser execution, the accepted 77-key browser-vs-native result was
reproduced by the published application, static hosting compatibility was
established (subpath hosting, case-exact assets, precompressed negotiation), the
WASM research baseline is remotely recoverable, and all qualifications are
documented.

Supporting records: `VERIFICATION-MATRIX.md`, `PERFORMANCE.md`,
`RESEARCH-BASELINE-PRESERVATION.md`, `RETAINED-QUALIFICATIONS.md`,
`docs/architecture-decisions.md`, `docs/build.md`, `README.md`.

## 2. What was built

| Deliverable | Location |
|---|---|
| Standalone playground source | `playground/` (Blazor WebAssembly, .NET 10) |
| Experimental managed copies + shared scenario | `src/` |
| Native comparison runner and browser verification tools | `verification/` |
| Remotely recoverable WASM research baseline | `research-baseline/` |
| Example fixtures (10 scenarios, editable + expected outcomes) | `playground/Services/Examples.cs` |
| Working static application output | publish recipe in `docs/build.md`; verified output sizes in `PERFORMANCE.md` |
| Automated semantic tests | `/verify` scenario + `verification/native` + `compare-results.js` |
| Automated browser tests | `verification/browser/example-check.js`, `verification/browser/screenshot.js` |
| Dependency and licence inventory | `THIRD-PARTY-NOTICES.md`, README |
| Performance measurements | `PERFORMANCE.md` |
| Screenshots | `docs/screenshots/*.png` (5 surfaces) |
| README and reproduction instructions | `README.md`, `docs/build.md` |
| GitHub Pages deployment readiness | `VERIFICATION-MATRIX.md` §3; deployment itself deferred to `CEDAR-DOGWOOD-WASM-DEPLOY-01` |

## 3. Architecture implemented

Blazor WebAssembly on .NET 10; CedarSharp authorization/validation and
DogwoodSharp parsing/validation/lowering through the schema-carrying
DogwoodSharp.CedarSharp adapter; both Rust bridges compiled for
`wasm32-unknown-emscripten` on their pinned toolchains (1.94.0 / 1.99.1) and
statically linked into the browser runtime; all authorization computation local
to the browser. Modes: Cedar, Dogwood, Compare. No backend API, database,
registration, API key, external authorization service, analytics or remote
processing. Repository boundary: a dedicated new repository; the canonical
CedarSharp and DogwoodSharp repositories are unchanged.

## 4. Verification summary

- **Semantic**: the accepted 77-key browser-vs-native comparison **reproduced
  with ALL MATCH** against an independently established native baseline, on the
  published application. All 10 bundled examples executed in a real browser
  matched their stated expected outcomes (including the clean-allow vs
  allow-with-errors distinction, engine parse diagnostics, guard rejection,
  adapter fail-closed behaviour, and an honest disagreement report).
- **Browser**: Chromium-based headless Chrome on all five surfaces; WASM
  initialization, all operations, example selection/reset, repeated execution,
  error recovery, no console/page errors, and no backend authorization requests
  (54 same-origin requests only).
- **Static hosting**: GitHub-Pages-style subpath hosting verified (0 errors, all
  requests under the subpath, case-exact asset resolution, SPA fallback,
  precompressed negotiation).
- **Research preservation**: baseline established before any prototype change,
  credential-scanned, committed and pushed; the original workspace untouched.

## 5. Remote recoverability

The repository `jenolaszlo-sketch/cedar-dogwood-wasm-playground` was cloned
independently and its content verified: source, verification tools, research
baseline, documentation, screenshots and this evidence package are all present
and byte-identical to the canonical working copy.

## 6. Prohibitions honoured

No canonical CedarSharp/DogwoodSharp product source was modified; no new package
version or publication; no change to existing releases or tags; no publication
journal change; no semantic verification weakening (the accepted 77-key baseline
was reproduced, not relaxed); no fabricated results and no substituted
authorization engine (the same accepted static libraries are used); no backend
hosting dependency; no public deployment; no destructive modification of the
original research workspace; no unrelated repository change; no speculative
feature expansion; no new development branch or worktree.

## 7. Next commission

`CEDAR-DOGWOOD-WASM-DEPLOY-01` (GitHub Pages configuration, public deployment
and independent verification of the deployed application) requires separate owner
authorization.
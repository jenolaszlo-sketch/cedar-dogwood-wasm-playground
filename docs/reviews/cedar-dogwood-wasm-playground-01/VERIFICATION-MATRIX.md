# CEDAR-DOGWOOD-WASM-PLAYGROUND-01 — Verification matrix

Date: 2026-12-01
Commission: `CEDAR-DOGWOOD-WASM-PLAYGROUND-01`

## 1. Semantic verification

### 1.1 Accepted 77-key baseline reproduction

The accepted browser-vs-native comparison was reproduced against the **published
playground application**, not against the research prototype:

| Item | Value |
|---|---|
| Native baseline | `verification/native` on win-x64, pinned staging assets (cedar staging dir + DogwoodSharp 1.1.2 native asset) |
| Browser run | the published static output, `/verify` page (the shared scenario) |
| Comparator | `research-baseline/tools/compare-results.js` (`env.*` keys ignored) |
| Result | **77 keys compared: ALL MATCH** |
| Evidence | `evidence/native/native-results.json`, `evidence/browser/verify-page.log`, `evidence/browser/77-key-comparison.txt` |

No baseline case was dropped or justified away: all 77 comparable keys matched.

### 1.2 Bundled examples against expected results

Every bundled example was executed in a real browser (headless Chrome) by
`verification/browser/example-check.js`, which loads each example through the
application UI, clicks the example's operation, and captures the rendered result
panels.

| Example | Expected (as stated in the UI) | Observed | Match |
|---|---|---|---|
| ownership | Allow for alice (clean); Deny for bob | ALLOW, clean, determining `policy0` | yes |
| roles | Allow for alice; Deny for bob | ALLOW, determining `policy0` | yes |
| hierarchy | Allow for report (in folder); Deny for loose | ALLOW, determining `policy0` | yes |
| deny-overrides | Deny; the forbid is the determining policy | DENY, determining `policy1` | yes |
| context | Allow for `count=5`; Deny for `count=1` | ALLOW, clean, determining `policy0` | yes |
| invalid-policy | engine parse diagnostic (unexpected token `}`) | OPERATION FAILED, 1 diagnostic: `failed to parse policies from string: unexpected token \`}\`` | yes |
| allow-with-errors | Allow with policy errors, not a clean allow | ALLOW (WITH ERRORS), `policy policy1: record does not have the attribute \`missing\`` | yes |
| malformed-input | rejected by the input guard before any native call | REJECTED BEFORE EVALUATION (JSON depth/shape check) | yes |
| lowering | 2 policies parsed; validation passed; 2 rules exported with generated Cedar | PARSED + LOWERED, rules `#0 -> policy_0`, `#1 -> policy_1`, generated Cedar policy text and schema JSON present | yes |
| fail-closed | adapter operation failed (fail-closed); direct Cedar Allow; DISAGREE reported | DISAGREE — adapter `operation failed at SchemaOrRequestValidation`, direct Cedar `Allow` | yes |
| agreement | adapter Allow (clean); direct Cedar Allow; AGREE | AGREE | yes |

Raw captures: `evidence/examples/<id>.txt` (one file per example, with the URL,
button, any errors, and the rendered result panels).

### 1.3 Additional semantic properties (from the 77-key run)

Repeated and interleaved execution (51 interleaved calls across both engines and
400 repeated authorization calls): all succeeded (`interleave.allOk`,
`repeat.allOk`). Malformed input and error containment: engine-level parse
failures, malformed entity JSON, oversized context and unpaired surrogates each
produced an error result, never an Allow; both modules remained alive after the
guard rejections (`guard.afterRejections.modulesAlive`). Clean-allow vs
allow-with-errors: `cedar.allowWithErrors.cleanAllow=false` with
`policyErrorCount=1` while `cedar.allow.cleanAllow=true`. Adapter fail-closed:
`adapter.malformedContext.operationFailed=true` at `RequestConstruction` with
`authorized=false`.

## 2. Browser verification

- Browser: Chromium-based Google Chrome (headless, via Playwright-core), Windows x64.
- Surfaces exercised: overview, Cedar, Dogwood, Compare, Verify (the verification run).
- Verified: application startup, WASM initialization (both bridges loaded, ABI 1
  each), all example operations, example selection and reset behaviour, repeated
  execution, error recovery, console/page errors (**none recorded on any
  surface**), and network activity (**54 requests in the root-host run, all to
  the app's own origin; no backend authorization request**).
- Resource metrics (transfer sizes, durations, navigation timing, JS heap) are
  recorded in `evidence/browser/verify-page.log` and `evidence/browser/surfaces.txt`.
- **Firefox and WebKit/Safari were not available on the verification machine**;
  no claim is made for them. Only Chromium-based execution is demonstrated.
- Screenshots of every surface: `docs/screenshots/*.png` (also referenced by the
  README).

## 3. Static hosting compatibility

- Hosted under a repository-name subpath (`/playground/`) with a
  GitHub-Pages-style static server that negotiates precompressed `.br`/`.gz`
  siblings and falls back to `index.html` for client routes.
- Verified: startup under the subpath, base-path handling (repo-relative
  `base href="./"`), static asset resolution, WASM loading, the full scenario
  run under the subpath, page refresh and client-route navigation, and
  case-exact asset paths (every referenced asset resolves byte-exactly on disk;
  the only non-file request is the SPA route itself).
- Verified absence of development-machine dependencies (no absolute paths in the
  published output) and absence of any server-side runtime requirement (static
  files only).
- Evidence: `evidence/hosting/subpath-verify.log` (0 errors, 54 requests, all
  under the subpath).
- **No public GitHub Pages deployment was performed** (deferred to
  `CEDAR-DOGWOOD-WASM-DEPLOY-01`).

## 4. Reproducibility

- Build and verification commands: `docs/build.md`.
- The published output used for all verification above is reproducible from this
  repository with the pinned toolchains; the runtime module hash was stable
  across rebuilds (`f7050c7d…`).
- The browser integrity manifest (`provenance` section) records the exact
  staticlib hashes and build commands used.
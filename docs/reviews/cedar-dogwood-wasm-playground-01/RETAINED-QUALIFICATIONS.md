# CEDAR-DOGWOOD-WASM-PLAYGROUND-01 — Retained qualifications

Date: 2026-12-01
Commission: `CEDAR-DOGWOOD-WASM-PLAYGROUND-01`

## 1. Browser coverage

Only Chromium-based Chrome (headless) was exercised. **Firefox and WebKit/Safari
were not available on the verification machine**, so no cross-browser claim is
made. The application uses standard Blazor WebAssembly and Emscripten output, but
"works in Firefox/Safari" is unverified by this commission.

## 2. Execution isolation

Blazor WebAssembly runs single-threaded. No Web Worker, cancellation or other
isolation mechanism is implemented or claimed. An expensive authorization request
blocks the UI thread; the input guards bound the known pathological case
(unbounded native recursion) but are not denial-of-service protection. This is
documented in the README's "Privacy and local execution model" section.

## 3. Comparison semantics

The comparison mode reports agreement or disagreement **per example**. Two
examples are bundled: one agrees, one disagrees (a schema-invalid request that
the adapter refuses and raw Cedar answers with a policy error). No general
language-equivalence claim is made or implied.

## 4. Build-environment workaround

The reference build requires a patched Emscripten tools directory to work around
a wasm-opt/emscripten flag mismatch in the .NET 10 wasm SDK packs. It is
documented in `docs/build.md` and passed as a global property; a fresh machine
with a matching SDK/Emscripten combination may not need it. This is a
build-environment qualification, not an application behaviour difference.

## 5. Experimental status

The playground is an experimental technical demonstration. It is not a security
product, has no security certification, and does not claim production readiness
or universal compatibility. The underlying product qualifications
(experimental CedarSharp adapter, native provenance limits, supported matrix)
are inherited unchanged from the DogwoodSharp release notes.

## 6. Deferred scope (unchanged)

Temporal authorization, policy persistence, graph-based authorization auditing,
MiniGraph/LatticeDB integration, reverse authorization queries, managed
reimplementation of Cedar or Dogwood, multi-user functionality, backend
services, AI-assisted policy generation, core library changes and public GitHub
Pages deployment are all out of scope. Deployment is the separate
`CEDAR-DOGWOOD-WASM-DEPLOY-01` commission.
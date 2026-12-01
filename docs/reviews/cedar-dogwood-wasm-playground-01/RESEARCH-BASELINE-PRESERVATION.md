# CEDAR-DOGWOOD-WASM-PLAYGROUND-01 — WASM research baseline preservation

Date: 2026-12-01
Commission: `CEDAR-DOGWOOD-WASM-PLAYGROUND-01`

## 1. Why

The complete local research workspace
(`C:\Users\Laszlos\source\repos\CedarDogwoodWasmResearch-01`, 7 407 files,
805 MB) had no remote recoverability. Before any prototype was modified or
repurposed, a remotely recoverable baseline had to be established.

## 2. Integrity record verified first

The integrity record produced by `DOGWOOD-SHARP-CONSOLIDATION-01`
(`evidence/wasm-research-integrity/wasm-research-integrity.txt`, 275 hashed
authoritative files) was re-read and used as the inclusion list for this baseline.

## 3. What was preserved here

| Material | Location in this repository |
|---|---|
| Research and FEAS-02 documents (10 reports + the FEAS-02 README) | `research-baseline/docs/` |
| All 80 build/publish/browser/diff logs, verbatim | `research-baseline/logs/` |
| Rust native bridge sources with lockfiles (cedar-native 1.94.0, dogwood-native 1.99.1) | `research-baseline/native/` |
| FEAS-02 verification tools (integrity manifest writer, subpath server, Chrome probe, result comparator) | `research-baseline/tools/` |
| Native comparison baseline source | `research-baseline/native-baseline/` |
| Original workspace integrity record | `research-baseline/integrity/wasm-research-integrity.txt` |
| Experimental managed copies used by the playground | `src/` |
| Shared execution scenario (identical code in browser and native) | `src/Shared/` |

## 4. What was deliberately excluded

- Reproducible Blazor/Rust build outputs (`bin/`, `obj/`, `target/` trees).
- The two prebuilt `.a` static libraries (78 MB) — build products whose exact
  rebuild commands and identities are documented in `docs/build.md` and recorded
  in the integrity manifest.
- Dependency caches and `node_modules`.

## 5. Pre-commit review for credentials and machine-specific information

All 137 committed baseline files were scanned for credential patterns
(`ghp_`, `AKIA`, `BEGIN … PRIVATE KEY`, `"password": "…"`), API keys, tokens and
secrets: **none found**. The only sensitive-looking match is a Cedar schema
attribute literally named `secret` in the shared scenario — a policy attribute
name, not a credential. The preserved logs contain the research workspace path
(`C:\Users\Laszlos\…`); this is the owner's own machine path, is consistent with
the public GitHub account, and is preserved verbatim to keep the evidence
authentic (editing it would invalidate the recorded hashes).

## 6. Recoverability verified

The baseline was committed and pushed to `origin/main` of this repository and
independently retrieved from the remote (see `TERMINAL-REPORT.md` §5). The
original research workspace was **not modified or deleted** during this
commission.
# WASM research baseline (preserved)

This directory preserves the authoritative material from the accepted WASM
feasibility investigations, so the demonstrated result is reproducible without
the original 805 MB research workspace.

Contents:

- `docs/` — the research and FEAS-02 reports, evidence index, toolchain
  inventory, compatibility findings, upstream stack-exhaustion analysis and the
  reproduction instructions.
- `logs/` — the complete build, publish, browser and diff logs, preserved
  verbatim. They contain the research workspace path (`C:\Users\Laszlos\...`)
  and compiler/output text only: no credentials, secrets or private data were
  found in the review performed before committing (see
  `docs/reviews/cedar-dogwood-wasm-playground-01/`).
- `native/` — the two Rust native bridge sources (`cedar-native`, pinned Rust
  1.94.0; `dogwood-native`, pinned Rust 1.99.1) including their lockfiles.
- `tools/` — the post-publish integrity manifest writer, the GitHub-Pages-style
  subpath static server, the Chrome probe runner and the browser-vs-native
  result comparator.
- `native-baseline/` — the win-x64 native comparison baseline source.
- `integrity/wasm-research-integrity.txt` — the SHA-256 integrity record of the
  original research workspace (275 authoritative files), recorded during
  `DOGWOOD-SHARP-CONSOLIDATION-01`.

Excluded from this baseline (reproducible, not authoritative): Blazor and Rust
build output trees, `obj/`/`bin/`, the prebuilt `.a` static libraries (78 MB,
built by the pinned toolchains — see `docs/build.md` for their identities and
reproduction), and dependency caches.

Everything here is evidence material from
`CEDAR-DOGWOOD-WASM-RESEARCH-01` and `CEDAR-DOGWOOD-WASM-FEAS-02`; it is not
project documentation for this playground. The playground's own documentation is
the repository root `README.md`.
# Third-party notices

This project bundles or links third-party components under their own licences.
Nothing here replaces or overrides those licences.

## Upstream Cedar

The Cedar policy engine (cedar-policy, cedar-policy-core, cedar-policy-formatter
and related crates, version 4.13.0) is

    Copyright Cedar Contributors
    Licensed under the Apache License, Version 2.0.

## Rust crates

The `wasm32-unknown-emscripten` static libraries are built from the pinned
lockfiles preserved in `research-baseline/native/cedar-native/Cargo.lock` and
`research-baseline/native/dogwood-native/Cargo.lock`. Their transitive
dependencies (including `rhai`, `psm`, `stacker`, `ahash`, `serde`,
`pest`/`pest_derive` and others) are licensed by their respective authors under
MIT or Apache-2.0 terms; consult each crate's distribution for its licence text.
The upstream `dogwood-language` / `dogwood-syntax` git sources pinned at
`929f49e7305534ac61ef06cf8e47269c596dc851` are part of the DogwoodSharp bridge
and follow that project's licence.

## .NET and toolchain components

- .NET runtime, ASP.NET Core and Blazor WebAssembly (MIT, © Microsoft Corporation)
- Emscripten toolchain (MIT, © Emscripten contributors) — used only as a build tool
- LLVM/wasm-opt (Apache-2.0 with LLVM exceptions) — used only as a build tool

## Project licences

- This repository: Apache-2.0 (`LICENSE`)
- The experimental CedarSharp and DogwoodSharp managed copies in `src/`:
  Apache-2.0, inheriting from their canonical repositories
  (`jenolaszlo-sketch/cedar-sharp`, `jenolaszlo-sketch/dogwood-sharp`)

## Attribution requirement

This project is an independent technical demonstration. It is not affiliated
with, endorsed by, or a redistribution of the upstream Cedar project; Cedar is
used as a linked dependency under Apache-2.0.
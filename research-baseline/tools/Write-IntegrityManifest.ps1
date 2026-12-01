# FEAS02 post-publish step: writes wwwroot/feas02-native-integrity.json.
# - "assets": SHA-256 of the served _framework/dotnet.native.wasm (verified in the browser).
# - per-bridge sections: the pinned identity fields (checked by the experimental bridges with
#   the same logic as the filesystem manifests; dogwood section keeps the exact production shape).
# - "provenance": SHA-256 of the cargo-built staticlibs and the exact build commands, so the
#   actual compilers (1.94.0 / 1.99.1) and locked dependency graphs are recorded, never hidden.
param(
    [Parameter(Mandatory = $true)] [string] $Wwwroot,
    [string] $CedarStaticlib = "D:\temp\cdw-cedar-target\wasm32-unknown-emscripten\release\libcedarsharp_native.a",
    [string] $DogwoodStaticlib = "D:\temp\cdw-dogwood-target\wasm32-unknown-emscripten\release\libdogwoodsharp_bridge.a"
)

$ErrorActionPreference = "Stop"

function Get-Sha256Hex([string] $Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $fs = [System.IO.File]::OpenRead($Path)
        try { return ([System.BitConverter]::ToString($sha.ComputeHash($fs))).Replace("-", "").ToLowerInvariant() }
        finally { $fs.Dispose() }
    }
    finally { $sha.Dispose() }
}

# The publish fingerprints the runtime module (dotnet.native.<hash>.wasm); record the actual name.
$wasmName = Get-ChildItem (Join-Path $Wwwroot "_framework") -File | Where-Object { $_.Name -match '^dotnet\.native\..+\.wasm$' } | Select-Object -First 1
if (-not $wasmName) { throw "no dotnet.native.*.wasm found under $Wwwroot\_framework" }
$wasmRel = "_framework/$($wasmName.Name)"
$manifest = [ordered] @{
    manifestVersion = 1
    kind            = "feas02-browser-integrity"
    note            = "Synthetic browser manifest for the statically linked wasm bridges. 'assets' hashes the served (fingerprinted) dotnet.native wasm; per-bridge sections carry the pinned identity fields; 'provenance' records the cargo-built staticlib hashes and build commands."
    assets          = @{ $wasmRel = @{ sha256 = Get-Sha256Hex $wasmName.FullName } }
    cedarsharp      = @{
        rid = "browser-wasm"; target = "wasm32-unknown-emscripten"
        abiVersion = 1; sdkVersion = "4.13.0"; bridgeVersion = "0.1.0"; rustVersion = "1.94.0"
        features = @("datetime", "decimal", "ipaddr")
    }
    dogwoodsharp    = @{
        manifestVersion = 1; rid = "browser-wasm"; file = "libdogwoodsharp_bridge"
        sha256 = Get-Sha256Hex $DogwoodStaticlib
        cargoLockSha256 = "ec9015575a33925d15033a5fff763b660427ad6ef52e762b2ff65d4dded1e2aa"
        abiVersion = 1; bridgeVersion = "0.1.0"
        dogwoodRevision = "929f49e7305534ac61ef06cf8e47269c596dc851"
        dogwoodVersion = "1.1.2"; cedarVersion = "4.11.0"; rustVersion = "1.99.1"
        target = "wasm32-unknown-emscripten"
        dogwoodFeatures = @(); cedarFeatures = @("datetime", "decimal", "ipaddr")
    }
    provenance      = @{
        cedarsharp = @{
            staticlib = "libcedarsharp_native.a"; staticlibSha256 = Get-Sha256Hex $CedarStaticlib
            cargoLockSha256 = "38f989f82af269e77ff41d80aa22560661070a7b0372dc73c8e27f2e3b71f962"
            build = "cargo +1.94.0 build --release --target wasm32-unknown-emscripten --locked (cedar-policy =4.13.0, panic=unwind)"
        }
        dogwoodsharp = @{
            staticlib = "libdogwoodsharp_bridge.a"; staticlibSha256 = Get-Sha256Hex $DogwoodStaticlib
            build = "cargo +1.99.1 build --release --target wasm32-unknown-emscripten --locked (dogwood-language 1.1.2 @ 929f49e7, cedar-policy-core =4.11.0, panic=unwind)"
        }
    }
}

$out = Join-Path $Wwwroot "feas02-native-integrity.json"
[System.IO.File]::WriteAllText($out, ($manifest | ConvertTo-Json -Depth 8))
Write-Output "wrote $out"
Write-Output ("$wasmRel sha256 = " + $manifest.assets.$wasmRel.sha256)
Write-Output ("cedar staticlib sha256   = " + $manifest.provenance.cedarsharp.staticlibSha256)
Write-Output ("dogwood staticlib sha256 = " + $manifest.provenance.dogwoodsharp.staticlibSha256)

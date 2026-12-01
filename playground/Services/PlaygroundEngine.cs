using System.Diagnostics;
using System.Text.Json;
using CedarSharp;
using DogwoodSharp;
using DogwoodSharp.Experimental.CedarSharp;
using Feas02;
using Microsoft.AspNetCore.Components;
using CedarResult = CedarSharp.CedarAuthorizationResult;
using AdapterResult = DogwoodSharp.Experimental.CedarSharp.CedarAuthorizationResult;
using CedarDecision = CedarSharp.CedarDecision;

namespace CedarDogwoodPlayground.Services;

/// <summary>
/// Typed wrapper around the experimental managed library copies. Every entry point applies the
/// shared input guard before any native call, times the call, and converts exceptions into
/// fail-closed result models so the UI never has to surface a raw exception to the visitor.
/// </summary>
public sealed class PlaygroundEngine
{
    private readonly HttpClient _http;
    private readonly NavigationManager _nav;
    private CedarEngine? _engine;
    private bool _initialized;

    public PlaygroundEngine(HttpClient http, NavigationManager nav)
    {
        _http = http;
        _nav = nav;
    }

    public bool IsReady { get; private set; }
    public string? InitializationError { get; private set; }
    public EngineIdentities? Identities { get; private set; }

    /// <summary>
    /// Prefetches the shipped browser integrity manifest (and, in full mode, the served
    /// dotnet.native.wasm asset) and registers it with both experimental bridges through their
    /// synchronous asset seam, then loads the native engines. Must complete before any operation.
    /// </summary>
    public async Task InitializeAsync(bool fullIntegrity = true)
    {
        if (_initialized) return;
        _initialized = true;
        try
        {
            var cache = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            var manifestBytes = await _http.GetByteArrayAsync(CedarSharp.BrowserAssetIntegrity.ManifestName);
            cache[CedarSharp.BrowserAssetIntegrity.ManifestName] = manifestBytes;
            if (fullIntegrity)
            {
                var wasmPath = CedarSharp.BrowserAssetIntegrity.FindNativeWasmAsset(manifestBytes);
                cache[wasmPath] = await _http.GetByteArrayAsync(wasmPath);
            }
            CedarSharp.BrowserAssetIntegrity.SyncAssetFetcher = path => cache[path];
            DogwoodSharp.BrowserAssetIntegrity.SyncAssetFetcher = path => cache[path];

            var engine = new CedarEngine();
            var cv = engine.GetVersion();
            var dv = Dogwood.GetNativeVersion();
            Identities = new EngineIdentities(
                cv.AbiVersion, cv.SdkVersion, cv.LanguageVersion, cv.BridgeVersion, cv.RustVersion,
                cv.Features.Order(StringComparer.Ordinal).ToArray(), cv.Target,
                dv.AbiVersion, dv.BridgeVersion, dv.DogwoodVersion, dv.DogwoodRevision, dv.CedarVersion,
                dv.RustVersion, dv.Target);
            _engine = engine;
            IsReady = true;
        }
        catch (Exception ex)
        {
            InitializationError = $"{ex.GetType().Name}: {ex.Message}";
        }
    }

    // ---------------------------------------------------------------- Cedar mode

    public sealed record CedarRun(
        string Status, string Decision, bool IsSuccess, bool CleanAllow, bool AllowWithErrors,
        IReadOnlyList<string> Determining, IReadOnlyList<string> Diagnostics, long ElapsedMs);

    public CedarRun AuthorizeCedar(string policies, string schema, string entities,
        string principalType, string principalId, string actionType, string actionId,
        string resourceType, string resourceId, string context)
    {
        if (_engine is null) return Fail("engine is not initialized");
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((policies, "policy set"), (SchemaOrNull(schema), "schema"),
            (entities, "entities"), (context, "context"));
        if (rejected is not null) return new CedarRun("rejected", "none", false, false, false,
            Array.Empty<string>(), new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var request = new CedarAuthorizationRequest(
                new CedarEntityUid(principalType, principalId), new CedarEntityUid(actionType, actionId),
                new CedarEntityUid(resourceType, resourceId), CedarPolicySet.FromText(policies),
                context, entities);
            var result = _engine.Authorize(request);
            sw.Stop();
            return Describe(result.IsSuccess, result.Decision?.ToString(), result.IsCleanAllow,
                result.DeterminingPolicies, AllDiagnostics(result), sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new CedarRun("error", "none", false, false, false, Array.Empty<string>(),
                new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    public sealed record CedarCheck(string Status, bool IsValid, IReadOnlyList<string> Diagnostics, long ElapsedMs);

    public CedarCheck ValidateCedarPolicies(string policies, string schema)
    {
        if (_engine is null) return new CedarCheck("error", false, new[] { "engine is not initialized" }, 0);
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((policies, "policy set"), (schema, "schema"));
        if (rejected is not null) return new CedarCheck("rejected", false, new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var result = _engine.ValidatePolicies(CedarPolicySet.FromText(policies), CedarSchema.FromText(schema));
            sw.Stop();
            var diagnostics = new List<string>();
            foreach (var error in result.ValidationErrors)
                diagnostics.Add($"{error.PolicyId}: {error.Error.Message}");
            foreach (var error in result.Errors) diagnostics.Add(error.Message);
            return new CedarCheck(result.IsSuccess ? (result.IsValid ? "valid" : "invalid") : "error",
                result.IsValid, diagnostics, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new CedarCheck("error", false, new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    public CedarCheck CheckCedarPolicies(string policies)
    {
        if (_engine is null) return new CedarCheck("error", false, new[] { "engine is not initialized" }, 0);
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((policies, "policy set"));
        if (rejected is not null) return new CedarCheck("rejected", false, new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var result = _engine.CheckPolicies(CedarPolicySet.FromText(policies));
            sw.Stop();
            var diagnostics = result.Errors.Select(e => e.Message + (e.Code is null ? "" : $" [{e.Code}]")).ToArray();
            return new CedarCheck(result.IsSuccess ? "checked" : "error", result.IsSuccess, diagnostics, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new CedarCheck("error", false, new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    // -------------------------------------------------------------- Dogwood mode

    public sealed record DogwoodParse(string Status, int? PolicyCount, IReadOnlyList<string> Diagnostics, long ElapsedMs);

    public DogwoodParse ParseDogwood(string source)
    {
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((source, "Dogwood source"));
        if (rejected is not null) return new DogwoodParse("rejected", null, new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var result = Dogwood.Parse(source);
            sw.Stop();
            var diagnostics = new List<string>();
            foreach (var d in result.Diagnostics) diagnostics.Add(Describe(d.Message, d.Location));
            return new DogwoodParse(result.Success ? "parsed" : "failed", result.PolicyCount, diagnostics, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new DogwoodParse("error", null, new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    public sealed record DogwoodValidate(string Status, bool ValidationPassed, int RuleCount,
        bool SelfContainedCedar, IReadOnlyList<string> Findings, long ElapsedMs);

    public DogwoodValidate ValidateDogwood(string source, string schema)
    {
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((source, "Dogwood source"), (schema, "Dogwood schema"));
        if (rejected is not null) return new DogwoodValidate("rejected", false, 0, false, new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var result = Dogwood.Validate(source, new DogwoodSchema(schema));
            sw.Stop();
            var findings = new List<string>();
            foreach (var f in result.ValidationErrors) findings.Add("error: " + Describe(f.Message, f.Location));
            foreach (var f in result.ValidationWarnings) findings.Add("warning: " + Describe(f.Message, f.Location));
            return new DogwoodValidate(result.ValidationPassed ? "valid" : "invalid", result.ValidationPassed,
                result.RuleCount, result.SelfContainedCedar, findings, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new DogwoodValidate("error", false, 0, false, new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    public sealed record DogwoodLower(string Status, int RuleCount, bool SelfContainedCedar,
        string CedarPolicyText, string CedarSchemaJson, IReadOnlyList<string> Rules,
        IReadOnlyList<string> Diagnostics, long ElapsedMs);

    public DogwoodLower LowerDogwood(string source, string schema)
    {
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((source, "Dogwood source"), (schema, "Dogwood schema"));
        if (rejected is not null) return new DogwoodLower("rejected", 0, false, string.Empty, string.Empty,
            Array.Empty<string>(), new[] { rejected }, sw.ElapsedMilliseconds);
        try
        {
            var result = Dogwood.Lower(source, new DogwoodSchema(schema));
            sw.Stop();
            var rules = result.Rules.Select(r => $"#{r.RuleIndex} -> {r.CedarPolicyId}").ToArray();
            return new DogwoodLower(result.ArtifactsExported ? "lowered" : "failed", result.RuleCount,
                result.SelfContainedCedar, result.CedarPolicyText, result.CedarSchemaJson, rules,
                Array.Empty<string>(), sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new DogwoodLower("error", 0, false, string.Empty, string.Empty, Array.Empty<string>(),
                new[] { $"{ex.GetType().Name}: {ex.Message}" }, sw.ElapsedMilliseconds);
        }
    }

    // ------------------------------------------------------------ Comparison mode

    public sealed record CompareResult(
        string Status, bool Agreement, string AdapterVerdict, string CedarVerdict,
        string LoweredCedarPolicyText, string AdapterDetail, string CedarDetail,
        IReadOnlyList<string> Diagnostics, long ElapsedMs);

    public CompareResult Compare(string dogwoodSource, string dogwoodSchema,
        string context, string entities,
        string principalType, string principalId, string actionType, string actionId,
        string resourceType, string resourceId)
    {
        if (_engine is null) return new CompareResult("error", false, "unavailable", "unavailable", string.Empty,
            string.Empty, string.Empty, new[] { "engine is not initialized" }, 0);
        var sw = Stopwatch.StartNew();
        var rejected = GuardAll((dogwoodSource, "Dogwood source"), (dogwoodSchema, "Dogwood schema"),
            (context, "context"), (entities, "entities"));
        if (rejected is not null) return new CompareResult("rejected", false, "none", "none", string.Empty,
            string.Empty, string.Empty, new[] { rejected }, sw.ElapsedMilliseconds);

        var diagnostics = new List<string>();
        string loweredText = string.Empty;
        try
        {
            // 1. Lower Dogwood to Cedar through the adapter's lowering stage.
            var lowered = Dogwood.Lower(dogwoodSource, new DogwoodSchema(dogwoodSchema));
            loweredText = lowered.CedarPolicyText;
            if (!lowered.ArtifactsExported) diagnostics.Add("Dogwood lowering did not export Cedar artifacts.");

            // 2. Evaluate the SAME request through the adapter (Dogwood source + schema bundle).
            DogwoodSharp.Experimental.CedarSharp.CedarAuthorizationResult adapterResult;
            try
            {
                using var authorizer = DogwoodCedarAuthorizer.ForLoweredBundle(dogwoodSource, new DogwoodSchema(dogwoodSchema));
                adapterResult = authorizer.Authorize(new DogwoodSharp.Experimental.CedarSharp.CedarAuthorizationInput(
                    new DogwoodSharp.Experimental.CedarSharp.CedarEntityRef(principalType, principalId),
                    new DogwoodSharp.Experimental.CedarSharp.CedarEntityRef(actionType, actionId),
                    new DogwoodSharp.Experimental.CedarSharp.CedarEntityRef(resourceType, resourceId),
                    context, entities));
            }
            catch (Exception ex)
            {
                sw.Stop();
                return new CompareResult("error", false, "exception", "not evaluated", loweredText,
                    $"{ex.GetType().Name}: {ex.Message}", string.Empty, diagnostics, sw.ElapsedMilliseconds);
            }

            // 3. Evaluate the SAME request directly against the lowered Cedar policy set.
            CedarResult cedarResult;
            try
            {
                var request = new CedarAuthorizationRequest(
                    new CedarEntityUid(principalType, principalId), new CedarEntityUid(actionType, actionId),
                    new CedarEntityUid(resourceType, resourceId), CedarPolicySet.FromText(loweredText),
                    context, entities);
                cedarResult = _engine.Authorize(request);
            }
            catch (Exception ex)
            {
                sw.Stop();
                return new CompareResult("error", false, Describe(adapterResult), "exception", loweredText,
                    Describe(adapterResult), $"{ex.GetType().Name}: {ex.Message}",
                    diagnostics, sw.ElapsedMilliseconds);
            }

            sw.Stop();
            var adapterVerdict = adapterResult.OperationFailed
                ? $"operation failed at {adapterResult.Stage} (fail-closed)"
                : (adapterResult.Decision?.ToString() ?? "no decision");
            var cedarVerdict = cedarResult.Decision?.ToString() ?? "no decision";
            var agreement = !adapterResult.OperationFailed && !cedarResult.IsSuccess
                ? false
                : adapterResult.Authorized == (cedarResult.Decision == CedarDecision.Allow);
            return new CompareResult("completed", agreement, adapterVerdict, cedarVerdict, loweredText,
                Describe(adapterResult), Describe(cedarResult), diagnostics, sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new CompareResult("error", false, "none", "none", loweredText, string.Empty,
                string.Empty, diagnostics.Concat(new[] { $"{ex.GetType().Name}: {ex.Message}" }).ToArray(),
                sw.ElapsedMilliseconds);
        }
    }

    // ------------------------------------------------------------------ internals

    private static string? GuardAll(params (string? Text, string What)[] inputs)
    {
        foreach (var (text, what) in inputs)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            bool json = text.TrimStart().StartsWith('{') || text.TrimStart().StartsWith('[');
            var rejection = json
                ? PlaygroundInputGuard.CheckJson(text, what)
                : PlaygroundInputGuard.CheckText(text, what);
            if (rejection is not null) return $"{rejection.What} was rejected before any native call: {rejection.Reason}";
        }
        return null;
    }

    private static string? SchemaOrNull(string schema) => string.IsNullOrWhiteSpace(schema) ? null : schema;

    private static IReadOnlyList<string> AllDiagnostics(CedarResult result)
    {
        var diagnostics = new List<string>();
        foreach (var error in result.PolicyErrors)
            diagnostics.Add($"policy {error.PolicyId}: {error.Error.Message}");
        foreach (var error in result.Errors) diagnostics.Add(error.Message);
        return diagnostics;
    }

    private static CedarRun Describe(bool isSuccess, string? decision, bool cleanAllow,
        IReadOnlyList<string> determining, IReadOnlyList<string> diagnostics, long elapsedMs)
    {
        var hasErrors = diagnostics.Count > 0;
        var status = !isSuccess ? "error"
            : decision == nameof(CedarDecision.Allow)
                ? (cleanAllow ? "allow" : "allow-with-errors")
                : "deny";
        return new CedarRun(status, decision ?? "none", isSuccess, cleanAllow, hasErrors, determining,
            diagnostics, elapsedMs);
    }

    private static string Describe(AdapterResult r) =>
        $"authorized={r.Authorized} decision={(r.Decision?.ToString() ?? "none")} cleanAllow={r.IsCleanAllow} " +
        $"determining=[{string.Join(",", r.DeterminingPolicyIds)}] policyErrors={r.PolicyErrors.Count} errors={r.Errors.Count}";

    private static string Describe(CedarResult r) =>
        $"success={r.IsSuccess} decision={(r.Decision?.ToString() ?? "none")} cleanAllow={r.IsCleanAllow} " +
        $"determining=[{string.Join(",", r.DeterminingPolicies)}] policyErrors={r.PolicyErrors.Count} errors={r.Errors.Count}";

    private static string Describe(string message, PolicySourceLocation? location) =>
        location is null ? message : $"{message} (source offset {location.Value.Offset}, length {location.Value.Length})";

    private static CedarRun Fail(string message) =>
        new("error", "none", false, false, false, Array.Empty<string>(), new[] { message }, 0);
}

public sealed record EngineIdentities(
    uint CedarAbi, string CedarSdk, string CedarLanguage, string CedarBridge, string CedarRust,
    IReadOnlyList<string> CedarFeatures, string CedarTarget,
    uint DogwoodAbi, string DogwoodBridge, string DogwoodVersion, string DogwoodRevision, string DogwoodCedar,
    string DogwoodRust, string DogwoodTarget);
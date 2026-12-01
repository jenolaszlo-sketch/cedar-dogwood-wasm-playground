namespace CedarDogwoodPlayground.Services;

/// <summary>The playground surface an example targets.</summary>
public enum PlaygroundMode { Cedar, Dogwood, Compare }

/// <summary>
/// A preconfigured example: a working scenario with editable inputs, a short explanation and the
/// expected outcome. Every example is exercised by the automated verification matrix, so the
/// stated expectation is a tested claim rather than documentation prose.
/// </summary>
public sealed record PlaygroundExample(
    string Id,
    string Title,
    string Explanation,
    PlaygroundMode Mode,
    string Policies,
    string Schema,
    string Entities,
    string PrincipalType,
    string PrincipalId,
    string ActionType,
    string ActionId,
    string ResourceType,
    string ResourceId,
    string Context,
    string DogwoodSource,
    string DogwoodSchema,
    string ExpectedOutcome)
{
    public const string CedarSchemaNoNamespace =
        "entity User; entity Doc { owner: User, secret: Bool }; " +
        "action \"read\" appliesTo { principal: [User], resource: [Doc], context: { count: Long } }; " +
        "action \"write\" appliesTo { principal: [User], resource: [Doc], context: { count: Long } };";

    // Cedar entity JSON as the CedarSharp library itself encodes it: uid and parents are
    // {"type":..,"id":..} objects and entity references inside attributes are
    // {"__entity":{"type":..,"id":..}}. (The Cedar-text form User::"alice" is NOT accepted
    // inside Cedar entity JSON — verified during implementation.)
    public const string EntitiesOwnership =
        "[{\"uid\":{\"type\":\"User\",\"id\":\"alice\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"User\",\"id\":\"bob\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"Doc\",\"id\":\"report\"},\"attrs\":{\"owner\":{\"__entity\":{\"type\":\"User\",\"id\":\"alice\"}}},\"parents\":[]}]";

    public const string EntitiesHierarchy =
        "[{\"uid\":{\"type\":\"User\",\"id\":\"alice\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"Folder\",\"id\":\"f1\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"Doc\",\"id\":\"report\"},\"attrs\":{},\"parents\":[{\"type\":\"Folder\",\"id\":\"f1\"}]}," +
        "{\"uid\":{\"type\":\"Doc\",\"id\":\"loose\"},\"attrs\":{},\"parents\":[]}]";

    public const string EntitiesRoles =
        "[{\"uid\":{\"type\":\"User\",\"id\":\"alice\"},\"attrs\":{},\"parents\":[{\"type\":\"Group\",\"id\":\"admin\"}]}," +
        "{\"uid\":{\"type\":\"User\",\"id\":\"bob\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"Doc\",\"id\":\"report\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"Group\",\"id\":\"admin\"},\"attrs\":{},\"parents\":[]}]";

    // The Dogwood schema and source come from the accepted feasibility scenario: they are the
    // exact inputs whose lowering and adapter behavior the 77-key baseline demonstrates.
    public const string DogwoodPolicySchema =
        "namespace App { entity User; entity Doc { secret: Bool }; " +
        "action \"read\" appliesTo { principal: [User], resource: [Doc], context: { count: Long } }; " +
        "action \"write\" appliesTo { principal: [User], resource: [Doc], context: { count: Long } }; }";

    public const string DogwoodSourceText =
        "permit(principal, action == App::Action::\"read\", resource) when { context.count > 3 };\n" +
        "permit(principal, action == App::Action::\"read\", resource);";

    public const string EntitiesAppDocSecret =
        "[{\"uid\":{\"type\":\"App::User\",\"id\":\"alice\"},\"attrs\":{},\"parents\":[]}," +
        "{\"uid\":{\"type\":\"App::Doc\",\"id\":\"d1\"},\"attrs\":{\"secret\":true},\"parents\":[]}]";

    public static IReadOnlyList<PlaygroundExample> All { get; } = new[]
    {
        new PlaygroundExample(
            "ownership", "Resource ownership",             "The simplest ownership rule: a principal may act on a document they own. Alice owns " +
            "the report, so her request is allowed; change the principal to bob to see the deny path.", PlaygroundMode.Cedar,
            "permit(principal, action, resource) when { resource.owner == principal };",
            CedarSchemaNoNamespace, EntitiesOwnership,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Allow for User::\"alice\" on Doc::\"report\" (clean allow); Deny for User::\"bob\"."),

        new PlaygroundExample(
            "roles", "Role-based authorization",             "Group membership expressed with the `in` operator. Alice is a member of Group::\"admin\"; " +
            "bob is not, so the same request denies.", PlaygroundMode.Cedar,
            "permit(principal in Group::\"admin\", action, resource);",
            "entity User; entity Doc; entity Group; " +
            "action \"read\" appliesTo { principal: [User], resource: [Doc], context: {} };",
            EntitiesRoles,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Allow for User::\"alice\"; Deny for User::\"bob\"."),

        new PlaygroundExample(
            "hierarchy", "Hierarchical resources",             "Cedar hierarchy through entity parents: a permit on the folder also covers documents " +
            "whose parent is that folder. The loose document is outside the hierarchy.", PlaygroundMode.Cedar,
            "permit(principal, action, resource in Folder::\"f1\");",
            "entity User; entity Folder; entity Doc in Folder; " +
            "action \"read\" appliesTo { principal: [User], resource: [Doc], context: {} };",
            EntitiesHierarchy,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Allow for Doc::\"report\" (inside Folder::\"f1\"); Deny for Doc::\"loose\"."),

        new PlaygroundExample(
            "deny-overrides", "Explicit deny overrides permit",             "Cedar forbids win: a permit for everything and a forbid for one document produce a " +
            "Deny with no determining permit policies.", PlaygroundMode.Cedar,
            "permit(principal, action, resource);\nforbid(principal, action, resource) when { resource == Doc::\"report\" };",
            CedarSchemaNoNamespace, EntitiesOwnership,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Deny: the forbid policy wins over the permit and is the determining policy."),

        new PlaygroundExample(
            "context", "Context-dependent authorization",             "A policy conditioned on the request context. With count 5 the condition holds; change " +
            "the context to {\"count\":1} and the same request denies.", PlaygroundMode.Cedar,
            "permit(principal, action, resource) when { context.count > 3 };",
            CedarSchemaNoNamespace, EntitiesOwnership,
            "User", "alice", "Action", "read", "Doc", "report", "{\"count\":5}",
            string.Empty, string.Empty,
            "Allow for context.count = 5; Deny for context.count = 1."),

        new PlaygroundExample(
            "invalid-policy", "Malformed policy diagnostics",             "CedarSharp's policy check reports structured diagnostics (message, code and source " +
            "location) instead of throwing. Run Check policies on this text.", PlaygroundMode.Cedar,
            "permit(principal, action, resource) when { context.count > };",
            string.Empty, string.Empty,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Check policies fails with the engine's parse diagnostic (unexpected token `}`); no decision is produced."),

        new PlaygroundExample(
            "lowering", "Dogwood to Cedar lowering",             "The accepted lowering scenario: a schema-carrying Dogwood policy set lowers to Cedar " +
            "policy text, a Cedar schema and a per-rule mapping back to Dogwood source.", PlaygroundMode.Dogwood,
            string.Empty, string.Empty, string.Empty,
            "App::User", "alice", "App::Action", "read", "App::Doc", "d1", "{\"count\":5}",
            DogwoodSourceText, DogwoodPolicySchema,
            "Parse: 2 policies. Validate: passed. Lower: 2 rules exported, generated Cedar policy text and schema JSON."),

        new PlaygroundExample(
            "fail-closed", "Adapter fail-closed behavior",             "The adapter's contract: a request that cannot be evaluated is an operation failure, " +
            "never an Allow. The context below is valid JSON but violates the lowered schema " +
            "(count must be a Long). The adapter reports the failing stage instead of returning a " +
            "decision, and no outcome is treated as an authorization. Direct Cedar, evaluated without the schema, still answers; the comparison reports the disagreement rather than hiding it.", PlaygroundMode.Compare,
            string.Empty, string.Empty, EntitiesAppDocSecret,
            "App::User", "alice", "App::Action", "read", "App::Doc", "d1", "{\"count\":\"not-a-number\"}",
            DogwoodSourceText, DogwoodPolicySchema,
            "Adapter: operation failed at the schema/request validation stage (fail-closed). Direct Cedar: Allow with a policy error. Comparison: DISAGREE — the difference is shown, not hidden."),

        new PlaygroundExample(
            "agreement", "Dogwood and Cedar agreeing",
            "The same request evaluated through the DogwoodSharp.CedarSharp adapter and directly " +
            "against the lowered Cedar policy set: both authorize the read. This demonstrates " +
            "agreement for this specific example, not a claim of general language equivalence.", PlaygroundMode.Compare,
            string.Empty, string.Empty, EntitiesAppDocSecret,
            "App::User", "alice", "App::Action", "read", "App::Doc", "d1", "{\"count\":5}",
            DogwoodSourceText, DogwoodPolicySchema,
            "Adapter: Allow (clean). Direct Cedar: Allow. Comparison: AGREE."),

        new PlaygroundExample(
            "allow-with-errors", "Allow with evaluation errors",             "An Allow that is not a clean allow: policy p2 refers to a context attribute that is " +
            "not provided, so the decision is Allow while p2 reports a policy error. The result " +
            "panel distinguishes this from a clean allow.", PlaygroundMode.Cedar,
            "permit(principal, action, resource);\npermit(principal, action, resource) when { context.missing == 1 };",
            CedarSchemaNoNamespace, EntitiesOwnership,
            "User", "alice", "Action", "read", "Doc", "report", "{}",
            string.Empty, string.Empty,
            "Allow with policy errors (not a clean allow); one determining policy and one policy error."),

        new PlaygroundExample(
            "malformed-input", "Malformed input is rejected before evaluation",             "The input guard rejects oversized or syntactically deep inputs before any native call, " +
            "because the upstream engine recurses without a depth limit. The context below is not " +
            "valid JSON, so nothing is evaluated. This is a guard rejection, not an engine failure.", PlaygroundMode.Cedar,
            "permit(principal, action, resource);",
            string.Empty, string.Empty,
            "User", "alice", "Action", "read", "Doc", "report", "{broken",
            string.Empty, string.Empty,
            "Authorize is rejected by the input guard before any native call; no decision is produced."),
    };

    public static PlaygroundExample ById(string id) =>
        All.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal)) ?? All[0];
}
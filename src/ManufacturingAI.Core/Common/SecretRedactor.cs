using System.Text.RegularExpressions;

namespace ManufacturingAI.Core.Common;

/// <summary>
/// Scrubs credentials out of exception text before it is persisted or shown in the UI.
/// Provider errors routinely quote the request that failed, and that request can carry an
/// API key in a query string (Gemini) or an Authorization header (OpenAI, Groq, Claude).
/// </summary>
public static partial class SecretRedactor
{
    private const string Mask = "***";

    // SyncState.ErrorMessage and TestScript.ErrorMessage are varchar(2048). A provider
    // error body can be longer, and overflowing the column would throw while recording
    // the original failure — losing the very message we are trying to keep.
    private const int MaxLength = 2000;

    public static string Redact(string? message)
    {
        if (string.IsNullOrEmpty(message)) return string.Empty;

        var scrubbed = QueryParamSecretRegex().Replace(message, $"$1={Mask}");
        scrubbed = BearerTokenRegex().Replace(scrubbed, $"Bearer {Mask}");
        scrubbed = KnownKeyShapeRegex().Replace(scrubbed, Mask);

        return scrubbed.Length <= MaxLength ? scrubbed : scrubbed[..MaxLength] + "…";
    }

    // key=… / api_key=… / token=… / password=… as it appears in a URL or a form body.
    [GeneratedRegex(
        @"\b(api[-_]?key|access[-_]?token|refresh[-_]?token|token|key|password|secret)=[^\s&""']+",
        RegexOptions.IgnoreCase)]
    private static partial Regex QueryParamSecretRegex();

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9._\-]+", RegexOptions.IgnoreCase)]
    private static partial Regex BearerTokenRegex();

    // Provider key prefixes distinctive enough to catch on their own, outside a key=value
    // pair: Anthropic (sk-ant-…), OpenAI (sk-…), Google (AIza…).
    [GeneratedRegex(@"\b(sk-ant-[A-Za-z0-9_\-]{16,}|sk-[A-Za-z0-9_\-]{16,}|AIza[A-Za-z0-9_\-]{10,})\b")]
    private static partial Regex KnownKeyShapeRegex();
}

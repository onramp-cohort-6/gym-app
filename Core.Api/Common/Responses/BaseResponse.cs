using System.Text.Json.Serialization;
using Core.Application.Common;

namespace Core.Api.Common.Responses;

public class BaseResponse
{
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }

    /// <summary>
    /// Stable machine-readable failure identifier (e.g. <c>"Auth.EmailNotVerified"</c>,
    /// <c>"Mfa.FeatureDisabled"</c>) — lets clients branch on the exact failure reason instead of
    /// matching on <see cref="Message"/> text, since multiple distinct codes can share the same
    /// HTTP status. Null on success.
    /// </summary>
    [JsonPropertyName("code")]
    public string? Code => Error?.Code;

    [JsonIgnore]
    public Error? Error { get; init; }
}

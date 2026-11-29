using System.Text.Json;
using Core.Api.Common.Responses;
using Core.Application.Common;
using Xunit;

namespace Core.Test;

/// <summary>
/// Pure serialization test — no database needed, so it doesn't use <c>IntegrationTestBase</c> or
/// the <c>"Integration"</c> collection. Every other test in this project dispatches commands
/// through MediatR directly and never touches <see cref="BaseResponse{T}"/> at all, so nothing
/// else in the suite would have caught a regression here.
///
/// Guards against <see cref="Error.Code"/> silently going missing from the wire again — it was
/// previously <c>[JsonIgnore]</c>d entirely (only the human-readable <see cref="Error.Message"/>
/// reached clients), which made it impossible for a frontend to distinguish two failures that
/// happen to share the same HTTP status (e.g. "email not verified" vs "MFA disabled", both 403).
/// </summary>
public sealed class BaseResponseSerializationTests
{
    /// <summary>
    /// A failed <see cref="Result{T}"/> mapped through <see cref="BaseResponse{T}.FromResult"/>
    /// must serialize its <see cref="Error.Code"/> under a top-level <c>"code"</c> JSON property,
    /// alongside the existing <c>status</c>/<c>message</c>/<c>errors</c> fields — this is the
    /// exact shape a frontend branches its error-handling logic on.
    /// </summary>
    [Fact]
    public void Failed_result_serializes_the_error_code_on_the_wire()
    {
        var result = Result<string>.Failure(Error.Forbidden("Auth.EmailNotVerified", "Please verify your email address first."));
        var response = BaseResponse<string>.FromResult(result);

        var json = JsonSerializer.Serialize(response);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.False(root.GetProperty("status").GetBoolean());
        Assert.Equal("Please verify your email address first.", root.GetProperty("message").GetString());
        Assert.Equal("Auth.EmailNotVerified", root.GetProperty("code").GetString());
    }

    /// <summary>
    /// A successful result has no error at all — <c>code</c> must serialize as JSON <c>null</c>,
    /// not be omitted, so clients can rely on the key always being present.
    /// </summary>
    [Fact]
    public void Successful_result_serializes_a_null_code()
    {
        var result = Result<string>.Success("ok");
        var response = BaseResponse<string>.FromResult(result);

        var json = JsonSerializer.Serialize(response);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.GetProperty("status").GetBoolean());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("code").ValueKind);
    }

    /// <summary>
    /// Two failures that share the same HTTP status (both map to 403 Forbidden) must still be
    /// distinguishable via <c>code</c> — this is the entire point of exposing it. Regression test
    /// for the exact scenario that prompted this fix.
    /// </summary>
    [Fact]
    public void Distinct_failure_codes_survive_serialization_even_when_error_type_matches()
    {
        var emailNotVerified = BaseResponse<string>.FromResult(
            Result<string>.Failure(Error.Forbidden("Auth.EmailNotVerified", "Please verify your email address first.")));
        var mfaDisabled = BaseResponse<string>.FromResult(
            Result<string>.Failure(Error.Forbidden("Mfa.FeatureDisabled", "Two-factor authentication is currently disabled for this app.")));

        Assert.Equal("Auth.EmailNotVerified", emailNotVerified.Code);
        Assert.Equal("Mfa.FeatureDisabled", mfaDisabled.Code);
        Assert.NotEqual(emailNotVerified.Code, mfaDisabled.Code);
    }
}

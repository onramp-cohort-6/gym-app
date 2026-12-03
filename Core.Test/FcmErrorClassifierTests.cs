using Core.Application.Common.Notifications;
using Core.Infrastructure.Services;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 7: how a Firebase Cloud Messaging error response becomes a <see cref="PushSendException"/>. Pure
/// (no database, no network); the bodies are the documented FCM HTTP v1 error shapes.
/// </summary>
public sealed class FcmErrorClassifierTests
{
    private const string Unregistered = """
        { "error": { "code": 404, "message": "Requested entity was not found.", "status": "NOT_FOUND",
          "details": [ { "@type": "type.googleapis.com/google.firebase.fcm.v1.FcmError", "errorCode": "UNREGISTERED" } ] } }
        """;

    private const string MalformedToken = """
        { "error": { "code": 400, "message": "The registration token is not a valid FCM registration token", "status": "INVALID_ARGUMENT",
          "details": [ { "@type": "type.googleapis.com/google.rpc.BadRequest",
            "fieldViolations": [ { "field": "message.token", "description": "The registration token is not a valid FCM registration token" } ] } ] } }
        """;

    private const string BadPayload = """
        { "error": { "code": 400, "message": "Invalid value", "status": "INVALID_ARGUMENT",
          "details": [ { "@type": "type.googleapis.com/google.rpc.BadRequest",
            "fieldViolations": [ { "field": "message.notification.title", "description": "too long" } ] } ] } }
        """;

    /// <summary>UNREGISTERED (the app was uninstalled or the token rotated) means prune the device.</summary>
    [Fact]
    public void Unregistered_token_is_invalid()
    {
        var ex = FcmErrorClassifier.Classify(404, Unregistered);

        Assert.True(ex.IsTokenInvalid);
        Assert.False(ex.IsTransient);
        Assert.Equal("UNREGISTERED", ex.ProviderCode);
    }

    /// <summary>A 404 NOT_FOUND without the detail block is still an unregistered token.</summary>
    [Fact]
    public void Plain_not_found_is_invalid()
    {
        var ex = FcmErrorClassifier.Classify(404, """{ "error": { "status": "NOT_FOUND" } }""");

        Assert.True(ex.IsTokenInvalid);
    }

    /// <summary>INVALID_ARGUMENT with a violation on the token field is a malformed token, so it is pruned.</summary>
    [Fact]
    public void Malformed_token_is_invalid()
    {
        Assert.True(FcmErrorClassifier.Classify(400, MalformedToken).IsTokenInvalid);
    }

    /// <summary>INVALID_ARGUMENT about the message itself is OUR bug, never a reason to delete the user's device.</summary>
    [Fact]
    public void A_bad_payload_does_not_invalidate_the_token()
    {
        var ex = FcmErrorClassifier.Classify(400, BadPayload);

        Assert.False(ex.IsTokenInvalid);
        Assert.False(ex.IsTransient);
    }

    /// <summary>Outages, quota and credential problems keep the device and are marked transient.</summary>
    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(429)]
    [InlineData(401)]
    [InlineData(403)]
    public void Outages_quota_and_auth_problems_are_transient_and_keep_the_token(int status)
    {
        var ex = FcmErrorClassifier.Classify(status, """{ "error": { "status": "UNAVAILABLE" } }""");

        Assert.False(ex.IsTokenInvalid);
        Assert.True(ex.IsTransient);
        Assert.Equal(status, ex.HttpStatus);
    }

    /// <summary>An empty or non-JSON body must not throw and must not invalidate anything.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<html>bad gateway</html>")]
    public void Unparseable_bodies_are_handled(string? body)
    {
        var ex = FcmErrorClassifier.Classify(502, body);

        Assert.False(ex.IsTokenInvalid);
        Assert.True(ex.IsTransient);
    }

    /// <summary>The exception message never carries the raw response, which can echo the device token.</summary>
    [Fact]
    public void The_message_never_contains_the_raw_response()
    {
        var ex = FcmErrorClassifier.Classify(400, MalformedToken);

        Assert.DoesNotContain("registration token", ex.Message);
        Assert.DoesNotContain("message.token", ex.Message);
    }
}

using Core.Api.Common.Mapping;
using Core.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Core.Test;

/// <summary><c>ResultToActionResultMapper</c> answers 429 and 503 (the assistant routes use both). No database.</summary>
public sealed class ServiceUnavailableMappingTests
{
    private sealed class TestController : ControllerBase;

    /// <summary>A too-many-requests error is 429.</summary>
    [Fact]
    public void Too_many_requests_is_429() => AssertStatus(Error.TooManyRequests("Assistant.RateLimited", "Try again in a minute."), 429);

    /// <summary>A service-unavailable error is 503, for a result with and without a value.</summary>
    [Fact]
    public void Service_unavailable_is_503() => AssertStatus(Error.ServiceUnavailable("Assistant.Unavailable", "Down."), 503);

    private static void AssertStatus(Error error, int expected)
    {
        var controller = new TestController();

        var plain = Assert.IsType<ObjectResult>(controller.ToActionResult(Result.Failure(error)));
        var typed = Assert.IsType<ObjectResult>(controller.ToActionResult(Result<int>.Failure(error)));

        Assert.Equal((expected, expected), (plain.StatusCode, typed.StatusCode));
    }
}

using Core.Api.Common.Responses;
using Core.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Core.Api.Stubs;

/// <summary>
/// Marks a contract stub (S0.1, #63): the action returns sample data until its feature item replaces it.
/// While <c>Stubs:Enabled</c> is off the action does not run and the answer is 501 <c>Stub.Disabled</c> (S0.2, #64).
/// The OpenAPI document marks the operation with <c>x-stub: true</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class StubAttribute() : TypeFilterAttribute(typeof(StubFilter));

/// <summary>The filter behind <see cref="StubAttribute"/>. Runs after authorization, so a missing token is still 401.</summary>
internal sealed class StubFilter(IOptions<StubOptions> options) : IAsyncActionFilter
{
    public const string DisabledCode = "Stub.Disabled";
    public const string DisabledMessage = "This endpoint is not built yet.";

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (options.Value.Enabled)
        {
            return next();
        }

        context.Result = new ObjectResult(new BaseResponse<object>
        {
            Status = false,
            Message = DisabledMessage,
            Errors = null,
            Error = Error.Failure(DisabledCode, DisabledMessage),
            Payload = null,
        })
        { StatusCode = StatusCodes.Status501NotImplemented };
        return Task.CompletedTask;
    }
}

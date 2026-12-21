using Core.Api.Common.Responses;
using Core.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Stubs;

/// <summary>Builds the success envelope of a stub exactly as <c>ResultToActionResultMapper</c> does: 200, status true, the default message.</summary>
public static class StubResults
{
    /// <summary>200 with the envelope and <paramref name="payload"/>.</summary>
    public static ActionResult<BaseResponse<T>> StubOk<T>(this ControllerBase controller, T payload) =>
        controller.Ok(new BaseResponse<T>
        {
            Status = true,
            Message = Result.DefaultSuccessMessage,
            Error = null,
            Errors = null,
            Payload = payload,
        });

    /// <summary>200 with the envelope and no payload (deletes and other no-payload actions).</summary>
    public static ActionResult<BaseResponse> StubOk(this ControllerBase controller) =>
        controller.Ok(new BaseResponse
        {
            Status = true,
            Message = Result.DefaultSuccessMessage,
            Error = null,
            Errors = null,
        });
}

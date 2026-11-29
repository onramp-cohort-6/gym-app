using System.Text.Json.Serialization;
using Core.Application.Common;

namespace Core.Api.Common.Responses;

public class BaseResponse<T> : BaseResponse
{
    [JsonPropertyName("payload")]
    public T? Payload { get; init; }

    public static BaseResponse<T> FromResult(Result<T> result, string? successMessage = null)
    {
        if (result.IsFailure)
        {
            return new BaseResponse<T>
            {
                Status = false,
                Message = result.Error.Message,
                Errors = result.Error.FieldErrors,
                Error = result.Error,
                Payload = default
            };
        }

        return new BaseResponse<T>
        {
            Status = true,
            Message = successMessage ?? Result.DefaultSuccessMessage,
            Error = null,
            Errors = null,
            Payload = result.Value
        };
    }
}

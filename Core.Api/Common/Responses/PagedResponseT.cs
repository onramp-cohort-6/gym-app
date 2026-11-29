using Core.Application.Common;

namespace Core.Api.Common.Responses;

public sealed class PagedResponse<T> : BaseResponse<IEnumerable<T>>
{
    public PaginationMeta Meta { get; init; } = new();

    public static PagedResponse<T> CreateSuccess(
        IEnumerable<T> data,
        PaginationMeta meta,
        string? message = null)
    {
        return new PagedResponse<T>
        {
            Status = true,
            Message = message ?? Result.DefaultSuccessMessage,
            Error = null,
            Errors = null,
            Payload = data,
            Meta = meta
        };
    }

    public static PagedResponse<T> CreateFailure(Error error)
    {
        return new PagedResponse<T>
        {
            Status = false,
            Message = error.Message,
            Error = error,
            Errors = error.FieldErrors,
            Payload = Array.Empty<T>(),
            Meta = new PaginationMeta()
        };
    }
}

namespace Core.Application.Features.Gyms;

/// <summary>The limits of directory requests (M1.23-C). Code joins have none of these.</summary>
internal static class JoinRequestLimits
{
    /// <summary>New requests per person in any <see cref="RateWindow"/>, cancelled ones included.</summary>
    public const int MaxPerWindow = 5;

    public static readonly TimeSpan RateWindow = TimeSpan.FromHours(1);

    /// <summary>How long after a rejection the same gym cannot be asked again.</summary>
    public static readonly TimeSpan RejectionWait = TimeSpan.FromDays(7);

    /// <summary>Waiting directory requests per person across all gyms.</summary>
    public const int MaxWaiting = 3;
}

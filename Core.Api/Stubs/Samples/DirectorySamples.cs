using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>Gym discovery samples (M1.21-A) for the stubs still left: blocks.</summary>
public static class DirectorySamples
{
    public static readonly IReadOnlyList<BlockedPersonDto> Blocked =
    [
        new(Guid.Parse("6a1d0001-0000-4000-8000-000000000012"), "Sami Aoun", null, Now.AddDays(-6), Maya.DisplayName),
    ];
}

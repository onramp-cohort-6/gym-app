using System.Text.Json;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Chat;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Bookings;
using Core.Domain.Gyms;

namespace Core.Application.Features.Ai.Coach;

/// <summary>
/// Runs the three tools of the coach for one member of one gym. Every row comes from a gym-scoped repository, so the model can
/// only ever see this gym's services and sessions; <see cref="SeenSessions"/> remembers the sessions it was shown, and only those
/// can end up in a plan. A tool never throws: bad arguments or an unknown tool are answered with an error text for the model.
/// </summary>
public sealed class CoachToolbox(
    IReadOnlyList<Service> services,
    Func<DateTimeOffset, CancellationToken, Task<IReadOnlyList<UpcomingSessionRow>>> loadSessions,
    Func<CancellationToken, Task<MemberProfile?>> loadProfile,
    TimeZoneInfo zone,
    DateTimeOffset now)
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly Dictionary<Guid, UpcomingSessionRow> _seen = [];

    public IReadOnlyDictionary<Guid, Service> ServicesById { get; } = services.ToDictionary(s => s.Id);

    /// <summary>The sessions <c>list_sessions</c> has shown the model.</summary>
    public IReadOnlyDictionary<Guid, UpcomingSessionRow> SeenSessions => _seen;

    public async Task<string> RunAsync(ChatToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            using var args = JsonDocument.Parse(string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson);
            return call.Name switch
            {
                CoachPlanning.ListServices => ListServices(),
                CoachPlanning.ListSessions => await ListSessionsAsync(args.RootElement, cancellationToken),
                CoachPlanning.GetMyProfile => await GetMyProfileAsync(cancellationToken),
                _ => Error("Unknown tool."),
            };
        }
        catch (JsonException)
        {
            return Error("The arguments are not valid JSON.");
        }
    }

    private string ListServices() => JsonSerializer.Serialize(services.Take(CoachPlanning.MaxListedServices).Select(s => new
    {
        id = s.Id,
        name = s.Name,
        kind = s.Kind.ToString(),
        description = s.Description is null ? null : CoachPlanning.Truncate(s.Description, 200),
        durationMinutes = s.DurationMinutes,
        price = s.Price,
        requiresApproval = s.RequiresApproval,
    }), Web);

    private async Task<string> ListSessionsAsync(JsonElement args, CancellationToken cancellationToken)
    {
        Guid? serviceId = null;
        if (args.ValueKind == JsonValueKind.Object && args.TryGetProperty("serviceId", out var sid) && sid.ValueKind == JsonValueKind.String)
        {
            if (!Guid.TryParse(sid.GetString(), out var parsed) || !ServicesById.ContainsKey(parsed))
                return Error("Unknown serviceId. Use an id from list_services.");
            serviceId = parsed;
        }

        var days = CoachPlanning.DefaultDays;
        if (args.ValueKind == JsonValueKind.Object && args.TryGetProperty("days", out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetInt32(out var n))
            days = Math.Clamp(n, 1, CoachPlanning.MaxDays);

        var until = now.AddDays(days);
        var rows = (await loadSessions(now, cancellationToken))
            .Where(s => ServicesById.ContainsKey(s.ServiceId) && s.StartsAt < until && s.Capacity - s.Booked > 0
                && (serviceId is null || s.ServiceId == serviceId))
            .Take(CoachPlanning.MaxListedSessions)
            .ToList();

        foreach (var row in rows)
            _seen[row.SessionId] = row;

        return JsonSerializer.Serialize(rows.Select(s =>
        {
            var local = GymTime.ToLocal(s.StartsAt, zone);
            return new
            {
                sessionId = s.SessionId,
                serviceId = s.ServiceId,
                serviceName = ServicesById[s.ServiceId].Name,
                day = local.Date.DayOfWeek.ToString(),
                localDate = local.Date.ToString("yyyy-MM-dd"),
                localTime = local.Time.ToString("HH:mm"),
                durationMinutes = ServicesById[s.ServiceId].DurationMinutes,
                coach = s.CoachUserId is null ? null : CoachPlanning.DisplayName(s.CoachFirstName, s.CoachLastName, s.CoachUsername),
                spotsLeft = s.Capacity - s.Booked,
            };
        }), Web);
    }

    private async Task<string> GetMyProfileAsync(CancellationToken cancellationToken)
    {
        var profile = await loadProfile(cancellationToken);
        return JsonSerializer.Serialize(new
        {
            goals = profile?.Goals,
            experienceLevel = profile?.ExperienceLevel?.ToString(),
            preferredTimes = MyProfileMapping.ReadSlots(profile?.PreferredTimes)
                .Select(t => new { day = t.Day.ToString(), from = t.From.ToString("HH:mm"), to = t.To.ToString("HH:mm") }),
        }, Web);
    }

    private static string Error(string message) => JsonSerializer.Serialize(new { error = message }, Web);
}

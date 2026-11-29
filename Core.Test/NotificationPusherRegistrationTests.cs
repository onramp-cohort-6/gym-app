using Microsoft.Extensions.DependencyInjection;
using Core.Api.Services;
using Core.Application.Common.Interfaces;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Regression: Program.cs used to register <c>INotificationPusher -&gt;
/// SignalRNotificationPusher</c> BEFORE <c>AddInfrastructure</c>, whose
/// <c>NullNotificationPusher</c> default then won (last registration wins) —
/// so the real API never pushed notifications over SignalR. The override now
/// sits after <c>AddInfrastructure</c>, next to <c>ISessionRevocationSignal</c>.
/// </summary>
[Collection("Integration")]
public sealed class NotificationPusherRegistrationTests(PgContainerFixture pg)
{
    [Fact]
    public async Task Api_host_resolves_INotificationPusher_to_SignalRNotificationPusher()
    {
        await using var api = await ApiHost.StartAsync(pg.ConnectionString);

        using var scope = api.Services.CreateScope();
        var pusher = scope.ServiceProvider.GetRequiredService<INotificationPusher>();

        Assert.IsType<SignalRNotificationPusher>(pusher);
    }
}

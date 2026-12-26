using Core.Application;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Domain.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Core.Test;

/// <summary>The placeholder gym notifier. No database is needed.</summary>
public sealed class GymNotifierTests
{
    /// <summary>The log carries the ids and never the title or body.</summary>
    [Fact]
    public async Task Logs_ids_and_no_text()
    {
        var logger = new CapturingLogger();
        var notification = new GymNotification(Guid.NewGuid(), [Guid.NewGuid(), Guid.NewGuid()], NotificationType.Info,
            "Secret title", "Secret body", "Booking", Guid.NewGuid());
        await new LoggingGymNotifier(logger).NotifyAsync(notification);
        var line = Assert.Single(logger.Lines);
        Assert.Contains(notification.WorkspaceId.ToString(), line);
        Assert.All(notification.UserIds, id => Assert.Contains(id.ToString(), line));
        Assert.Contains(notification.EntityId.ToString()!, line);
        Assert.DoesNotContain("Secret", line);
    }

    /// <summary>AddApplication registers the logging notifier for features to inject.</summary>
    [Fact]
    public void Is_registered_by_AddApplication()
    {
        var descriptor = Assert.Single(new ServiceCollection().AddApplication(), d => d.ServiceType == typeof(IGymNotifier));
        Assert.Equal(typeof(LoggingGymNotifier), descriptor.ImplementationType);
    }

    private sealed class CapturingLogger : ILogger<LoggingGymNotifier>
    {
        public List<string> Lines { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }
}

using MediatR;
using Core.Application.Common;
using Core.Application.Common.Behaviors;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Xunit;

namespace Core.Test;

/// <summary>Phase 7: <c>FeatureBehavior</c> refuses a request whose registry feature is off, without a database.</summary>
public class FeatureBehaviorTests
{
    [RequiresFeature(FeatureRegistry.Keys.Tickets)]
    private sealed record GatedCommand : ICommand;

    private sealed record UngatedCommand : ICommand;

    private sealed class FakeGate(bool enabled) : IFeatureGate
    {
        public Task<bool> IsWorkspaceEnabledAsync(string key, Guid workspaceId, CancellationToken cancellationToken = default) => Task.FromResult(enabled);

        public int Calls { get; private set; }

        public Task<bool> IsEnabledAsync(string key, Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(enabled);
        }

        public Task<bool> IsPlatformEnabledAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(enabled);

        public Task<IReadOnlyList<string>> GetEnabledKeysAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);
    }

    private sealed class FakeCaller(CallerContext? caller) : ICallerContextService
    {
        public Task<Result<CallerContext>> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(caller is null
                ? Result<CallerContext>.Failure(Error.Unauthorized("Auth.WorkspaceAccessRevoked", "no"))
                : Result<CallerContext>.Success(caller));
    }

    private static CallerContext Caller(bool platformAdmin = false, bool support = false) =>
        new(Guid.NewGuid(), "u@test.local", platformAdmin, Guid.NewGuid(), Guid.NewGuid(), 2,
            new HashSet<string>(), null, true, false, IsSupportSession: support);

    private static async Task<Result> RunAsync<T>(T request, FakeGate gate, FakeCaller caller, Action onNext) where T : IBaseRequest, ICommand
    {
        var behavior = new FeatureBehavior<T, Result>(caller, gate);
        return await behavior.Handle(request, () =>
        {
            onNext();
            return Task.FromResult(Result.Success());
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Feature_off_is_refused_with_feature_disabled()
    {
        var reached = false;
        var result = await RunAsync(new GatedCommand(), new FakeGate(false), new FakeCaller(Caller()), () => reached = true);

        Assert.False(result.IsSuccess);
        Assert.Equal("Feature.Disabled", result.Error.Code);
        Assert.False(reached);
    }

    [Fact]
    public async Task Feature_on_passes_through()
    {
        var reached = false;
        var result = await RunAsync(new GatedCommand(), new FakeGate(true), new FakeCaller(Caller()), () => reached = true);

        Assert.True(result.IsSuccess);
        Assert.True(reached);
    }

    [Fact]
    public async Task Request_without_a_feature_never_asks_the_gate()
    {
        var gate = new FakeGate(false);
        var result = await RunAsync(new UngatedCommand(), gate, new FakeCaller(Caller()), () => { });

        Assert.True(result.IsSuccess);
        Assert.Equal(0, gate.Calls);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Platform_admin_and_support_session_are_never_refused(bool platformAdmin, bool support)
    {
        var result = await RunAsync(new GatedCommand(), new FakeGate(false), new FakeCaller(Caller(platformAdmin, support)), () => { });

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Unresolvable_caller_is_left_to_the_handler()
    {
        var result = await RunAsync(new GatedCommand(), new FakeGate(false), new FakeCaller(null), () => { });

        Assert.True(result.IsSuccess);
    }
}

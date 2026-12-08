using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Persistence;

/// <summary>Scoped holder of the tenancy filter state. See <see cref="ITenantScope"/>.</summary>
public sealed class TenantScope(ILogger<TenantScope> logger) : ITenantScope
{
    private int _bypassDepth;

    public Guid? WorkspaceId { get; private set; }

    public bool IsBypassed => _bypassDepth > 0;

    public void UseWorkspace(Guid workspaceId) => WorkspaceId = workspaceId;

    public IDisposable Bypass(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A bypass needs a reason.", nameof(reason));

        logger.LogInformation("Tenancy filter bypassed: {Reason}", reason);
        _bypassDepth++;
        return new Releaser(this);
    }

    private sealed class Releaser(TenantScope owner) : IDisposable
    {
        private bool _released;

        public void Dispose()
        {
            if (_released) return;
            _released = true;
            owner._bypassDepth--;
        }
    }
}

using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Email;

public sealed class EmailServiceHealth : IEmailServiceHealth
{
    private readonly object _gate = new();
    private int _consecutiveFailures;
    private DateTimeOffset? _failingSince;

    public bool IsFailing
    {
        get { lock (_gate) return _consecutiveFailures >= IEmailServiceHealth.Threshold; }
    }

    public DateTimeOffset? FailingSince
    {
        get { lock (_gate) return _consecutiveFailures >= IEmailServiceHealth.Threshold ? _failingSince : null; }
    }

    public void RecordSuccess()
    {
        lock (_gate)
        {
            _consecutiveFailures = 0;
            _failingSince = null;
        }
    }

    public bool RecordFailure()
    {
        lock (_gate)
        {
            _consecutiveFailures++;
            if (_consecutiveFailures != IEmailServiceHealth.Threshold)
                return false;
            _failingSince = DateTimeOffset.UtcNow;
            return true;
        }
    }
}

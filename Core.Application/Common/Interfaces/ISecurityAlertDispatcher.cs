namespace Core.Application.Common.Interfaces;

public enum SecurityAlertType
{
    SessionBreachDetected,
    MfaDisabled,
    AccountDeactivated,
    PasswordResetByEmail,
    SessionAnomalyDetected,
    NewDeviceLogin,
    MfaResetRequested,
    MfaResetCancelled,
    MfaResetCompleted
}

/// <summary>
/// Fans a security-relevant event out across every channel the app can reach the user on
/// (in-app/SignalR, email, SMS) — not just email — so the alert doesn't silently fail for a
/// user who has SMS as their preferred channel while email delivery is still a dev-mode stub.
/// </summary>
public interface ISecurityAlertDispatcher
{
    Task NotifyAsync(Guid userId, SecurityAlertType alertType, CancellationToken cancellationToken = default);
}

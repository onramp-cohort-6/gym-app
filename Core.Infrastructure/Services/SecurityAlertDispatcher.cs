using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Models;
using Core.Application.Common.Policy;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Services;

public sealed class SecurityAlertDispatcher(
    IUserRepository userRepository,
    INotificationRepository notificationRepository,
    INotificationPusher notificationPusher,
    IEmailSender emailSender,
    ISmsSender smsSender,
    IOrganisationPolicy policy,
    ILogger<SecurityAlertDispatcher> logger) : ISecurityAlertDispatcher
{
    public async Task NotifyAsync(Guid userId, SecurityAlertType alertType, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(userId, cancellationToken);
        if (user is null)
            return;

        var (title, body) = BuildMessage(alertType);
        var now = DateTimeOffset.UtcNow;

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        var sendEmail = snapshot.IsEnabled(Capability.SecurityAlertEmails);
        var sendSms = snapshot.IsEnabled(Capability.NotificationSms);
        if (!sendEmail || !sendSms)
            logger.LogDebug("Security alert delivery channels dropped — Email={Email} Sms={Sms}", sendEmail, sendSms);

        var channels = NotificationChannel.Internal;
        if (sendEmail) channels |= NotificationChannel.Email;
        if (sendSms) channels |= NotificationChannel.SMS;

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = title,
            Body = body,
            Type = NotificationType.Warning,
            Channels = channels,
            TargetScope = TargetScope.ByUser,
            SentAt = now,
            CreatedByUserId = Guid.Empty
        };
        notificationRepository.Add(notification);
        notificationRepository.AddUserNotifications(
        [
            new UserNotification
            {
                Id = Guid.NewGuid(),
                NotificationId = notification.Id,
                UserId = userId,
                IsRead = false,
                IsArchived = false,
                DeliveredAt = now
            }
        ]);
        await notificationRepository.SaveChangesAsync(cancellationToken);

        await notificationPusher.PushNewNotificationAsync(
            userId,
            new NotificationPushDto(Guid.Empty, notification.Id, title, body, NotificationType.Warning, null, null, null, now),
            cancellationToken);

        // A username-only user (S4b) has no email: the email leg is skipped, never an error.
        if (sendEmail && !string.IsNullOrWhiteSpace(user.Email))
            await emailSender.SendAsync(user.Email, title, body, cancellationToken);

        var phoneNumber = user.PhoneNumbers.FirstOrDefault()?.Number;
        if (sendSms && !string.IsNullOrWhiteSpace(phoneNumber))
        {
            await smsSender.SendAsync(phoneNumber, $"{title}: {body}", cancellationToken);
        }

        logger.LogWarning("Security alert dispatched — UserId={UserId} Type={AlertType}", userId, alertType);
    }

    private static (string Title, string Body) BuildMessage(SecurityAlertType alertType) => alertType switch
    {
        SecurityAlertType.SessionBreachDetected => (
            "Security alert: suspicious activity detected",
            "We detected reuse of an already-rotated session token on your account and signed out every device as a precaution. If this wasn't you, change your password immediately."),

        SecurityAlertType.MfaDisabled => (
            "Two-factor authentication disabled",
            "Two-factor authentication was just turned off on your account and every session was signed out. If you didn't do this, secure your account immediately."),

        SecurityAlertType.AccountDeactivated => (
            "Your account was deactivated",
            "Your account has been deactivated and every session was signed out."),

        SecurityAlertType.PasswordResetByEmail => (
            "Your password was reset",
            "Your password was just reset with an emailed code and every session was signed out. If you did not do this, secure your account immediately."),

        SecurityAlertType.SessionAnomalyDetected => (
            "Unusual activity on one of your sessions",
            "One of your signed-in sessions behaved unusually (for example it was used from a different device or network). It was not signed out. Review your active sessions and sign out any you do not recognise; if this was not you, change your password."),

        SecurityAlertType.NewDeviceLogin => (
            "New sign-in from a device we have not seen",
            "Your account was just signed in to from a browser or device that is new to it. If this was you, there is nothing to do. If it was not, sign out the session in your account settings and change your password."),

        SecurityAlertType.MfaResetRequested => (
            "A two-factor reset was requested",
            "Someone asked to remove every two-factor method from your account. It will only happen after a waiting period, and you can cancel it with the link in the email we sent you. If this was not you, cancel it and change your password."),

        SecurityAlertType.MfaResetCancelled => (
            "The two-factor reset was cancelled",
            "The pending request to remove the two-factor methods from your account was cancelled. Your two-factor sign-in is unchanged."),

        SecurityAlertType.MfaResetCompleted => (
            "Two-factor authentication was reset",
            "After the waiting period, every two-factor method and recovery code was removed from your account and every session was signed out. Sign in with your password and set up two-factor authentication again. If you did not ask for this, secure your account immediately."),

        _ => ("Security alert", "A security-relevant change was made to your account.")
    };
}

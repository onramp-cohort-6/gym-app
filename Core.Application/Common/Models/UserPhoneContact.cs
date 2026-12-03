namespace Core.Application.Common.Models;

/// <summary>A user's phone number as stored (dial code and number may be typed separately); normalise with <c>WhatsAppAddress</c> before sending.</summary>
public sealed record UserPhoneContact(Guid UserId, string? DialCode, string Number);

namespace Core.Application.Common.Options;

/// <summary>
/// How people reach whoever runs this installation, shown on the public download page. Set from the server's
/// environment (<c>Contact__WhatsApp</c>, <c>Contact__Email</c>); empty hides that way of contact.
/// </summary>
public sealed class ContactOptions
{
    public const string SectionName = "Contact";

    /// <summary>International number; spaces, dashes and a leading + are ignored.</summary>
    public string? WhatsApp { get; init; }

    public string? Email { get; init; }
}

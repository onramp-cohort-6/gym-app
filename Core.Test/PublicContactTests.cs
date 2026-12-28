using Core.Application.Common.Options;
using Core.Application.Features.Public.Queries.GetPublicContact;
using Microsoft.Extensions.Options;
using Xunit;

namespace Core.Test;

/// <summary>The public contact details of the download page.</summary>
public sealed class PublicContactTests
{
    private static async Task<PublicContactResponse> ReadAsync(string? whatsApp, string? email)
    {
        var handler = new GetPublicContactQueryHandler(Options.Create(new ContactOptions { WhatsApp = whatsApp, Email = email }));
        var result = await handler.Handle(new GetPublicContactQuery(), CancellationToken.None);
        return result.Value!;
    }

    /// <summary>A written international number comes back as digits and an address is trimmed.</summary>
    [Fact]
    public async Task Configured_values_are_returned_ready_for_links()
    {
        var contact = await ReadAsync("+961 00-000 000", " owner@example.com ");

        Assert.Equal("96100000000", contact.WhatsApp);
        Assert.Equal("owner@example.com", contact.Email);
    }

    /// <summary>Empty or malformed values are left out, so the page hides their buttons.</summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData("", "  ")]
    [InlineData("call us", "not-an-address")]
    [InlineData("123", "a@b.co?bcc=x@y.co")]
    public async Task Empty_or_malformed_values_are_null(string? whatsApp, string? email)
    {
        var contact = await ReadAsync(whatsApp, email);

        Assert.Null(contact.WhatsApp);
        Assert.Null(contact.Email);
    }
}

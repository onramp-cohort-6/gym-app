using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The Data Protection application name is fixed (not the content-root path), so secrets stored by one run of the API
/// stay readable when it runs from another folder.
/// </summary>
[Collection("Integration")]
public sealed class DataProtectionApplicationNameTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task The_application_name_is_fixed_and_not_the_content_root_path()
    {
        await using var ctx = AsAnon();
        var discriminator = ctx.Get<IOptions<DataProtectionOptions>>().Value.ApplicationDiscriminator;

        Assert.Equal("Core.Api", discriminator);
    }

    [Fact]
    public async Task A_protected_value_round_trips_through_the_registered_provider()
    {
        await using var ctx = AsAnon();
        var protector = ctx.Get<IDataProtectionProvider>().CreateProtector("test.purpose.v1");

        Assert.Equal("secret-value", protector.Unprotect(protector.Protect("secret-value")));
    }
}

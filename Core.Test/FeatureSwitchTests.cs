using Xunit;
using Core.Application.Common.Features;
using Core.Domain.Features;

namespace Core.Test;

public class FeatureResolverTests
{
    [Fact]
    public void No_rows_at_any_level_means_inherit_and_is_on()
    {
        Assert.True(FeatureResolver.Resolve(null, null, null));
    }

    [Fact]
    public void Explicit_on_at_every_level_is_on()
    {
        Assert.True(FeatureResolver.Resolve(true, true, true));
    }

    [Theory]
    [InlineData(false, null, null)]
    [InlineData(null, false, null)]
    [InlineData(null, null, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void Any_level_switched_off_turns_the_feature_off(bool? platform, bool? organisation, bool? membership)
    {
        Assert.False(FeatureResolver.Resolve(platform, organisation, membership));
    }
}

public class FeatureRegistryTests
{
    [Fact]
    public void Feature_keys_are_unique()
    {
        var keys = FeatureRegistry.All.Select(f => f.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void Known_key_is_known_and_unknown_key_is_not()
    {
        Assert.True(FeatureRegistry.IsKnown(FeatureRegistry.Keys.SignUp));
        Assert.False(FeatureRegistry.IsKnown("does.not.exist"));
    }
}

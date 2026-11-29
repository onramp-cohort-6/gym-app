using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<PgContainerFixture> { }

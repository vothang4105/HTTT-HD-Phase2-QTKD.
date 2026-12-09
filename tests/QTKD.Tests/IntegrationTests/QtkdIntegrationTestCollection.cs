namespace QTKD.Tests.IntegrationTests;

[CollectionDefinition(Name)]
public class QtkdIntegrationTestCollection : ICollectionFixture<QtkdWebApplicationFactory>
{
    public const string Name = "QTKD Integration Tests";
}

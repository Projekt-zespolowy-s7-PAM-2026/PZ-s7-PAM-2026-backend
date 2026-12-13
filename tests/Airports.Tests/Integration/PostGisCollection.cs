namespace Airports.Tests.Integration;

[CollectionDefinition("Airports PostGIS")]
public sealed class PostGisCollection
    : ICollectionFixture<PostGisFixture>
{
}
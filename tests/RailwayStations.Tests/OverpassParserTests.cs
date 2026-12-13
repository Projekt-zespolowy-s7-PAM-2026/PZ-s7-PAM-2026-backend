using Railway.Stations.Domain;
using Railway.Stations.Overpass;
using Xunit;

namespace RailwayStations.Tests;

public class OverpassParserTests
{
    [Fact]
    public void Parse_ValidNode_ReturnsStation()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52.2297,
              "lon": 21.0122,
              "tags": {
                "name": "Warszawa Centralna",
                "name:en": "Warsaw Central",
                "name:pl": "Warszawa Centralna"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        var station = Assert.Single(result.Stations);

        Assert.Equal(0, result.Skipped);
        Assert.Equal(123L, station.OsmId);
        Assert.Equal(OsmElementType.Node, station.OsmType);
        Assert.Equal("Warszawa Centralna", station.Name);
        Assert.Equal("Warsaw Central", station.NameEn);
        Assert.Equal("Warszawa Centralna", station.NamePl);
        Assert.Equal("PL", station.CountryCode);
        Assert.NotEqual(Guid.Empty, station.Id);
        Assert.Equal(21.0122, station.Location.X, 6);
        Assert.Equal(52.2297, station.Location.Y, 6);
        Assert.Equal(4326, station.Location.SRID);
    }

    [Fact]
    public void Parse_ValidRelation_UsesCenter()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "relation",
              "id": 456,
              "center": {
                "lat": 51.098,
                "lon": 17.037
              },
              "tags": {
                "name": "Wroclaw Glowny"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");
        var station = Assert.Single(result.Stations);

        Assert.Equal(OsmElementType.Relation, station.OsmType);
        Assert.Equal(456L, station.OsmId);
        Assert.Equal(17.037, station.Location.X, 6);
        Assert.Equal(51.098, station.Location.Y, 6);
        Assert.Equal(4326, station.Location.SRID);
        Assert.Equal(0, result.Skipped);
    }

    [Fact]
    public void Parse_MissingName_SkipsStation()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 1,
              "lat": 52.0,
              "lon": 21.0,
              "tags": {}
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Empty(result.Stations);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public void Parse_MissingCoordinates_SkipsStation()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 1,
              "tags": {
                "name": "Station"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Empty(result.Stations);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public void Parse_RelationWithoutCenter_SkipsStation()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "relation",
              "id": 1,
              "tags": {
                "name": "Station"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Empty(result.Stations);
        Assert.Equal(1, result.Skipped);
    }

    [Theory]
    [InlineData(91, 20)]
    [InlineData(-91, 20)]
    [InlineData(50, 181)]
    [InlineData(50, -181)]
    public void Parse_InvalidCoordinates_SkipsStation(
        int latitude, int longitude)
    {
        var json = $$"""
        {
          "elements": [
            {
              "type": "node",
              "id": 1,
              "lat": {{latitude}},
              "lon": {{longitude}},
              "tags": {
                "name": "Station"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Empty(result.Stations);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public void Parse_EmptyElements_ReturnsEmptyResult()
    {
        const string json = """{"elements":[]}""";

        var result = OverpassParser.Parse(json, "PL");

        Assert.Empty(result.Stations);
        Assert.Equal(0, result.Skipped);
    }

    [Fact]
    public void Parse_InvalidJson_ThrowsOverpassException()
    {
        Assert.Throws<OverpassException>(() =>
            OverpassParser.Parse("invalid json", "PL"));
    }

    [Fact]
    public void Parse_MissingElements_ThrowsOverpassException()
    {
        Assert.Throws<OverpassException>(() =>
            OverpassParser.Parse("{}", "PL"));
    }

    [Fact]
    public void Parse_RuntimeError_ThrowsOverpassException()
    {
        const string json = """
        {
          "remark": "runtime error: timeout",
          "elements": []
        }
        """;

        Assert.Throws<OverpassException>(() =>
            OverpassParser.Parse(json, "PL"));
    }

    [Fact]
    public void Parse_DuplicateOsmIds_ReturnsSingleStation()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {"name": "Station A"}
            },
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {"name": "Station B"}
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");
        var station = Assert.Single(result.Stations);

        Assert.Equal("Station B", station.Name);
    }

    [Fact]
    public void Parse_SameIdDifferentOsmTypes_KeepsBoth()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {"name": "Station A"}
            },
            {
              "type": "relation",
              "id": 123,
              "center": {"lat": 52, "lon": 21},
              "tags": {"name": "Station B"}
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Equal(2, result.Stations.Count);
    }

    [Fact]
    public void Parse_InternationalName_IsUsedAsEnglishFallback()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {
                "name": "Station",
                "int_name": "International Station"
              }
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Equal(
            "International Station",
            Assert.Single(result.Stations).NameEn);
    }

    [Fact]
    public void Parse_StationName_IsTrimmed()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {"name": "  Station  "}
            }
          ]
        }
        """;

        var result = OverpassParser.Parse(json, "PL");

        Assert.Equal("Station", Assert.Single(result.Stations).Name);
    }
}

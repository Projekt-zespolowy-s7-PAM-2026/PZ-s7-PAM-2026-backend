using Michi.API.DTOs.Trips;
using Michi.API.Models;
using Riok.Mapperly.Abstractions;

namespace Michi.API.Mappers;

[Mapper]
[UseStaticMapper(typeof(GeometryMapper))]
[UseStaticMapper(typeof(PlaceMapper))]
public static partial class TripMapper
{
    [MapperIgnoreSource(nameof(Trip.User))]
    [MapperIgnoreSource(nameof(Trip.Posts))]
    [MapperIgnoreSource(nameof(Trip.Photos))]
    public static partial TripDto ToDto(this Trip trip);

    [MapperIgnoreSource(nameof(TripStage.Trip))]
    [MapperIgnoreSource(nameof(TripStage.StartPlace))]
    [MapperIgnoreSource(nameof(TripStage.DestinationPlace))]
    [MapperIgnoreSource(nameof(TripStage.Photos))]
    public static partial TripStageDto ToDto(this TripStage stage);
}

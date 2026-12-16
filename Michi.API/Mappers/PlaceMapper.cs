using Michi.API.DTOs.Places;
using Michi.API.Models;
using Riok.Mapperly.Abstractions;

namespace Michi.API.Mappers;

[Mapper]
[UseStaticMapper(typeof(GeometryMapper))]
public static partial class PlaceMapper
{
    [MapperIgnoreSource(nameof(Place.Trip))]
    public static partial PlaceDto ToDto(this Place place);
}

SELECT "Id", "OsmType", "OsmId", "Name", "CountryCode", "Location", "NameEn", "NamePl"
FROM railway_stations
WHERE ST_DWithin("Location", ST_SetSRID(ST_MakePoint($1, $2), 4326)::geography, $3)
ORDER BY ST_Distance("Location", ST_SetSRID(ST_MakePoint($1, $2), 4326)::geography)
LIMIT $4
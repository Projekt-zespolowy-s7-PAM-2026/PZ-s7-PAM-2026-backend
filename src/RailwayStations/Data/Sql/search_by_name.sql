SELECT "Id", "OsmType", "OsmId", "Name", "CountryCode", "Location", "NameEn", "NamePl"
FROM railway_stations
WHERE "Name" ILIKE $1 OR "NameEn" ILIKE $1 OR "NamePl" ILIKE $1
ORDER BY ("Name" ILIKE $2 OR "NameEn" ILIKE $2 OR "NamePl" ILIKE $2) IS TRUE DESC, length("Name"), "Name"
LIMIT $3
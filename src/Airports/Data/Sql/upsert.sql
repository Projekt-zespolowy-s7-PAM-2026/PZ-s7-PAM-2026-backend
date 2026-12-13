INSERT INTO airports
(
    "Id",
    "OurAirportsId",
    "Name",
    "IataCode",
    "IcaoCode",
    "City",
    "Country",
    "Location"
)
VALUES
(
    @id,
    @sourceId,
    @name,
    @iata,
    @icao,
    @city,
    @country,
    ST_SetSRID(
        ST_MakePoint(@longitude, @latitude),
        4326
    )::geography
)
ON CONFLICT ("OurAirportsId")
DO UPDATE SET
    "Name" = EXCLUDED."Name",
    "IataCode" = EXCLUDED."IataCode",
    "IcaoCode" = EXCLUDED."IcaoCode",
    "City" = EXCLUDED."City",
    "Country" = EXCLUDED."Country",
    "Location" = EXCLUDED."Location"
WHERE
    airports."Name" IS DISTINCT FROM EXCLUDED."Name"
    OR airports."IataCode" IS DISTINCT FROM EXCLUDED."IataCode"
    OR airports."IcaoCode" IS DISTINCT FROM EXCLUDED."IcaoCode"
    OR airports."City" IS DISTINCT FROM EXCLUDED."City"
    OR airports."Country" IS DISTINCT FROM EXCLUDED."Country"
    OR ST_AsBinary(airports."Location"::geometry)
        IS DISTINCT FROM
        ST_AsBinary(EXCLUDED."Location"::geometry);
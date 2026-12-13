SELECT
    "Id",
    "Name",
    "IataCode",
    "IcaoCode",
    "City",
    "Country",
    ST_Y("Location"::geometry) AS latitude,
    ST_X("Location"::geometry) AS longitude
FROM airports
WHERE
    "IataCode" = UPPER(@query)
    OR "IcaoCode" = UPPER(@query)
    OR STRPOS(LOWER("City"), LOWER(@query)) > 0
    OR STRPOS(LOWER("Name"), LOWER(@query)) > 0
ORDER BY
    CASE
        WHEN "IataCode" = UPPER(@query) THEN 0
        WHEN "IcaoCode" = UPPER(@query) THEN 1
        WHEN LOWER("City") = LOWER(@query) THEN 2
        WHEN LOWER("Name") = LOWER(@query) THEN 3
        ELSE 4
    END,
    "Name",
    "IataCode"
LIMIT @limit;

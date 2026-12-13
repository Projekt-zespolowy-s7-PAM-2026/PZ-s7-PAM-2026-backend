INSERT INTO railway_stations AS s ("Id", "OsmType", "OsmId", "Name", "CountryCode", "Location", "NameEn", "NamePl")
SELECT t.id, t.osm_type, t.osm_id, t.name, t.country_code,
       ST_SetSRID(ST_MakePoint(t.lon, t.lat), 4326)::geography,
       t.name_en, t.name_pl
FROM unnest($1::uuid[], $2::smallint[], $3::bigint[], $4::text[], $5::text[],
            $6::double precision[], $7::double precision[],
            $8::text[], $9::text[])
     AS t(id, osm_type, osm_id, name, country_code, lon, lat, name_en, name_pl)
ON CONFLICT ("OsmType", "OsmId") DO UPDATE
SET "Name" = EXCLUDED."Name",
    "CountryCode" = EXCLUDED."CountryCode",
    "Location" = EXCLUDED."Location",
    "NameEn" = EXCLUDED."NameEn",
    "NamePl" = EXCLUDED."NamePl"
WHERE s."Name" IS DISTINCT FROM EXCLUDED."Name"
   OR s."NameEn" IS DISTINCT FROM EXCLUDED."NameEn"
   OR s."NamePl" IS DISTINCT FROM EXCLUDED."NamePl"
   OR s."CountryCode" IS DISTINCT FROM EXCLUDED."CountryCode"
   OR ST_AsBinary(s."Location") IS DISTINCT FROM ST_AsBinary(EXCLUDED."Location")
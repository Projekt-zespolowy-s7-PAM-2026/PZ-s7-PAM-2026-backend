CREATE EXTENSION IF NOT EXISTS postgis;
CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE TABLE railway_stations (
    "Id"          uuid                   NOT NULL PRIMARY KEY,
    "OsmType"     smallint               NOT NULL,
    "OsmId"       bigint                 NOT NULL,
    "Name"        text                   NOT NULL,
    "CountryCode" character(2)           NOT NULL,
    "Location"    geography(Point, 4326) NOT NULL,
    CONSTRAINT ux_railway_stations_osm UNIQUE ("OsmType", "OsmId")
);

CREATE INDEX ix_railway_stations_location ON railway_stations USING gist ("Location");
CREATE INDEX ix_railway_stations_name_trgm ON railway_stations USING gin ("Name" gin_trgm_ops);
ALTER TABLE railway_stations ADD COLUMN "NameEn" text, ADD COLUMN "NamePl" text;
CREATE INDEX ix_railway_stations_name_en_trgm ON railway_stations USING gin ("NameEn" gin_trgm_ops);
CREATE INDEX ix_railway_stations_name_pl_trgm ON railway_stations USING gin ("NamePl" gin_trgm_ops);
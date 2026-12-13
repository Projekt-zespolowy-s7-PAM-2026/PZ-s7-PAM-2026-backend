# Airports – baza danych lotnisk

## Cel modułu

Moduł odpowiada za import, przechowywanie oraz wyszukiwanie danych lotnisk na potrzeby generowania tras i usług geograficznych systemu Michi.

Realizacja Issue #19 (GitHub #63).

## Technologie

- .NET 10
- Entity Framework Core 10.0.16
- Npgsql 10.0.4
- PostgreSQL 16
- PostGIS 3.4
- NetTopologySuite
- CsvHelper 33.1.0
- ASP.NET Core Minimal API
- xUnit
- Testcontainers

## Struktura modułu

```text
src/Airports/
├── Contracts/
├── Data/
│   ├── Migrations/
│   └── Sql/
├── Domain/
├── Extensions/
├── Ingestion/
├── OurAirports/
├── Airports.csproj
├── Program.cs
└── README.md
```

## Model danych

Tabela `public.airports`:

| Kolumna | Typ | Opis |
|---|---|---|
| Id | UUID | Identyfikator wewnętrzny |
| OurAirportsId | bigint | Identyfikator źródłowy |
| Name | text | Nazwa lotniska |
| IataCode | varchar(3) | Kod IATA |
| IcaoCode | varchar(4), nullable | Kod ICAO |
| City | text | Miasto |
| Country | text | Dwuliterowy kod kraju |
| Location | geography(Point,4326) | Współrzędne geograficzne WGS84 |

### Indeksy

| Indeks | Typ |
|---|---|
| ux_airports_source_id | UNIQUE B-Tree |
| ux_airports_iata_code | UNIQUE B-Tree |
| ix_airports_icao_code | B-Tree |
| ix_airports_city | B-Tree |
| ix_airports_location | GiST |

Współrzędne zapisywane są w kolejności longitude, latitude, z SRID 4326.

## Źródło danych

Dane pochodzą z publicznego zbioru OurAirports:

https://ourairports.com/data/

Plik źródłowy:

https://ourairports.com/data/airports.csv

### Kryteria filtrowania

Import obejmuje lotniska spełniające następujące warunki:

- Typ: `large_airport`, `medium_airport` lub `small_airport`.
- Regularne połączenia: `scheduled_service=yes`.
- Poprawny, trzyliterowy kod IATA.
- Poprawne współrzędne geograficzne.
- Poprawny identyfikator źródłowy.
- Niepusta nazwa i dwuliterowy kod kraju.

Lotniska zamknięte, heliporty oraz pozostałe nieobsługiwane typy są pomijane.

Niepoprawny lub brakujący kod ICAO zapisywany jest jako NULL.

Kryterium regularnych połączeń stanowi przybliżenie zbioru lotnisk pasażerskich. Nie gwarantuje wykluczenia wszystkich lotnisk cargo ani uwzględnienia wszystkich lotnisk obsługujących wyłącznie loty czarterowe.

## Uruchomienie importu

Wszystkie polecenia należy wykonywać z głównego katalogu repozytorium.

### 1. Uruchom PostgreSQL

```powershell
docker compose -f docker-compose.dev.yml up -d db
```

### 2. Pobierz dane źródłowe

```powershell
New-Item -ItemType Directory -Force `
    -Path src/Airports/Data/Source
```

```powershell
Invoke-WebRequest `
    -Uri "https://ourairports.com/data/airports.csv" `
    -OutFile "src/Airports/Data/Source/airports.csv"
```

### 3. Skonfiguruj połączenie z bazą

Importer wykorzystuje zmienną środowiskową `AIRPORTS_DB`.

W środowisku lokalnym można skonfigurować ją na podstawie działającego kontenera PostgreSQL:

```powershell
$dbEnv = docker inspect michi-db `
    --format '{{json .Config.Env}}' |
    ConvertFrom-Json

$dbPassword = ($dbEnv |
    Where-Object { $_ -like "POSTGRES_PASSWORD=*" }) `
    -replace '^POSTGRES_PASSWORD=', ''

$builder = New-Object System.Data.Common.DbConnectionStringBuilder

$builder["Host"] = "localhost"
$builder["Port"] = 5432
$builder["Database"] = "michi_db"
$builder["Username"] = "michi"
$builder["Password"] = $dbPassword

$env:AIRPORTS_DB = $builder.ConnectionString
```

W przypadku niestandardowej konfiguracji należy dostosować port, nazwę bazy oraz użytkownika.

Danych dostępowych nie należy zapisywać w repozytorium.

### 4. Uruchom importer

```powershell
dotnet run --project src/Airports/Airports.csproj `
    -c Release -- src/Airports/Data/Source/airports.csv
```

Importer automatycznie wykonuje migracje EF Core, filtruje dane i zapisuje je w PostgreSQL.

### Mechanizm aktualizacji

Import wykorzystuje PostgreSQL UPSERT:

```sql
INSERT INTO airports (...)
VALUES (...)
ON CONFLICT ("OurAirportsId")
DO UPDATE SET ...;
```

Operacje wykonywane są w transakcji, w partiach po maksymalnie 1000 rekordów.

Ponowny import identycznych danych:

- Nie tworzy duplikatów.
- Zachowuje wewnętrzne identyfikatory UUID.
- Nie aktualizuje niezmienionych rekordów.

Importer nie usuwa automatycznie lotnisk, które zniknęły z kolejnej wersji zbioru źródłowego.

## REST API

### Wyszukiwanie lotnisk

```http
GET /api/airports/search?q={query}
```

Obsługiwane kryteria:

- Kod IATA.
- Kod ICAO.
- Miasto.
- Nazwa lotniska.

Wyszukiwanie ignoruje wielkość liter i otaczające spacje.

Dokładne dopasowania kodów mają pierwszeństwo przed dopasowaniami tekstowymi.

Maksymalna liczba wyników: 20.

Maksymalna długość zapytania po usunięciu otaczających spacji: 100 znaków.

### Przykład

```powershell
curl.exe "http://localhost:9090/api/airports/search?q=WAW"
```

Przykładowa odpowiedź HTTP 200:

```json
[
  {
    "id": "01a2706a-4783-7bcc-bc0e-fbd86f7292c8",
    "name": "Warsaw Chopin Airport",
    "iataCode": "WAW",
    "icaoCode": "EPWA",
    "city": "Warsaw",
    "country": "PL",
    "latitude": 52.165699,
    "longitude": 20.9671
  }
]
```

Identyfikator UUID zależy od konkretnego importu.

### Kody odpowiedzi

| Kod | Znaczenie |
|---|---|
| 200 | Poprawne wyszukiwanie |
| 200 + [] | Brak wyników |
| 400 | Brakujące, puste lub zbyt długie zapytanie |
| 500 | Nieobsłużony błąd serwera |

Zapytania SQL wykorzystują parametry zamiast bezpośredniego wstawiania danych użytkownika do poleceń SQL.

## Wyszukiwanie przestrzenne

Przykład wyszukania pięciu najbliższych lotnisk względem centrum Warszawy:

```sql
SELECT
    "Name",
    "IataCode",
    ST_Distance(
        "Location",
        ST_SetSRID(
            ST_MakePoint(21.0122, 52.2297),
            4326
        )::geography
    ) / 1000 AS distance_km
FROM airports
ORDER BY "Location" <->
    ST_SetSRID(
        ST_MakePoint(21.0122, 52.2297),
        4326
    )::geography
LIMIT 5;
```

Operator KNN `<->` umożliwia wykorzystanie indeksu GiST. Kolejność dla typu geography opiera się na odległości sferycznej, natomiast ST_Distance domyślnie oblicza odległość elipsoidalną.

## Wyniki importu

Stan zweryfikowany 13.12.2026:

| Parametr | Wynik |
|---|---:|
| Liczba lotnisk | 4008 |
| Kraje i terytoria | 233 |
| Unikalne kody IATA | 4008 |
| Unikalne identyfikatory źródłowe | 4008 |
| Poprawny SRID 4326 | 4008 |
| Brak kodu ICAO | 85 |
| Brak miasta | 67 |
| Niepoprawne lokalizacje | 0 |
| Zmodyfikowane rekordy przy ponownym identycznym imporcie | 0 |

Liczba lotnisk może ulec zmianie wraz z aktualizacją zbioru OurAirports.

## Wydajność

Lokalne pomiary PostgreSQL wykonane przy użyciu EXPLAIN ANALYZE:

| Operacja | Indeks | Czas wykonania |
|---|---|---:|
| Wyszukanie 5 najbliższych lotnisk | GiST | 6,842 ms |
| Dokładne wyszukanie IATA WAW | B-Tree | 0,046 ms |

PostgreSQL samodzielnie wybrał odpowiednie indeksy.

Pomiary dotyczą pojedynczych zapytań SQL w lokalnym środowisku, a nie pełnego czasu odpowiedzi HTTP.

## Testy

Uruchomienie wszystkich testów:

```powershell
dotnet test Michi.slnx -c Release
```

Testy modułu Airports:

```powershell
dotnet test tests/Airports.Tests/Airports.Tests.csproj `
    -c Release
```

Testy endpointu:

```powershell
dotnet test tests/Michi.API.IntegrationTests/Michi.API.IntegrationTests.csproj `
    -c Release `
    --filter "FullyQualifiedName~AirportSearchEndpointTests"
```

### Wyniki testów

| Rodzaj | Liczba zaliczonych |
|---|---:|
| Testy jednostkowe Airports | 29 |
| Testy integracyjne Airports | 17 |
| Testy HTTP Airports | 21 |
| Dotychczasowe testy API | 4 |
| Łącznie | 71 |

Testy integracyjne wykorzystują izolowane kontenery PostgreSQL/PostGIS i nie modyfikują lokalnej bazy deweloperskiej.

Do ich uruchomienia wymagany jest działający Docker.

## Bezpieczeństwo i przechowywanie danych

Pliki źródłowe CSV, dodatkowe dane weryfikacyjne, raporty i lokalne dane dostępowe nie są przechowywane w repozytorium Git.

Audyt pakietów NuGet przeprowadzony 13.12.2026 nie wykazał znanych podatności w żadnym z pięciu projektów rozwiązania.

## Zależności

Issue #47 – konfiguracja EF Core 10 z Npgsql i NetTopologySuite dla PostGIS.

Moduł wykorzystuje własny AirportDbContext oraz osobną tabelę historii migracji `__AirportsMigrationsHistory`.

Integracja z docelową wspólną konfiguracją EF Core wymaga uzgodnienia z zespołem.
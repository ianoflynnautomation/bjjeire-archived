---
description: MongoDB, seeder, and data conventions
paths:
  - src/BjjEire.Infrastructure/
  - src/BjjEire.Seeder/
---

# MongoDB Conventions

## Connection
- Connection string via `ConnectionStrings__Mongodb` environment variable
- Format: `mongodb://{user}:{password}@{host}:{port}/{db}?authSource=admin&authMechanism=SCRAM-SHA-256`
- Local dev: set in `docker-compose.override.local.yml` or `.env`

## Document IDs
- All IDs are MongoDB ObjectId strings (24-char hex)
- Generate for seeder: `crypto.randomBytes(12).toString('hex').padStart(24, '0')`

## GeoJSON
- Coordinates stored as `[longitude, latitude]` — GeoJSON order, NOT lat/lon
- Location object: `{ "type": "Point", "coordinates": [lng, lat] }`

## Seeder (`src/BjjEire.Seeder/`)
- Data files in `src/BjjEire.Seeder/data/*.json`
- `gyms.json` — canonical list of all gyms
- `events.json` — canonical list of all events
- Run seeder: `dotnet run --project src/BjjEire.Seeder`
- `isAvailable` in `TrialOffer` must be `false` or `true` — never `null` (non-nullable bool)

## Indexes
- **Single source of truth:** `MongoIndexCatalog.EnsureAllAsync` in `BjjEire.Infrastructure/Data/Mongo/`. Both the API (via `MongoIndexInitializer`, an `IHostedService` that ensures indexes at startup) and the seeder's `IndexRunner` call it. Add new indexes there — do not create indexes ad hoc.
- Index creation is idempotent; the API re-ensures on every boot so query performance never depends on the seeder having run.
- Current indexes match the paginated-list query shapes:
  - `Gym`: `ix_gym_status_county_name` (Status → County → Name)
  - `BjjEvent`: `ix_event_isActive_endDate` (default list + deactivator sweep), `ix_event_county_isActive` (county-filtered list), `ttl_event_expiresAt` (TTL, single-field on `ExpiresAt`). The `CreatedOnUtc` list sort is in-memory — acceptable at directory scale.
  - `Competition`: `ix_competition_isActive_endDate`, `ix_competition_slug_unique` (unique), `ttl_competition_expiresAt` (TTL)
  - `Store`: `ix_store_isActive_name`
- No geospatial (`2dsphere`) or text indexes exist — coordinates are stored/returned but never queried by proximity, and county is filtered by enum equality, not text search. Add a `2dsphere` on `Location.Coordinates` (GeoJSON `[lng, lat]`) or a text index only when a proximity/search feature actually lands.

## Repository Pattern
- `UpdateFieldAsync<T>(id, fieldExpr, value)` for partial updates — avoids full replace
- All methods accept and propagate `CancellationToken`
- Use `FindOneAndUpdateAsync` with `ReturnDocument.After` when you need the updated doc

## Cache Invalidation
- Tag: `CacheKey.GymsTag` / `CacheKey.EventsTag`
- Always call `hybridCache.RemoveByTagAsync(tag)` after any write/update

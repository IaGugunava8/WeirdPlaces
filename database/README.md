# Weird Places — Database

SQL Server, one database, one SQL schema per backend module.

| Script | What it does |
|---|---|
| `schema/001_initial_schema.sql` | Creates all schemas, tables, constraints, indexes. Run against an empty DB. |
| `schema/002_user_passwords.sql` | Adds `PasswordHash` to `identity.Users` for sign-in. |
| `schema/003_places_is_cult.sql` | Adds the nullable `IsCult` flag to `places.Places`. |
| `schema/004_taxonomy_timestamps.sql` | Adds `CreatedAt` and `UpdatedAt` to categories, moods and tags. |
| `seed/001_reference_data.sql` | Tbilisi, 14 neighborhoods, categories, moods, tags. Re-runnable. |
| `seed/002_sample_places.sql` | Sample Tbilisi places, collections and an itinerary (draft content). Re-runnable. |

These scripts are the **source of truth** for the schema. `backend/src/WeirdPlaces.Migrator`
applies them with DbUp: schema scripts run once each, in name order; seed scripts run every time.
EF Core maps onto the tables but does not manage migrations. See `backend/README.md` for why.

To change the schema, add the next numbered script (`schema/005_<what>.sql`). Never edit a
script that has already been applied anywhere.

Running the scripts by hand also works:

```bash
sqlcmd -S localhost -d WeirdPlaces -i schema/001_initial_schema.sql
sqlcmd -S localhost -d WeirdPlaces -i schema/002_user_passwords.sql
sqlcmd -S localhost -d WeirdPlaces -i schema/003_places_is_cult.sql
sqlcmd -S localhost -d WeirdPlaces -i schema/004_taxonomy_timestamps.sql
sqlcmd -S localhost -d WeirdPlaces -i seed/001_reference_data.sql
sqlcmd -S localhost -d WeirdPlaces -i seed/002_sample_places.sql
```

## Modules

| Schema | Owns | Depends on |
|---|---|---|
| `geo` | Cities, Neighborhoods | — |
| `places` | Places, Categories, Moods, Tags, Photos, OpeningHours | geo, identity |
| `collections` | Collections, CollectionItems | geo, places, identity |
| `itineraries` | Itineraries, ItineraryStops | geo, places, identity |
| `identity` | Users | — |

Dependencies only point "downstream" (collections → places, never places → collections),
which keeps module boundaries honest and makes it possible to split a module out later.

## ER diagram

```mermaid
erDiagram
    Cities ||--o{ Neighborhoods : has
    Cities ||--o{ Places : contains
    Neighborhoods |o--o{ Places : "located in"
    Categories ||--o{ Categories : parent
    Categories ||--o{ Places : "primary category"
    Places ||--o{ PlaceCategories : ""
    Categories ||--o{ PlaceCategories : ""
    Places ||--o{ PlaceMoods : ""
    Moods ||--o{ PlaceMoods : ""
    Places ||--o{ PlaceTags : ""
    Tags ||--o{ PlaceTags : ""
    Places ||--o{ PlacePhotos : has
    Places ||--o{ OpeningHours : has
    Users |o--o{ Places : authors
    Users ||--o{ Collections : owns
    Cities |o--o{ Collections : "scoped to"
    Collections ||--o{ CollectionItems : lists
    Places ||--o{ CollectionItems : "appears in"
    Users ||--o{ Itineraries : owns
    Cities ||--o{ Itineraries : "set in"
    Itineraries ||--o{ ItineraryStops : "stops at"
    Places ||--o{ ItineraryStops : visited

    Places {
        uniqueidentifier Id PK
        int CityId FK
        int NeighborhoodId FK
        int PrimaryCategoryId FK
        varchar Slug "unique per city"
        nvarchar Name
        nvarchar WhyItsWeird
        nvarchar HowToFind
        tinyint WeirdnessLevel "1-5"
        tinyint PriceLevel "0-4"
        bit IsSurpriseEligible
        geography Location "SRID 4326"
        tinyint Status
    }
    PlaceMoods {
        uniqueidentifier PlaceId PK
        int MoodId PK
        tinyint Intensity "1-5"
    }
    Collections {
        uniqueidentifier Id PK
        tinyint Kind "Editorial | User"
        uniqueidentifier OwnerId FK
        tinyint Visibility
        tinyint Status
    }
    ItineraryStops {
        uniqueidentifier Id PK
        uniqueidentifier ItineraryId FK
        uniqueidentifier PlaceId FK
        tinyint DayNumber
        smallint StopOrder
        tinyint TransportToNext
    }
```

Each translatable table (Cities, Neighborhoods, Categories, Moods, Tags, Places, Collections,
Itineraries) has a matching `*Translations` table keyed on `(Id, LanguageCode)`. They're left
out of the diagram to keep it readable.

## How the features map onto the schema

- **Curated collections**: `collections.Collections` with `Kind = Editorial`, plus an editor's
  `Note` on each `CollectionItems` row saying why the place belongs in the list.
- **Mood discovery**: `places.PlaceMoods.Intensity` lets results be *ranked*, not just filtered.
  For example, "cozy" returns places where coziness is a defining trait first.
- **Surprise Me**: picks a random place that is published, has `IsSurpriseEligible = 1` and is
  in the chosen city, optionally limited to a weirdness range or mood. The filtered index
  `IX_Places_Surprise` covers that query.
- **Map**: `places.Places.Location` is a `geography` point with a spatial index, for viewport
  and "near me" queries. EF Core maps it through NetTopologySuite, and MapLibre receives GeoJSON
  from the API.
- **Itineraries**: ordered stops across days, with a suggested time, how long to stay, and how
  to get to the next stop (walk, metro, cable car...).

## Key decisions

1. **Cities are rows, not assumptions.** Every place, itinerary and neighborhood carries a
   `CityId`, and slugs are unique *per city*. Launching a second city is a data change, not a
   schema change.
2. **A place's neighborhood must be in the same city.** This is enforced by a composite foreign
   key, `(CityId, NeighborhoodId) → Neighborhoods(CityId, Id)`.
3. **GUID keys for content, INT keys for lookups.** Content ids are sequential GUIDs, so they
   don't fragment the index and can be shown in URLs or created by clients. Lookup tables use
   small integers.
4. **English on the base table, translations alongside it.** Reads fall back to English when a
   translation is missing. `LocalName` and `LocalAddress` sit on the place itself because they
   are facts about the place (the sign on the door, the address to show a taxi driver), not
   translations.
5. **Content that's specific to weird places.** `WhyItsWeird`, `HowToFind`, `InsiderTip`,
   `WeirdnessLevel`, `IsHiddenGem` and `HoursNote` ("whenever the owner wakes up") give the
   editorial voice its own fields. A generic directory schema wouldn't have them.
6. **Places go stale, so the schema tracks it.** `LastVerifiedAt` and the statuses
   `TemporarilyClosed` and `PermanentlyClosed` keep closed places in the archive instead of
   deleting them.
7. **User collections and itineraries come later without new tables.** `Kind`, `OwnerId` and
   `Visibility` already exist. User slugs only need to be unique per owner (filtered unique
   indexes).
8. **Foreign keys across modules are allowed, but only downstream.** In a single database,
   referential integrity matters more than strict isolation between modules. If a module is
   ever split out, its foreign keys become ids checked by the application.
9. **Optimistic concurrency.** A `RowVersion` column on the tables editors work on (Places,
   Collections, Itineraries) prevents silent overwrites in the CMS.

## Planned for later (not in the scripts yet)

- `submissions.PlaceSubmissions`: community-suggested places with a review workflow
  (Pending → Approved / Rejected). An approved submission becomes a draft `places.Places` row.
- `engagement.SavedPlaces`, `engagement.Visits`: "been there" and "want to go" lists, which
  feed personalized discovery.
- `places.PlaceSuggestedEdits`: "this place closed" and "hours changed" reports from readers.
- Full-text index on Places (Name, Tagline, Description) for search.
- ASP.NET Core Identity tables in the `identity` schema (logins, roles, tokens).

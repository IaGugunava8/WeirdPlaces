/* =====================================================================
   Weird Places — initial schema (SQL Server 2019+)
   ---------------------------------------------------------------------
   One database, one SQL schema per module:
     geo          cities, neighborhoods
     places       places and their taxonomy (categories, moods, tags)
     collections  curated (and later user-made) lists of places
     itineraries  ordered routes through places
     identity     users (editors now, community later)

   Conventions
     - Main entities: UNIQUEIDENTIFIER keys (NEWSEQUENTIALID) so ids are
       safe to expose in URLs/APIs and to create outside the DB later.
     - Lookup tables: small INT/TINYINT keys.
     - Public URLs use slugs; ids stay internal-ish.
     - Timestamps are UTC, DATETIME2(0).
     - English is the canonical language on base tables; other languages
       go in *Translations tables (ka = Georgian, ru = Russian, ...).
     - Status columns are TINYINT backed by C# enums, with CHECKs.

   Run against an empty database. Filtered and spatial indexes need these:
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
CREATE SCHEMA geo;
GO
CREATE SCHEMA places;
GO
CREATE SCHEMA collections;
GO
CREATE SCHEMA itineraries;
GO
CREATE SCHEMA [identity];
GO

/* =====================================================================
   identity
   Kept minimal: editors need to exist as authors from day one.
   ASP.NET Core Identity tables (logins, claims, ...) can be added to this
   schema later and keyed on the same Id.
   ===================================================================== */

CREATE TABLE [identity].Users (
    Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Users_Id DEFAULT NEWSEQUENTIALID(),
    Email           NVARCHAR(256)    NOT NULL,
    DisplayName     NVARCHAR(100)    NOT NULL,
    Bio             NVARCHAR(1000)   NULL,
    AvatarUrl       NVARCHAR(500)    NULL,
    Role            TINYINT          NOT NULL CONSTRAINT DF_Users_Role DEFAULT 0, -- 0 Member, 1 Contributor, 2 Editor, 3 Admin
    IsActive        BIT              NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Users PRIMARY KEY (Id),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role CHECK (Role BETWEEN 0 AND 3)
);

/* =====================================================================
   geo
   Cities are first-class so expanding beyond Tbilisi is data, not schema.
   ===================================================================== */

CREATE TABLE geo.Cities (
    Id              INT IDENTITY(1,1) NOT NULL,
    Slug            VARCHAR(64)      NOT NULL,          -- 'tbilisi'
    Name            NVARCHAR(100)    NOT NULL,          -- 'Tbilisi'
    CountryCode     CHAR(2)          NOT NULL,          -- ISO 3166-1 alpha-2, 'GE'
    TimeZone        VARCHAR(64)      NOT NULL,          -- IANA, 'Asia/Tbilisi'
    Center          GEOGRAPHY        NOT NULL,          -- default map center (SRID 4326)
    DefaultZoom     DECIMAL(4,2)     NOT NULL CONSTRAINT DF_Cities_DefaultZoom DEFAULT 12,
    Intro           NVARCHAR(2000)   NULL,              -- editorial blurb for the city page
    CoverImageUrl   NVARCHAR(500)    NULL,
    IsLive          BIT              NOT NULL CONSTRAINT DF_Cities_IsLive DEFAULT 0, -- visible to the public
    CreatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Cities_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Cities_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Cities PRIMARY KEY (Id),
    CONSTRAINT UQ_Cities_Slug UNIQUE (Slug)
);

CREATE TABLE geo.CityTranslations (
    CityId          INT              NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,          -- BCP 47: 'ka', 'ru'
    Name            NVARCHAR(100)    NOT NULL,
    Intro           NVARCHAR(2000)   NULL,
    CONSTRAINT PK_CityTranslations PRIMARY KEY (CityId, LanguageCode),
    CONSTRAINT FK_CityTranslations_City FOREIGN KEY (CityId) REFERENCES geo.Cities (Id) ON DELETE CASCADE
);

CREATE TABLE geo.Neighborhoods (
    Id              INT IDENTITY(1,1) NOT NULL,
    CityId          INT              NOT NULL,
    Slug            VARCHAR(64)      NOT NULL,          -- unique within a city
    Name            NVARCHAR(100)    NOT NULL,
    Description     NVARCHAR(2000)   NULL,
    Boundary        GEOGRAPHY        NULL,              -- polygon; optional until drawn
    CreatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Neighborhoods_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Neighborhoods_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Neighborhoods PRIMARY KEY (Id),
    CONSTRAINT UQ_Neighborhoods_City_Slug UNIQUE (CityId, Slug),
    CONSTRAINT UQ_Neighborhoods_City_Id UNIQUE (CityId, Id),   -- target for Places' composite FK
    CONSTRAINT FK_Neighborhoods_City FOREIGN KEY (CityId) REFERENCES geo.Cities (Id)
);

CREATE TABLE geo.NeighborhoodTranslations (
    NeighborhoodId  INT              NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    Description     NVARCHAR(2000)   NULL,
    CONSTRAINT PK_NeighborhoodTranslations PRIMARY KEY (NeighborhoodId, LanguageCode),
    CONSTRAINT FK_NeighborhoodTranslations_Neighborhood FOREIGN KEY (NeighborhoodId) REFERENCES geo.Neighborhoods (Id) ON DELETE CASCADE
);

/* =====================================================================
   places — taxonomy
   Categories answer "what is it?"  (café, courtyard, bathhouse...)
   Moods answer "how will it feel?" (cozy, eerie, chaotic, contemplative...)
   Tags are free-form extras        (soviet, rooftop, cash-only, cats...)
   ===================================================================== */

CREATE TABLE places.Categories (
    Id              INT IDENTITY(1,1) NOT NULL,
    ParentId        INT              NULL,              -- two levels: 'Eat & Drink' > 'Café'
    Slug            VARCHAR(64)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    Description     NVARCHAR(500)    NULL,
    IconKey         VARCHAR(64)      NULL,              -- frontend icon / map marker
    SortOrder       INT              NOT NULL CONSTRAINT DF_Categories_SortOrder DEFAULT 0,
    CONSTRAINT PK_Categories PRIMARY KEY (Id),
    CONSTRAINT UQ_Categories_Slug UNIQUE (Slug),
    CONSTRAINT FK_Categories_Parent FOREIGN KEY (ParentId) REFERENCES places.Categories (Id)
);

CREATE TABLE places.Moods (
    Id              INT IDENTITY(1,1) NOT NULL,
    Slug            VARCHAR(64)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    Prompt          NVARCHAR(200)    NULL,              -- UI copy: 'I want to feel like a time traveller'
    ColorHex        CHAR(7)          NULL,              -- '#C2410C'
    SortOrder       INT              NOT NULL CONSTRAINT DF_Moods_SortOrder DEFAULT 0,
    CONSTRAINT PK_Moods PRIMARY KEY (Id),
    CONSTRAINT UQ_Moods_Slug UNIQUE (Slug),
    CONSTRAINT CK_Moods_ColorHex CHECK (ColorHex IS NULL OR ColorHex LIKE '#[0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f][0-9A-Fa-f]')
);

CREATE TABLE places.Tags (
    Id              INT IDENTITY(1,1) NOT NULL,
    Slug            VARCHAR(64)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    CONSTRAINT PK_Tags PRIMARY KEY (Id),
    CONSTRAINT UQ_Tags_Slug UNIQUE (Slug)
);

CREATE TABLE places.CategoryTranslations (
    CategoryId      INT              NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    Description     NVARCHAR(500)    NULL,
    CONSTRAINT PK_CategoryTranslations PRIMARY KEY (CategoryId, LanguageCode),
    CONSTRAINT FK_CategoryTranslations_Category FOREIGN KEY (CategoryId) REFERENCES places.Categories (Id) ON DELETE CASCADE
);

CREATE TABLE places.MoodTranslations (
    MoodId          INT              NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    Prompt          NVARCHAR(200)    NULL,
    CONSTRAINT PK_MoodTranslations PRIMARY KEY (MoodId, LanguageCode),
    CONSTRAINT FK_MoodTranslations_Mood FOREIGN KEY (MoodId) REFERENCES places.Moods (Id) ON DELETE CASCADE
);

CREATE TABLE places.TagTranslations (
    TagId           INT              NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Name            NVARCHAR(100)    NOT NULL,
    CONSTRAINT PK_TagTranslations PRIMARY KEY (TagId, LanguageCode),
    CONSTRAINT FK_TagTranslations_Tag FOREIGN KEY (TagId) REFERENCES places.Tags (Id) ON DELETE CASCADE
);

/* =====================================================================
   places — the core
   ===================================================================== */

CREATE TABLE places.Places (
    Id                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Places_Id DEFAULT NEWSEQUENTIALID(),
    CityId              INT              NOT NULL,
    NeighborhoodId      INT              NULL,
    PrimaryCategoryId   INT              NOT NULL,
    Slug                VARCHAR(128)     NOT NULL,      -- unique within a city: /tbilisi/places/{slug}

    -- Editorial content (canonical English)
    Name                NVARCHAR(200)    NOT NULL,
    LocalName           NVARCHAR(200)    NULL,          -- name as written on the sign, e.g. Georgian script
    Tagline             NVARCHAR(200)    NULL,          -- one-liner for cards
    Description         NVARCHAR(MAX)    NULL,          -- the editorial write-up (Markdown)
    WhyItsWeird         NVARCHAR(1000)   NULL,          -- the hook: what makes this place unusual
    HowToFind           NVARCHAR(1000)   NULL,          -- 'ring the bell marked 3, climb past the laundry'
    InsiderTip          NVARCHAR(1000)   NULL,

    -- Discovery attributes
    WeirdnessLevel      TINYINT          NOT NULL CONSTRAINT DF_Places_Weirdness DEFAULT 3, -- 1 quirky .. 5 truly strange
    PriceLevel          TINYINT          NULL,          -- 0 free, 1 $ .. 4 $$$$ ; NULL = n/a
    IsHiddenGem         BIT              NOT NULL CONSTRAINT DF_Places_IsHiddenGem DEFAULT 0,
    IsSurpriseEligible  BIT              NOT NULL CONSTRAINT DF_Places_IsSurpriseEligible DEFAULT 1,
    TypicalVisitMinutes SMALLINT         NULL,          -- used by itinerary planning

    -- Location
    Location            GEOGRAPHY        NOT NULL,      -- point, SRID 4326
    Address             NVARCHAR(300)    NULL,
    LocalAddress        NVARCHAR(300)    NULL,          -- for showing a taxi driver

    -- Practical info
    Website             NVARCHAR(500)    NULL,
    InstagramHandle     NVARCHAR(100)    NULL,
    Phone               VARCHAR(32)      NULL,
    HoursNote           NVARCHAR(300)    NULL,          -- 'whenever the owner wakes up'
    IsAppointmentOnly   BIT              NOT NULL CONSTRAINT DF_Places_IsAppointmentOnly DEFAULT 0,

    -- Lifecycle
    Status              TINYINT          NOT NULL CONSTRAINT DF_Places_Status DEFAULT 0, -- 0 Draft, 1 InReview, 2 Published, 3 TemporarilyClosed, 4 PermanentlyClosed, 5 Archived
    AuthorId            UNIQUEIDENTIFIER NULL,          -- editor who wrote it
    LastVerifiedAt      DATETIME2(0)     NULL,          -- someone confirmed it still exists
    PublishedAt         DATETIME2(0)     NULL,
    CreatedAt           DATETIME2(0)     NOT NULL CONSTRAINT DF_Places_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt           DATETIME2(0)     NOT NULL CONSTRAINT DF_Places_UpdatedAt DEFAULT SYSUTCDATETIME(),
    RowVersion          ROWVERSION       NOT NULL,      -- optimistic concurrency for the CMS

    CONSTRAINT PK_Places PRIMARY KEY CLUSTERED (Id),   -- sequential GUIDs, so clustering on Id is fine
    CONSTRAINT UQ_Places_City_Slug UNIQUE (CityId, Slug),
    CONSTRAINT FK_Places_City FOREIGN KEY (CityId) REFERENCES geo.Cities (Id),
    -- composite FK: a place's neighborhood must be in the place's city (not checked when NeighborhoodId is NULL)
    CONSTRAINT FK_Places_Neighborhood FOREIGN KEY (CityId, NeighborhoodId) REFERENCES geo.Neighborhoods (CityId, Id),
    CONSTRAINT FK_Places_PrimaryCategory FOREIGN KEY (PrimaryCategoryId) REFERENCES places.Categories (Id),
    CONSTRAINT FK_Places_Author FOREIGN KEY (AuthorId) REFERENCES [identity].Users (Id),
    CONSTRAINT CK_Places_Weirdness CHECK (WeirdnessLevel BETWEEN 1 AND 5),
    CONSTRAINT CK_Places_Price CHECK (PriceLevel IS NULL OR PriceLevel BETWEEN 0 AND 4),
    CONSTRAINT CK_Places_Status CHECK (Status BETWEEN 0 AND 5),
    CONSTRAINT CK_Places_VisitMinutes CHECK (TypicalVisitMinutes IS NULL OR TypicalVisitMinutes > 0),
    CONSTRAINT CK_Places_PublishedAt CHECK (Status <> 2 OR PublishedAt IS NOT NULL)
);
-- Nearly every public query is "published places in city X".
CREATE INDEX IX_Places_City_Status ON places.Places (CityId, Status) INCLUDE (Slug, Name, PrimaryCategoryId, NeighborhoodId);
CREATE INDEX IX_Places_Neighborhood ON places.Places (NeighborhoodId) WHERE NeighborhoodId IS NOT NULL;
CREATE INDEX IX_Places_PrimaryCategory ON places.Places (PrimaryCategoryId);
CREATE INDEX IX_Places_Surprise ON places.Places (CityId, WeirdnessLevel) WHERE Status = 2 AND IsSurpriseEligible = 1;
-- Map viewport and "near me" queries. Spatial indexes require a clustered PK (hence PK_Places above).
CREATE SPATIAL INDEX SIX_Places_Location ON places.Places (Location) USING GEOGRAPHY_AUTO_GRID;

CREATE TABLE places.PlaceTranslations (
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Name            NVARCHAR(200)    NOT NULL,
    Tagline         NVARCHAR(200)    NULL,
    Description     NVARCHAR(MAX)    NULL,
    WhyItsWeird     NVARCHAR(1000)   NULL,
    HowToFind       NVARCHAR(1000)   NULL,
    InsiderTip      NVARCHAR(1000)   NULL,
    HoursNote       NVARCHAR(300)    NULL,
    UpdatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_PlaceTranslations_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_PlaceTranslations PRIMARY KEY (PlaceId, LanguageCode),
    CONSTRAINT FK_PlaceTranslations_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE
);

-- Secondary categories (the primary one lives on Places).
CREATE TABLE places.PlaceCategories (
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    CategoryId      INT              NOT NULL,
    CONSTRAINT PK_PlaceCategories PRIMARY KEY (PlaceId, CategoryId),
    CONSTRAINT FK_PlaceCategories_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE,
    CONSTRAINT FK_PlaceCategories_Category FOREIGN KEY (CategoryId) REFERENCES places.Categories (Id)
);
CREATE INDEX IX_PlaceCategories_Category ON places.PlaceCategories (CategoryId);

-- Weighted so "mood" discovery can rank, not just filter.
CREATE TABLE places.PlaceMoods (
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    MoodId          INT              NOT NULL,
    Intensity       TINYINT          NOT NULL CONSTRAINT DF_PlaceMoods_Intensity DEFAULT 3, -- 1 hint of .. 5 defining trait
    CONSTRAINT PK_PlaceMoods PRIMARY KEY (PlaceId, MoodId),
    CONSTRAINT FK_PlaceMoods_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE,
    CONSTRAINT FK_PlaceMoods_Mood FOREIGN KEY (MoodId) REFERENCES places.Moods (Id),
    CONSTRAINT CK_PlaceMoods_Intensity CHECK (Intensity BETWEEN 1 AND 5)
);
CREATE INDEX IX_PlaceMoods_Mood ON places.PlaceMoods (MoodId, Intensity DESC) INCLUDE (PlaceId);

CREATE TABLE places.PlaceTags (
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    TagId           INT              NOT NULL,
    CONSTRAINT PK_PlaceTags PRIMARY KEY (PlaceId, TagId),
    CONSTRAINT FK_PlaceTags_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE,
    CONSTRAINT FK_PlaceTags_Tag FOREIGN KEY (TagId) REFERENCES places.Tags (Id)
);
CREATE INDEX IX_PlaceTags_Tag ON places.PlaceTags (TagId);

CREATE TABLE places.PlacePhotos (
    Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_PlacePhotos_Id DEFAULT NEWSEQUENTIALID(),
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    StorageKey      NVARCHAR(500)    NOT NULL,          -- blob/object-storage key; URLs built by the API
    Width           INT              NULL,
    Height          INT              NULL,
    AltText         NVARCHAR(300)    NULL,
    Caption         NVARCHAR(500)    NULL,
    Credit          NVARCHAR(200)    NULL,              -- photographer
    IsCover         BIT              NOT NULL CONSTRAINT DF_PlacePhotos_IsCover DEFAULT 0,
    SortOrder       INT              NOT NULL CONSTRAINT DF_PlacePhotos_SortOrder DEFAULT 0,
    CreatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_PlacePhotos_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_PlacePhotos PRIMARY KEY (Id),
    CONSTRAINT FK_PlacePhotos_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE
);
CREATE INDEX IX_PlacePhotos_Place ON places.PlacePhotos (PlaceId, SortOrder);
CREATE UNIQUE INDEX UX_PlacePhotos_OneCover ON places.PlacePhotos (PlaceId) WHERE IsCover = 1;

-- Several rows per day allowed (lunch break). Times are local to the city.
CREATE TABLE places.OpeningHours (
    Id              INT IDENTITY(1,1) NOT NULL,
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    DayOfWeek       TINYINT          NOT NULL,          -- ISO: 1 Monday .. 7 Sunday
    OpensAt         TIME(0)          NOT NULL,
    ClosesAt        TIME(0)          NOT NULL,          -- if <= OpensAt, closes after midnight
    CONSTRAINT PK_OpeningHours PRIMARY KEY (Id),
    CONSTRAINT FK_OpeningHours_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE,
    CONSTRAINT CK_OpeningHours_Day CHECK (DayOfWeek BETWEEN 1 AND 7)
);
CREATE INDEX IX_OpeningHours_Place ON places.OpeningHours (PlaceId, DayOfWeek);

/* =====================================================================
   collections
   Editorial now; user collections later use the same tables
   (Kind = User, OwnerId set, Visibility controls sharing).
   ===================================================================== */

CREATE TABLE collections.Collections (
    Id              UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Collections_Id DEFAULT NEWSEQUENTIALID(),
    CityId          INT              NULL,              -- NULL = spans cities
    Slug            VARCHAR(128)     NOT NULL,
    Kind            TINYINT          NOT NULL CONSTRAINT DF_Collections_Kind DEFAULT 0, -- 0 Editorial, 1 User
    OwnerId         UNIQUEIDENTIFIER NOT NULL,          -- editor or user
    Title           NVARCHAR(200)    NOT NULL,          -- 'Courtyards where time stopped'
    Subtitle        NVARCHAR(300)    NULL,
    Intro           NVARCHAR(MAX)    NULL,              -- Markdown
    CoverImageKey   NVARCHAR(500)    NULL,
    Visibility      TINYINT          NOT NULL CONSTRAINT DF_Collections_Visibility DEFAULT 0, -- 0 Private, 1 Unlisted, 2 Public
    Status          TINYINT          NOT NULL CONSTRAINT DF_Collections_Status DEFAULT 0,     -- 0 Draft, 1 Published, 2 Archived
    IsFeatured      BIT              NOT NULL CONSTRAINT DF_Collections_IsFeatured DEFAULT 0,
    PublishedAt     DATETIME2(0)     NULL,
    CreatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Collections_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)     NOT NULL CONSTRAINT DF_Collections_UpdatedAt DEFAULT SYSUTCDATETIME(),
    RowVersion      ROWVERSION       NOT NULL,
    CONSTRAINT PK_Collections PRIMARY KEY (Id),
    CONSTRAINT FK_Collections_City FOREIGN KEY (CityId) REFERENCES geo.Cities (Id),
    CONSTRAINT FK_Collections_Owner FOREIGN KEY (OwnerId) REFERENCES [identity].Users (Id),
    CONSTRAINT CK_Collections_Kind CHECK (Kind BETWEEN 0 AND 1),
    CONSTRAINT CK_Collections_Visibility CHECK (Visibility BETWEEN 0 AND 2),
    CONSTRAINT CK_Collections_Status CHECK (Status BETWEEN 0 AND 2)
);
-- Editorial slugs are global ('/collections/{slug}'); user slugs only need to be unique per owner.
CREATE UNIQUE INDEX UX_Collections_EditorialSlug ON collections.Collections (Slug) WHERE Kind = 0;
CREATE UNIQUE INDEX UX_Collections_UserSlug ON collections.Collections (OwnerId, Slug) WHERE Kind = 1;
CREATE INDEX IX_Collections_City_Published ON collections.Collections (CityId, IsFeatured) WHERE Status = 1 AND Visibility = 2;

CREATE TABLE collections.CollectionTranslations (
    CollectionId    UNIQUEIDENTIFIER NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Title           NVARCHAR(200)    NOT NULL,
    Subtitle        NVARCHAR(300)    NULL,
    Intro           NVARCHAR(MAX)    NULL,
    CONSTRAINT PK_CollectionTranslations PRIMARY KEY (CollectionId, LanguageCode),
    CONSTRAINT FK_CollectionTranslations_Collection FOREIGN KEY (CollectionId) REFERENCES collections.Collections (Id) ON DELETE CASCADE
);

CREATE TABLE collections.CollectionItems (
    CollectionId    UNIQUEIDENTIFIER NOT NULL,
    PlaceId         UNIQUEIDENTIFIER NOT NULL,
    SortOrder       INT              NOT NULL,
    Note            NVARCHAR(1000)   NULL,              -- why this place belongs in this list
    AddedAt         DATETIME2(0)     NOT NULL CONSTRAINT DF_CollectionItems_AddedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_CollectionItems PRIMARY KEY (CollectionId, PlaceId),
    CONSTRAINT FK_CollectionItems_Collection FOREIGN KEY (CollectionId) REFERENCES collections.Collections (Id) ON DELETE CASCADE,
    CONSTRAINT FK_CollectionItems_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id) ON DELETE CASCADE
);
CREATE INDEX IX_CollectionItems_Place ON collections.CollectionItems (PlaceId);

/* =====================================================================
   itineraries
   A route through places, optionally over several days.
   ===================================================================== */

CREATE TABLE itineraries.Itineraries (
    Id                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_Itineraries_Id DEFAULT NEWSEQUENTIALID(),
    CityId              INT              NOT NULL,
    Slug                VARCHAR(128)     NOT NULL,
    Kind                TINYINT          NOT NULL CONSTRAINT DF_Itineraries_Kind DEFAULT 0, -- 0 Editorial, 1 User
    OwnerId             UNIQUEIDENTIFIER NOT NULL,
    Title               NVARCHAR(200)    NOT NULL,      -- 'A rainy Sunday in Sololaki'
    Summary             NVARCHAR(1000)   NULL,
    Body                NVARCHAR(MAX)    NULL,          -- Markdown
    CoverImageKey       NVARCHAR(500)    NULL,
    DayCount            TINYINT          NOT NULL CONSTRAINT DF_Itineraries_DayCount DEFAULT 1,
    EstimatedMinutes    SMALLINT         NULL,
    Visibility          TINYINT          NOT NULL CONSTRAINT DF_Itineraries_Visibility DEFAULT 0, -- 0 Private, 1 Unlisted, 2 Public
    Status              TINYINT          NOT NULL CONSTRAINT DF_Itineraries_Status DEFAULT 0,     -- 0 Draft, 1 Published, 2 Archived
    PublishedAt         DATETIME2(0)     NULL,
    CreatedAt           DATETIME2(0)     NOT NULL CONSTRAINT DF_Itineraries_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt           DATETIME2(0)     NOT NULL CONSTRAINT DF_Itineraries_UpdatedAt DEFAULT SYSUTCDATETIME(),
    RowVersion          ROWVERSION       NOT NULL,
    CONSTRAINT PK_Itineraries PRIMARY KEY (Id),
    CONSTRAINT FK_Itineraries_City FOREIGN KEY (CityId) REFERENCES geo.Cities (Id),
    CONSTRAINT FK_Itineraries_Owner FOREIGN KEY (OwnerId) REFERENCES [identity].Users (Id),
    CONSTRAINT CK_Itineraries_Kind CHECK (Kind BETWEEN 0 AND 1),
    CONSTRAINT CK_Itineraries_DayCount CHECK (DayCount BETWEEN 1 AND 30),
    CONSTRAINT CK_Itineraries_Visibility CHECK (Visibility BETWEEN 0 AND 2),
    CONSTRAINT CK_Itineraries_Status CHECK (Status BETWEEN 0 AND 2)
);
CREATE UNIQUE INDEX UX_Itineraries_EditorialSlug ON itineraries.Itineraries (CityId, Slug) WHERE Kind = 0;
CREATE UNIQUE INDEX UX_Itineraries_UserSlug ON itineraries.Itineraries (OwnerId, Slug) WHERE Kind = 1;
CREATE INDEX IX_Itineraries_City_Published ON itineraries.Itineraries (CityId) WHERE Status = 1 AND Visibility = 2;

CREATE TABLE itineraries.ItineraryTranslations (
    ItineraryId     UNIQUEIDENTIFIER NOT NULL,
    LanguageCode    VARCHAR(10)      NOT NULL,
    Title           NVARCHAR(200)    NOT NULL,
    Summary         NVARCHAR(1000)   NULL,
    Body            NVARCHAR(MAX)    NULL,
    CONSTRAINT PK_ItineraryTranslations PRIMARY KEY (ItineraryId, LanguageCode),
    CONSTRAINT FK_ItineraryTranslations_Itinerary FOREIGN KEY (ItineraryId) REFERENCES itineraries.Itineraries (Id) ON DELETE CASCADE
);

CREATE TABLE itineraries.ItineraryStops (
    Id                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_ItineraryStops_Id DEFAULT NEWSEQUENTIALID(),
    ItineraryId         UNIQUEIDENTIFIER NOT NULL,
    PlaceId             UNIQUEIDENTIFIER NOT NULL,      -- same place may appear twice (e.g. start and end)
    DayNumber           TINYINT          NOT NULL CONSTRAINT DF_ItineraryStops_Day DEFAULT 1,
    StopOrder           SMALLINT         NOT NULL,
    SuggestedTime       TIME(0)          NULL,          -- local time
    DurationMinutes     SMALLINT         NULL,
    Note                NVARCHAR(1000)   NULL,
    TransportToNext     TINYINT          NULL,          -- 0 Walk, 1 Metro, 2 Bus, 3 Taxi, 4 Cable car, 5 Other
    TransportNote       NVARCHAR(300)    NULL,
    CONSTRAINT PK_ItineraryStops PRIMARY KEY (Id),
    CONSTRAINT UQ_ItineraryStops_Order UNIQUE (ItineraryId, DayNumber, StopOrder),
    CONSTRAINT FK_ItineraryStops_Itinerary FOREIGN KEY (ItineraryId) REFERENCES itineraries.Itineraries (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ItineraryStops_Place FOREIGN KEY (PlaceId) REFERENCES places.Places (Id),
    CONSTRAINT CK_ItineraryStops_Day CHECK (DayNumber >= 1),
    CONSTRAINT CK_ItineraryStops_Transport CHECK (TransportToNext IS NULL OR TransportToNext BETWEEN 0 AND 5)
);
CREATE INDEX IX_ItineraryStops_Place ON itineraries.ItineraryStops (PlaceId);

GO

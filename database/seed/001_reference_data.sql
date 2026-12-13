/* =====================================================================
   Weird Places — reference data: Tbilisi, its neighborhoods, taxonomy.
   Safe to re-run: each insert skips rows that already exist (by slug).
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

/* ---------- City ---------- */
IF NOT EXISTS (SELECT 1 FROM geo.Cities WHERE Slug = 'tbilisi')
    INSERT geo.Cities (Slug, Name, CountryCode, TimeZone, Center, DefaultZoom, IsLive)
    VALUES ('tbilisi', N'Tbilisi', 'GE', 'Asia/Tbilisi',
            geography::Point(41.6934, 44.8015, 4326),   -- Freedom Square
            13, 1);

DECLARE @Tbilisi INT = (SELECT Id FROM geo.Cities WHERE Slug = 'tbilisi');

MERGE geo.CityTranslations AS t
USING (VALUES (@Tbilisi, 'ka', N'თბილისი'), (@Tbilisi, 'ru', N'Тбилиси')) AS s (CityId, LanguageCode, Name)
   ON t.CityId = s.CityId AND t.LanguageCode = s.LanguageCode
WHEN NOT MATCHED THEN INSERT (CityId, LanguageCode, Name) VALUES (s.CityId, s.LanguageCode, s.Name);

/* ---------- Neighborhoods (boundaries drawn later) ---------- */
MERGE geo.Neighborhoods AS t
USING (VALUES
    ('old-tbilisi',   N'Old Tbilisi'),
    ('abanotubani',   N'Abanotubani'),
    ('sololaki',      N'Sololaki'),
    ('mtatsminda',    N'Mtatsminda'),
    ('vera',          N'Vera'),
    ('vake',          N'Vake'),
    ('saburtalo',     N'Saburtalo'),
    ('chugureti',     N'Chugureti'),
    ('marjanishvili', N'Marjanishvili'),
    ('avlabari',      N'Avlabari'),
    ('didube',        N'Didube'),
    ('nadzaladevi',   N'Nadzaladevi'),
    ('isani',         N'Isani'),
    ('ortachala',     N'Ortachala')
) AS s (Slug, Name)
   ON t.CityId = @Tbilisi AND t.Slug = s.Slug
WHEN NOT MATCHED THEN INSERT (CityId, Slug, Name) VALUES (@Tbilisi, s.Slug, s.Name);

INSERT geo.NeighborhoodTranslations (NeighborhoodId, LanguageCode, Name)
SELECT n.Id, 'ka', s.NameKa
FROM (VALUES
    ('old-tbilisi', N'ძველი თბილისი'), ('abanotubani', N'აბანოთუბანი'), ('sololaki', N'სოლოლაკი'),
    ('mtatsminda', N'მთაწმინდა'), ('vera', N'ვერა'), ('vake', N'ვაკე'), ('saburtalo', N'საბურთალო'),
    ('chugureti', N'ჩუღურეთი'), ('marjanishvili', N'მარჯანიშვილი'), ('avlabari', N'ავლაბარი'),
    ('didube', N'დიდუბე'), ('nadzaladevi', N'ნაძალადევი'), ('isani', N'ისანი'), ('ortachala', N'ორთაჭალა')
) AS s (Slug, NameKa)
JOIN geo.Neighborhoods n ON n.CityId = @Tbilisi AND n.Slug = s.Slug
WHERE NOT EXISTS (SELECT 1 FROM geo.NeighborhoodTranslations x WHERE x.NeighborhoodId = n.Id AND x.LanguageCode = 'ka');

/* ---------- Categories: parents ---------- */
MERGE places.Categories AS t
USING (VALUES
    ('eat-drink',     N'Eat & Drink',       N'Cafés, bars and kitchens with a personality', 'cup',      10),
    ('spaces',        N'Hidden Spaces',     N'Courtyards, stairwells, rooftops, ruins',     'door',     20),
    ('architecture',  N'Architecture',      N'Buildings that make you stop and stare',      'building', 30),
    ('art-culture',   N'Art & Culture',     N'Studios, galleries and odd little museums',   'palette',  40),
    ('activities',    N'Things To Do',      N'Experiences, workshops and rituals',          'spark',    50),
    ('shops',         N'Curious Shops',     N'Flea markets, collectors, makers',            'bag',      60)
) AS s (Slug, Name, Description, IconKey, SortOrder)
   ON t.Slug = s.Slug
WHEN NOT MATCHED THEN INSERT (Slug, Name, Description, IconKey, SortOrder)
     VALUES (s.Slug, s.Name, s.Description, s.IconKey, s.SortOrder);

/* ---------- Categories: children ---------- */
MERGE places.Categories AS t
USING (
    SELECT p.Id AS ParentId, c.Slug, c.Name, c.SortOrder
    FROM (VALUES
        ('eat-drink',    'cafe',             N'Café',                 10),
        ('eat-drink',    'bar',              N'Bar',                  20),
        ('eat-drink',    'wine-bar',         N'Wine Bar',             30),
        ('eat-drink',    'restaurant',       N'Restaurant',           40),
        ('eat-drink',    'bakery',           N'Bakery',               50),
        ('spaces',       'courtyard',        N'Courtyard',            10),
        ('spaces',       'entrance-hall',    N'Entrance Hall',        20),
        ('spaces',       'rooftop',          N'Rooftop',              30),
        ('spaces',       'abandoned',        N'Abandoned Place',      40),
        ('spaces',       'park',             N'Park & Garden',        50),
        ('architecture', 'soviet-modernism', N'Soviet Modernism',     10),
        ('architecture', 'art-nouveau',      N'Art Nouveau',          20),
        ('architecture', 'sacred',           N'Church & Sacred Site', 30),
        ('architecture', 'oddity',           N'Architectural Oddity', 40),
        ('art-culture',  'gallery',          N'Gallery',              10),
        ('art-culture',  'studio',           N'Artist Studio',        20),
        ('art-culture',  'museum',           N'Small Museum',         30),
        ('art-culture',  'street-art',       N'Street Art',           40),
        ('art-culture',  'music-venue',      N'Music Venue',          50),
        ('art-culture',  'theatre',          N'Theatre & Puppetry',   60),
        ('activities',   'bathhouse',        N'Bathhouse',            10),
        ('activities',   'workshop',         N'Workshop & Class',     20),
        ('activities',   'tour',             N'Tour & Walk',          30),
        ('activities',   'viewpoint',        N'Viewpoint',            40),
        ('shops',        'flea-market',      N'Flea Market',          10),
        ('shops',        'vintage',          N'Vintage & Antiques',   20),
        ('shops',        'bookshop',         N'Bookshop',             30),
        ('shops',        'maker',            N'Maker & Craft Shop',   40)
    ) AS c (ParentSlug, Slug, Name, SortOrder)
    JOIN places.Categories p ON p.Slug = c.ParentSlug
) AS s
   ON t.Slug = s.Slug
WHEN NOT MATCHED THEN INSERT (ParentId, Slug, Name, SortOrder)
     VALUES (s.ParentId, s.Slug, s.Name, s.SortOrder);

/* ---------- Moods ---------- */
MERGE places.Moods AS t
USING (VALUES
    ('nostalgic',      N'Nostalgic',      N'Take me back to a time I never lived in',   '#B45309', 10),
    ('cozy',           N'Cozy',           N'Somewhere warm to hide for an afternoon',   '#C2410C', 20),
    ('eerie',          N'Eerie',          N'Something slightly unsettling',             '#4B5563', 30),
    ('chaotic',        N'Chaotic',        N'Loud, crowded, gloriously unpredictable',   '#DC2626', 40),
    ('contemplative',  N'Contemplative',  N'Quiet enough to hear myself think',         '#0F766E', 50),
    ('romantic',       N'Romantic',       N'Somewhere to bring someone special',        '#BE185D', 60),
    ('playful',        N'Playful',        N'I want to laugh at how strange this is',    '#7C3AED', 70),
    ('artsy',          N'Artsy',          N'Surround me with people making things',     '#2563EB', 80),
    ('adventurous',    N'Adventurous',    N'I want to get a little lost',               '#15803D', 90),
    ('late-night',     N'Late Night',     N'It is 2 a.m. and I am not done yet',        '#1E1B4B', 100)
) AS s (Slug, Name, Prompt, ColorHex, SortOrder)
   ON t.Slug = s.Slug
WHEN NOT MATCHED THEN INSERT (Slug, Name, Prompt, ColorHex, SortOrder)
     VALUES (s.Slug, s.Name, s.Prompt, s.ColorHex, s.SortOrder);

/* ---------- Tags (starter set; editors add more) ---------- */
MERGE places.Tags AS t
USING (VALUES
    ('rooftop-view',    N'Rooftop view'),
    ('cash-only',       N'Cash only'),
    ('no-sign',         N'No sign outside'),
    ('cats',            N'Resident cats'),
    ('vinyl',           N'Vinyl'),
    ('natural-wine',    N'Natural wine'),
    ('free-entry',      N'Free entry'),
    ('open-late',       N'Open late'),
    ('rainy-day',       N'Good on a rainy day'),
    ('photogenic',      N'Photogenic'),
    ('locals-only',     N'Mostly locals'),
    ('english-friendly',N'English spoken'),
    ('wheelchair',      N'Wheelchair accessible')
) AS s (Slug, Name)
   ON t.Slug = s.Slug
WHEN NOT MATCHED THEN INSERT (Slug, Name) VALUES (s.Slug, s.Name);

COMMIT TRANSACTION;

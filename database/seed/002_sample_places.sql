/* =====================================================================
   Weird Places — sample content: Tbilisi places, collections, itinerary.
   Safe to re-run: every insert is skipped when its slug / key exists.
   Depends on seed/001_reference_data.sql (runs first, name order).

   !! DRAFT CONTENT — verify before publishing !!
   - Coordinates are approximate (to roughly a block). Check each pin on a map.
   - Opening status, hours and prices change; LastVerifiedAt is left NULL
     on purpose so nothing here claims to be fact-checked.
   - Copy is placeholder editorial voice; rewrite in your own words.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Tbilisi INT = (SELECT Id FROM geo.Cities WHERE Slug = 'tbilisi');

/* ---------- Editor account (author / owner of the sample content) ---------- */
IF NOT EXISTS (SELECT 1 FROM [identity].Users WHERE Email = N'editorial@weirdplaces.example')
    INSERT [identity].Users (Email, DisplayName, Bio, Role)
    VALUES (N'editorial@weirdplaces.example', N'Weird Places Editors',
            N'The editorial desk. Sample account for seed data.', 2);

DECLARE @Editor UNIQUEIDENTIFIER = (SELECT Id FROM [identity].Users WHERE Email = N'editorial@weirdplaces.example');

/* ---------- Places ---------- */
DECLARE @P TABLE (
    Slug NVARCHAR(128), Name NVARCHAR(200), Tagline NVARCHAR(200),
    Description NVARCHAR(MAX), WhyItsWeird NVARCHAR(1000), HowToFind NVARCHAR(1000), InsiderTip NVARCHAR(1000),
    Category VARCHAR(64), Neighborhood VARCHAR(64),
    Weirdness TINYINT, Price TINYINT, Hidden BIT, Minutes SMALLINT,
    Lat FLOAT, Lng FLOAT, Address NVARCHAR(300), HoursNote NVARCHAR(300)
);

INSERT @P VALUES
('gabriadze-clock-tower', N'Gabriadze Clock Tower', N'A leaning tower that stages a tiny drama every hour',
 N'A crooked, storybook tower built by the puppeteer and writer Rezo Gabriadze beside his marionette theatre. A small angel emerges to strike the hour and a mechanism plays out a short scene about life and death.',
 N'It looks like it is about to fall over, and it performs a miniature stage play on the hour.',
 N'Walk to Shavteli Street in Old Tbilisi; look for the tilted brick tower next to the marionette theatre.',
 N'Be there a minute before the hour and look up. The theatre next door runs puppet shows, book ahead.',
 'oddity', 'old-tbilisi', 2, 0, 0, 30, 41.6927, 44.8084, N'Shavteli St, Old Tbilisi', N'Tower is outdoors. Mechanism plays on the hour.'),

('sulfur-baths-abanotubani', N'Sulfur Baths of Abanotubani', N'Brick domes over hot sulfur springs',
 N'Tbilisi grew up around these hot springs. The old bathhouses sit half-underground under brick domes, with private rooms of steaming sulfur water and a famously blunt scrub.',
 N'You bathe in naturally hot sulfur water, in a dome that looks like a row of buried beehives.',
 N'Head to Abanotubani, the hollow at the foot of Narikala fortress. The domes poke out of the ground by the river.',
 N'Book a private room rather than the public hall, and ask for the kisi scrub. Bring sandals.',
 'bathhouse', 'abanotubani', 3, 2, 0, 120, 41.6879, 44.8106, N'Abanotubani, Old Tbilisi', N'Hours vary by bathhouse; most open until late.'),

('fabrika', N'Fabrika', N'A Soviet sewing factory turned courtyard of everything',
 N'A former Soviet garment factory converted into a hostel, studios, bars and cafés around a graffiti-covered courtyard. Locals, travellers and artists share the same long tables.',
 N'A concrete factory that now feels like a small town built for creative people.',
 N'On Egnate Ninoshvili Street. Look for the big industrial building with a courtyard open to the street.',
 N'Come in the evening when the courtyard fills. Wander the upstairs corridors for studios and shops.',
 'bar', 'chugureti', 3, 2, 0, 90, 41.7113, 44.8100, N'Egnate Ninoshvili St, Tbilisi', N'Courtyard bars open into the night.'),

('botanical-garden-waterfall', N'Tbilisi Botanical Garden', N'A hidden green valley behind the fortress',
 N'A deep, wooded gorge tucked behind Narikala fortress, with paths, bridges and a waterfall. It is a surprisingly quiet pocket a few steps from the busiest part of the old town.',
 N'A waterfall valley hiding right behind the tourist centre of a capital city.',
 N'Walk up from the sulfur baths along the river path, or descend from Narikala. The entrance is in the valley behind the baths.',
 N'Go on a weekday morning. Wear shoes you do not mind getting damp.',
 'park', 'old-tbilisi', 2, 1, 1, 90, 41.6866, 44.8064, N'Botanikuri St, Tbilisi', N'Check seasonal hours and entry fee.'),

('mtatsminda-pantheon', N'Mtatsminda Pantheon', N'Where Georgia''s writers and artists are buried on a hill',
 N'A hillside burial ground for writers, artists and public figures, tucked beside a church on Mtatsminda. Graves have sculptural portraits and handwritten inscriptions, and the city spreads out below.',
 N'It is a quiet cemetery of poets and painters with the best view in town.',
 N'Take the funicular to Mtatsminda and walk to the church. The pantheon is on the slope next to it.',
 N'Go in the late afternoon. Read the inscriptions, many have lines from the person''s own work.',
 'sacred', 'mtatsminda', 3, 0, 0, 60, 41.6954, 44.7872, N'Mtatsminda, Tbilisi', N'Open during daylight; check church hours.'),

('mtatsminda-park-retro-rides', N'Mtatsminda Park', N'A hilltop amusement park with a retro soul',
 N'A funicular carries you up to a hilltop amusement park with a Ferris wheel, rides and cafés. Some of the rides have a vintage, Soviet-era feel and the view is the main attraction.',
 N'An old-fashioned fairground floating above a modern city.',
 N'Ride the funicular up from Chonkadze Street.',
 N'Go at dusk for the city lights. Buy a ride card rather than single tickets.',
 'viewpoint', 'mtatsminda', 2, 2, 0, 120, 41.6945, 44.7885, N'Mtatsminda, Tbilisi', N'Rides run most days; closed in bad weather.'),

('dry-bridge-market', N'Dry Bridge Flea Market', N'Soviet medals, cameras and other people''s attics',
 N'An open-air flea market where sellers lay out Soviet badges, cameras, paintings, old records, carpets and everything in between. Part of the fun is haggling and the odd thing you find.',
 N'It is a street-long attic sale where you can leave with a Soviet camera and a stranger''s family portrait.',
 N'Look for the pedestrian bridge area near the Dry Bridge, with rows of stalls spilling onto the path.',
 N'Weekends are the biggest. Bargain politely and carry cash.',
 'flea-market', NULL, 3, 1, 0, 90, 41.6957, 44.7946, N'Dry Bridge area, Tbilisi', N'Busiest on weekends, daytime.'),

('underground-printing-house-avlabari', N'Underground Printing House', N'A secret printing press under an ordinary house',
 N'A museum in a house in Avlabari, built around a clandestine press that once printed revolutionary material. A narrow shaft and tunnel lead to the hidden room.',
 N'A hidden underground room, built for a secret printing press, under a very normal house.',
 N'Find the museum in Avlabari and ask at the house; the entrance to the shaft is inside.',
 N'Ask a staff member to walk you through the tunnel. Hours can be irregular, so ask before you go.',
 'museum', 'avlabari', 4, 0, 1, 45, 41.7033, 44.8168, N'Avlabari, Tbilisi', N'Irregular, confirm before visiting.'),

('writers-house-of-georgia', N'Writers'' House of Georgia', N'A mansion with a literary café in the garden',
 N'A grand old mansion in Vera that now hosts literary events, with a café in its garden. The building has the detail and atmosphere of old Tbilisi wealth.',
 N'A literary salon in a faded mansion where you can sit in the garden and linger over a book.',
 N'In the Vera district; look for the large house with the garden behind a gate.',
 N'Check the events board. Evening readings often feel like a private party.',
 'cafe', 'vera', 3, 2, 1, 60, 41.7000, 44.7957, N'Vera, Tbilisi', N'Café hours vary; events in the evening.'),

('sololaki-courtyards', N'Sololaki Courtyards', N'Wooden balconies, mosaics and stairwells to wander into',
 N'Behind plain street doors, Sololaki hides courtyards ringed with carved wooden balconies, tiled entrance halls and laundry on lines. This is a walk rather than a single address.',
 N'The city is hiding its best rooms behind unmarked street doors.',
 N'Wander the streets of Sololaki between Rustaveli and the old town. Push on open doors and look up.',
 N'Be quiet and respectful: these are people''s homes. Go in the morning light.',
 'courtyard', 'sololaki', 4, 0, 1, 90, 41.6905, 44.8020, N'Sololaki, Tbilisi', N'Always accessible, but respect residents.'),

('prospero-books-caliban-coffeehouse', N'Prospero''s Books & Caliban''s Coffeehouse', N'A bookshop and café for long afternoons',
 N'A cosy bookshop with a café in the back and courtyard seating, a longtime favourite for readers and slow afternoons on Rustaveli Avenue.',
 N'It is a book-lined hideout in the middle of the busiest avenue.',
 N'On Rustaveli Avenue, through the bookshop and out to the back.',
 N'Order something warm and grab a seat in the back room on a rainy day.',
 'bookshop', 'vera', 2, 2, 0, 90, 41.7001, 44.7992, N'Rustaveli Ave, Tbilisi', N'Daytime to evening.');

INSERT places.Places (CityId, NeighborhoodId, PrimaryCategoryId, Slug, Name, Tagline, Description,
                      WhyItsWeird, HowToFind, InsiderTip, WeirdnessLevel, PriceLevel, IsHiddenGem,
                      TypicalVisitMinutes, Location, Address, HoursNote, Status, AuthorId, PublishedAt)
SELECT @Tbilisi, n.Id, c.Id, p.Slug, p.Name, p.Tagline, p.Description,
       p.WhyItsWeird, p.HowToFind, p.InsiderTip, p.Weirdness, p.Price, p.Hidden,
       p.Minutes, geography::Point(p.Lat, p.Lng, 4326), p.Address, p.HoursNote, 2, @Editor, SYSUTCDATETIME()
FROM @P p
JOIN places.Categories c ON c.Slug = p.Category
LEFT JOIN geo.Neighborhoods n ON n.CityId = @Tbilisi AND n.Slug = p.Neighborhood
WHERE NOT EXISTS (SELECT 1 FROM places.Places x WHERE x.CityId = @Tbilisi AND x.Slug = p.Slug);

/* ---------- Moods (slug, mood, intensity 1-5) ---------- */
INSERT places.PlaceMoods (PlaceId, MoodId, Intensity)
SELECT pl.Id, m.Id, s.Intensity
FROM (VALUES
    ('gabriadze-clock-tower', 'playful', 5), ('gabriadze-clock-tower', 'nostalgic', 3), ('gabriadze-clock-tower', 'artsy', 4),
    ('sulfur-baths-abanotubani', 'cozy', 4), ('sulfur-baths-abanotubani', 'nostalgic', 3), ('sulfur-baths-abanotubani', 'contemplative', 3),
    ('fabrika', 'artsy', 5), ('fabrika', 'chaotic', 3), ('fabrika', 'late-night', 5),
    ('botanical-garden-waterfall', 'contemplative', 5), ('botanical-garden-waterfall', 'adventurous', 3), ('botanical-garden-waterfall', 'romantic', 3),
    ('mtatsminda-pantheon', 'contemplative', 5), ('mtatsminda-pantheon', 'eerie', 3), ('mtatsminda-pantheon', 'romantic', 2),
    ('mtatsminda-park-retro-rides', 'nostalgic', 5), ('mtatsminda-park-retro-rides', 'playful', 4), ('mtatsminda-park-retro-rides', 'romantic', 3),
    ('dry-bridge-market', 'chaotic', 4), ('dry-bridge-market', 'nostalgic', 5), ('dry-bridge-market', 'adventurous', 3),
    ('underground-printing-house-avlabari', 'eerie', 5), ('underground-printing-house-avlabari', 'adventurous', 4),
    ('writers-house-of-georgia', 'romantic', 4), ('writers-house-of-georgia', 'cozy', 4), ('writers-house-of-georgia', 'nostalgic', 4),
    ('sololaki-courtyards', 'nostalgic', 5), ('sololaki-courtyards', 'adventurous', 4), ('sololaki-courtyards', 'eerie', 2),
    ('prospero-books-caliban-coffeehouse', 'cozy', 5), ('prospero-books-caliban-coffeehouse', 'contemplative', 3), ('prospero-books-caliban-coffeehouse', 'artsy', 3)
) AS s (PlaceSlug, MoodSlug, Intensity)
JOIN places.Places pl ON pl.CityId = @Tbilisi AND pl.Slug = s.PlaceSlug
JOIN places.Moods m ON m.Slug = s.MoodSlug
WHERE NOT EXISTS (SELECT 1 FROM places.PlaceMoods x WHERE x.PlaceId = pl.Id AND x.MoodId = m.Id);

/* ---------- Tags ---------- */
INSERT places.PlaceTags (PlaceId, TagId)
SELECT pl.Id, t.Id
FROM (VALUES
    ('gabriadze-clock-tower', 'photogenic'), ('gabriadze-clock-tower', 'free-entry'),
    ('sulfur-baths-abanotubani', 'rainy-day'), ('sulfur-baths-abanotubani', 'english-friendly'),
    ('fabrika', 'open-late'), ('fabrika', 'english-friendly'), ('fabrika', 'photogenic'),
    ('botanical-garden-waterfall', 'photogenic'),
    ('mtatsminda-pantheon', 'free-entry'), ('mtatsminda-pantheon', 'photogenic'),
    ('mtatsminda-park-retro-rides', 'rooftop-view'), ('mtatsminda-park-retro-rides', 'photogenic'),
    ('dry-bridge-market', 'cash-only'), ('dry-bridge-market', 'free-entry'), ('dry-bridge-market', 'photogenic'),
    ('underground-printing-house-avlabari', 'locals-only'), ('underground-printing-house-avlabari', 'rainy-day'),
    ('writers-house-of-georgia', 'rainy-day'),
    ('sololaki-courtyards', 'free-entry'), ('sololaki-courtyards', 'no-sign'), ('sololaki-courtyards', 'photogenic'),
    ('prospero-books-caliban-coffeehouse', 'rainy-day'), ('prospero-books-caliban-coffeehouse', 'english-friendly')
) AS s (PlaceSlug, TagSlug)
JOIN places.Places pl ON pl.CityId = @Tbilisi AND pl.Slug = s.PlaceSlug
JOIN places.Tags t ON t.Slug = s.TagSlug
WHERE NOT EXISTS (SELECT 1 FROM places.PlaceTags x WHERE x.PlaceId = pl.Id AND x.TagId = t.Id);

/* ---------- Collections ---------- */
INSERT collections.Collections (CityId, Slug, Kind, OwnerId, Title, Subtitle, Intro, Visibility, Status, IsFeatured, PublishedAt)
SELECT @Tbilisi, s.Slug, 0, @Editor, s.Title, s.Subtitle, s.Intro, 2, 1, s.IsFeatured, SYSUTCDATETIME()
FROM (VALUES
    ('where-time-stopped', N'Where time stopped', N'Places that still run on another decade',
     N'Tbilisi is full of rooms and rides that never got the memo. These are the places where the past is not a theme, it is just how things are.', 1),
    ('rainy-day-tbilisi', N'A rainy day in Tbilisi', N'Good places to be wet-weather weird',
     N'Rain turns the city soft and slow. Spend it in steam, books and tiny puppet dramas.', 0)
) AS s (Slug, Title, Subtitle, Intro, IsFeatured)
WHERE NOT EXISTS (SELECT 1 FROM collections.Collections x WHERE x.Kind = 0 AND x.Slug = s.Slug);

INSERT collections.CollectionItems (CollectionId, PlaceId, SortOrder, Note)
SELECT c.Id, pl.Id, s.SortOrder, s.Note
FROM (VALUES
    ('where-time-stopped', 'sololaki-courtyards',            1, N'Start here: wooden balconies and tiled halls untouched by the 21st century.'),
    ('where-time-stopped', 'dry-bridge-market',              2, N'Every stall is a time capsule of someone''s attic.'),
    ('where-time-stopped', 'mtatsminda-park-retro-rides',    3, N'Rides with a vintage feel above the city.'),
    ('where-time-stopped', 'underground-printing-house-avlabari', 4, N'A hidden room frozen in another era.'),
    ('rainy-day-tbilisi',  'sulfur-baths-abanotubani',       1, N'Rain feels better when you are in hot water.'),
    ('rainy-day-tbilisi',  'prospero-books-caliban-coffeehouse', 2, N'Order something warm and stay all afternoon.'),
    ('rainy-day-tbilisi',  'writers-house-of-georgia',       3, N'Linger over a book in a faded mansion.'),
    ('rainy-day-tbilisi',  'gabriadze-clock-tower',          4, N'Even in drizzle the hourly performance is worth a look.')
) AS s (CollectionSlug, PlaceSlug, SortOrder, Note)
JOIN collections.Collections c ON c.Kind = 0 AND c.Slug = s.CollectionSlug
JOIN places.Places pl ON pl.CityId = @Tbilisi AND pl.Slug = s.PlaceSlug
WHERE NOT EXISTS (SELECT 1 FROM collections.CollectionItems x WHERE x.CollectionId = c.Id AND x.PlaceId = pl.Id);

/* ---------- Itinerary ---------- */
INSERT itineraries.Itineraries (CityId, Slug, Kind, OwnerId, Title, Summary, Body, DayCount, EstimatedMinutes, Visibility, Status, PublishedAt)
SELECT @Tbilisi, 'old-tbilisi-in-a-day', 0, @Editor,
       N'Old Tbilisi, the weird way',
       N'Hot springs, a hidden valley, a leaning clock tower and doors worth pushing open.',
       N'A slow day through the oldest part of the city. Start with steam, end among balconies.',
       1, 420, 2, 1, SYSUTCDATETIME()
WHERE NOT EXISTS (SELECT 1 FROM itineraries.Itineraries x WHERE x.CityId = @Tbilisi AND x.Kind = 0 AND x.Slug = 'old-tbilisi-in-a-day');

INSERT itineraries.ItineraryStops (ItineraryId, PlaceId, DayNumber, StopOrder, SuggestedTime, DurationMinutes, Note, TransportToNext, TransportNote)
SELECT i.Id, pl.Id, 1, s.StopOrder, s.StartTime, s.Minutes, s.Note, CASE WHEN s.TransportNote IS NULL THEN NULL ELSE 0 END, s.TransportNote
FROM (VALUES
    ('sulfur-baths-abanotubani',    1, CAST('10:00' AS TIME(0)), 90, N'Begin with a private room and a scrub.', N'10-minute walk up the river path'),
    ('botanical-garden-waterfall',  2, CAST('12:00' AS TIME(0)), 75, N'Wander to the waterfall valley.',          N'Walk back down toward the old town'),
    ('gabriadze-clock-tower',       3, CAST('14:00' AS TIME(0)), 30, N'Catch the hourly performance.',            N'About 15 minutes on foot'),
    ('sololaki-courtyards',         4, CAST('15:30' AS TIME(0)), 90, N'Push on unlocked doors and look up.',      NULL)
) AS s (PlaceSlug, StopOrder, StartTime, Minutes, Note, TransportNote)
JOIN itineraries.Itineraries i ON i.CityId = @Tbilisi AND i.Kind = 0 AND i.Slug = 'old-tbilisi-in-a-day'
JOIN places.Places pl ON pl.CityId = @Tbilisi AND pl.Slug = s.PlaceSlug
WHERE NOT EXISTS (SELECT 1 FROM itineraries.ItineraryStops x WHERE x.ItineraryId = i.Id AND x.DayNumber = 1 AND x.StopOrder = s.StopOrder);

COMMIT TRANSACTION;

/* =====================================================================
   Weird Places — taxonomy timestamps.
   Adds audit timestamps to categories, moods and tags.

   The guards make this safe to apply to databases where these statements
   were already run manually before this migration was documented.
   ===================================================================== */

IF COL_LENGTH('places.Categories', 'CreatedAt') IS NULL
BEGIN
    ALTER TABLE places.Categories
        ADD CreatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Categories_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Categories_UpdatedAt DEFAULT SYSUTCDATETIME();
END;
GO

IF COL_LENGTH('places.Moods', 'CreatedAt') IS NULL
BEGIN
    ALTER TABLE places.Moods
        ADD CreatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Moods_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Moods_UpdatedAt DEFAULT SYSUTCDATETIME();
END;
GO

IF COL_LENGTH('places.Tags', 'CreatedAt') IS NULL
BEGIN
    ALTER TABLE places.Tags
        ADD CreatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Tags_CreatedAt DEFAULT SYSUTCDATETIME(),
            UpdatedAt DATETIME2(0) NOT NULL
                CONSTRAINT DF_Tags_UpdatedAt DEFAULT SYSUTCDATETIME();
END;
GO

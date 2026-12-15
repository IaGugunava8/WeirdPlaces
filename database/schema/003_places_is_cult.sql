/* =====================================================================
   Weird Places — IsCult flag on places.
   Nullable: NULL and 0 both mean "not cult"; existing rows stay NULL.
   ===================================================================== */
ALTER TABLE places.Places
    ADD IsCult BIT NULL;
GO

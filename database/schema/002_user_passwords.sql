/* =====================================================================
   Weird Places — sign-in support.
   Adds a password hash to identity.Users. NULL means "cannot sign in"
   (e.g. the sample editor account created by the seed data).
   Roles reuse the existing Users.Role column:
     0 Member (a regular user)   3 Admin
   ===================================================================== */
ALTER TABLE [identity].Users ADD PasswordHash NVARCHAR(500) NULL;
GO

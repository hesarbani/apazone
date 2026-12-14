-- REVIEW ONLY. Run against the intended database with a separate DBA principal.
-- Replace [ApazoneRuntime] with a dedicated database role mapped to the IIS service identity.
-- Grant the reviewed SELECT/INSERT/UPDATE/DELETE rights for operational tables separately.
DENY UPDATE, DELETE ON OBJECT::dbo.AdminAudit TO [ApazoneRuntime];
DENY ALTER ON SCHEMA::dbo TO [ApazoneRuntime];
-- Runtime must not be db_owner, db_ddladmin, sysadmin, or own the schema/tables.
-- Migration identity must be separate. Permissions do not restrict sysadmin or table owners.
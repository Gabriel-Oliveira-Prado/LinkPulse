using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Server.Security;

public static class PostgresRlsInitializer
{
    public static async Task InitializeAsync(LinkPulseDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(Sql, cancellationToken);
    }

    private const string Sql = """
        ALTER TABLE "Clicks"
          ADD COLUMN IF NOT EXISTS "AccessSource" character varying(20) NOT NULL DEFAULT 'direct';
        ALTER TABLE "PendingClicks"
          ADD COLUMN IF NOT EXISTS "AccessSource" character varying(20) NOT NULL DEFAULT 'direct';
        CREATE INDEX IF NOT EXISTS "IX_Clicks_LinkId_AccessSource"
          ON "Clicks" ("LinkId", "AccessSource");

        ALTER TABLE "Links" ENABLE ROW LEVEL SECURITY;
        ALTER TABLE "Clicks" ENABLE ROW LEVEL SECURITY;
        ALTER TABLE "PendingClicks" ENABLE ROW LEVEL SECURITY;
        ALTER TABLE "Links" FORCE ROW LEVEL SECURITY;
        ALTER TABLE "Clicks" FORCE ROW LEVEL SECURITY;
        ALTER TABLE "PendingClicks" FORCE ROW LEVEL SECURITY;

        DROP POLICY IF EXISTS linkpulse_links_select ON "Links";
        DROP POLICY IF EXISTS linkpulse_links_insert ON "Links";
        DROP POLICY IF EXISTS linkpulse_links_update ON "Links";
        DROP POLICY IF EXISTS linkpulse_links_delete ON "Links";
        CREATE POLICY linkpulse_links_select ON "Links" FOR SELECT
          USING (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL
                 OR "OwnerId" = current_setting('linkpulse.owner_id', true));
        CREATE POLICY linkpulse_links_insert ON "Links" FOR INSERT
          WITH CHECK (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL
                      OR "OwnerId" = current_setting('linkpulse.owner_id', true));
        CREATE POLICY linkpulse_links_update ON "Links" FOR UPDATE
          USING (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL
                 OR "OwnerId" = current_setting('linkpulse.owner_id', true))
          WITH CHECK (true);
        CREATE POLICY linkpulse_links_delete ON "Links" FOR DELETE
          USING (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL
                 OR "OwnerId" = current_setting('linkpulse.owner_id', true));

        DROP POLICY IF EXISTS linkpulse_clicks_owner ON "Clicks";
        CREATE POLICY linkpulse_clicks_owner ON "Clicks"
          USING (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL OR EXISTS (
            SELECT 1 FROM "Links"
            WHERE "Links"."Id" = "Clicks"."LinkId"
              AND "Links"."OwnerId" = current_setting('linkpulse.owner_id', true)))
          WITH CHECK (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL OR EXISTS (
            SELECT 1 FROM "Links"
            WHERE "Links"."Id" = "Clicks"."LinkId"
              AND "Links"."OwnerId" = current_setting('linkpulse.owner_id', true)));

        DROP POLICY IF EXISTS linkpulse_pending_clicks_owner ON "PendingClicks";
        CREATE POLICY linkpulse_pending_clicks_owner ON "PendingClicks"
          USING (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL OR EXISTS (
            SELECT 1 FROM "Links"
            WHERE "Links"."Id" = "PendingClicks"."LinkId"
              AND "Links"."OwnerId" = current_setting('linkpulse.owner_id', true)))
          WITH CHECK (NULLIF(current_setting('linkpulse.owner_id', true), '') IS NULL OR EXISTS (
            SELECT 1 FROM "Links"
            WHERE "Links"."Id" = "PendingClicks"."LinkId"
              AND "Links"."OwnerId" = current_setting('linkpulse.owner_id', true)));
        """;
}

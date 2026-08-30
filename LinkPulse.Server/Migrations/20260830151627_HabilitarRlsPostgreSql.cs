using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    public partial class HabilitarRlsPostgreSql : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "LinksEncurtados" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "Cliques" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "CliquesPendentes" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "LinksEncurtados" FORCE ROW LEVEL SECURITY;
                ALTER TABLE "Cliques" FORCE ROW LEVEL SECURITY;
                ALTER TABLE "CliquesPendentes" FORCE ROW LEVEL SECURITY;

                CREATE POLICY politica_links_selecionar ON "LinksEncurtados" FOR SELECT
                  USING (
                    current_setting('linkpulse.escopo', true) IN ('interno', 'publico')
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND "IdProprietario" = current_setting('linkpulse.id_proprietario', true)
                    )
                  );

                CREATE POLICY politica_links_inserir ON "LinksEncurtados" FOR INSERT
                  WITH CHECK (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND "IdProprietario" = current_setting('linkpulse.id_proprietario', true)
                    )
                  );

                CREATE POLICY politica_links_atualizar ON "LinksEncurtados" FOR UPDATE
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND "IdProprietario" = current_setting('linkpulse.id_proprietario', true)
                    )
                  )
                  WITH CHECK (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND "IdProprietario" = current_setting('linkpulse.id_proprietario', true)
                    )
                  );

                CREATE POLICY politica_links_excluir ON "LinksEncurtados" FOR DELETE
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND "IdProprietario" = current_setting('linkpulse.id_proprietario', true)
                    )
                  );

                CREATE POLICY politica_cliques_selecionar ON "Cliques" FOR SELECT
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND EXISTS (
                        SELECT 1
                        FROM "LinksEncurtados"
                        WHERE "LinksEncurtados"."Id" = "Cliques"."IdLink"
                          AND "LinksEncurtados"."IdProprietario" =
                            current_setting('linkpulse.id_proprietario', true)
                      )
                    )
                  );

                CREATE POLICY politica_cliques_inserir ON "Cliques" FOR INSERT
                  WITH CHECK (current_setting('linkpulse.escopo', true) = 'interno');

                CREATE POLICY politica_cliques_atualizar ON "Cliques" FOR UPDATE
                  USING (current_setting('linkpulse.escopo', true) = 'interno')
                  WITH CHECK (current_setting('linkpulse.escopo', true) = 'interno');

                CREATE POLICY politica_cliques_excluir ON "Cliques" FOR DELETE
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND EXISTS (
                        SELECT 1
                        FROM "LinksEncurtados"
                        WHERE "LinksEncurtados"."Id" = "Cliques"."IdLink"
                          AND "LinksEncurtados"."IdProprietario" =
                            current_setting('linkpulse.id_proprietario', true)
                      )
                    )
                  );

                CREATE POLICY politica_pendentes_selecionar ON "CliquesPendentes" FOR SELECT
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND EXISTS (
                        SELECT 1
                        FROM "LinksEncurtados"
                        WHERE "LinksEncurtados"."Id" = "CliquesPendentes"."IdLink"
                          AND "LinksEncurtados"."IdProprietario" =
                            current_setting('linkpulse.id_proprietario', true)
                      )
                    )
                  );

                CREATE POLICY politica_pendentes_inserir ON "CliquesPendentes" FOR INSERT
                  WITH CHECK (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'publico'
                      AND EXISTS (
                        SELECT 1
                        FROM "LinksEncurtados"
                        WHERE "LinksEncurtados"."Id" = "CliquesPendentes"."IdLink"
                      )
                    )
                  );

                CREATE POLICY politica_pendentes_atualizar ON "CliquesPendentes" FOR UPDATE
                  USING (current_setting('linkpulse.escopo', true) = 'interno')
                  WITH CHECK (current_setting('linkpulse.escopo', true) = 'interno');

                CREATE POLICY politica_pendentes_excluir ON "CliquesPendentes" FOR DELETE
                  USING (
                    current_setting('linkpulse.escopo', true) = 'interno'
                    OR (
                      current_setting('linkpulse.escopo', true) = 'proprietario'
                      AND EXISTS (
                        SELECT 1
                        FROM "LinksEncurtados"
                        WHERE "LinksEncurtados"."Id" = "CliquesPendentes"."IdLink"
                          AND "LinksEncurtados"."IdProprietario" =
                            current_setting('linkpulse.id_proprietario', true)
                      )
                    )
                  );
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS politica_pendentes_excluir ON "CliquesPendentes";
                DROP POLICY IF EXISTS politica_pendentes_atualizar ON "CliquesPendentes";
                DROP POLICY IF EXISTS politica_pendentes_inserir ON "CliquesPendentes";
                DROP POLICY IF EXISTS politica_pendentes_selecionar ON "CliquesPendentes";
                DROP POLICY IF EXISTS politica_cliques_excluir ON "Cliques";
                DROP POLICY IF EXISTS politica_cliques_atualizar ON "Cliques";
                DROP POLICY IF EXISTS politica_cliques_inserir ON "Cliques";
                DROP POLICY IF EXISTS politica_cliques_selecionar ON "Cliques";
                DROP POLICY IF EXISTS politica_links_excluir ON "LinksEncurtados";
                DROP POLICY IF EXISTS politica_links_atualizar ON "LinksEncurtados";
                DROP POLICY IF EXISTS politica_links_inserir ON "LinksEncurtados";
                DROP POLICY IF EXISTS politica_links_selecionar ON "LinksEncurtados";
                ALTER TABLE "CliquesPendentes" DISABLE ROW LEVEL SECURITY;
                ALTER TABLE "Cliques" DISABLE ROW LEVEL SECURITY;
                ALTER TABLE "LinksEncurtados" DISABLE ROW LEVEL SECURITY;
                """);
        }
    }
}

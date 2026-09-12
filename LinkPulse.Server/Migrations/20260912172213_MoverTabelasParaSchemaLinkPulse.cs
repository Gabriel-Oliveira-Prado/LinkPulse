using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    /// <inheritdoc />
    public partial class MoverTabelasParaSchemaLinkPulse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "linkpulse");

            migrationBuilder.RenameTable(
                name: "Usuarios",
                newName: "Usuarios",
                newSchema: "linkpulse");

            migrationBuilder.RenameTable(
                name: "LinksEncurtados",
                newName: "LinksEncurtados",
                newSchema: "linkpulse");

            migrationBuilder.RenameTable(
                name: "CliquesPendentes",
                newName: "CliquesPendentes",
                newSchema: "linkpulse");

            migrationBuilder.RenameTable(
                name: "Cliques",
                newName: "Cliques",
                newSchema: "linkpulse");

            // As procedures já estavam no schema linkpulse, mas seus corpos ainda
            // apontavam para as tabelas em public. Recria somente essas definições,
            // preservando assinaturas, permissões e os dados existentes.
            migrationBuilder.Sql("""
                DO $atualizar_rotinas$
                DECLARE
                    rotina record;
                    definicao text;
                    nova_definicao text;
                BEGIN
                    FOR rotina IN
                        SELECT procedimento.oid
                        FROM pg_proc procedimento
                        JOIN pg_namespace esquema
                          ON esquema.oid = procedimento.pronamespace
                        WHERE esquema.nspname = 'linkpulse'
                          AND procedimento.prokind = 'p'
                    LOOP
                        definicao := pg_get_functiondef(rotina.oid);
                        nova_definicao := replace(definicao, 'public."', 'linkpulse."');
                        nova_definicao := replace(
                            nova_definicao,
                            '''public''',
                            '''linkpulse''');

                        IF nova_definicao IS DISTINCT FROM definicao THEN
                            EXECUTE nova_definicao;
                        END IF;
                    END LOOP;
                END
                $atualizar_rotinas$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Usuarios",
                schema: "linkpulse",
                newName: "Usuarios");

            migrationBuilder.RenameTable(
                name: "LinksEncurtados",
                schema: "linkpulse",
                newName: "LinksEncurtados");

            migrationBuilder.RenameTable(
                name: "CliquesPendentes",
                schema: "linkpulse",
                newName: "CliquesPendentes");

            migrationBuilder.RenameTable(
                name: "Cliques",
                schema: "linkpulse",
                newName: "Cliques");

            migrationBuilder.Sql("""
                DO $restaurar_rotinas$
                DECLARE
                    rotina record;
                    definicao text;
                    nova_definicao text;
                BEGIN
                    FOR rotina IN
                        SELECT procedimento.oid
                        FROM pg_proc procedimento
                        JOIN pg_namespace esquema
                          ON esquema.oid = procedimento.pronamespace
                        WHERE esquema.nspname = 'linkpulse'
                          AND procedimento.prokind = 'p'
                    LOOP
                        definicao := pg_get_functiondef(rotina.oid);
                        nova_definicao := replace(definicao, 'linkpulse."', 'public."');
                        nova_definicao := replace(
                            nova_definicao,
                            '''linkpulse''',
                            '''public''');

                        IF nova_definicao IS DISTINCT FROM definicao THEN
                            EXECUTE nova_definicao;
                        END IF;
                    END LOOP;
                END
                $restaurar_rotinas$;
                """);
        }
    }
}

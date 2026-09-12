using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations;

[DbContext(typeof(LinkPulseDbContext))]
[Migration("20260910120000_SimplificarConsultasLinks")]
public sealed class SimplificarConsultasLinks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP PROCEDURE linkpulse.sp_consultar_horarios_cliques(
                uuid, timestamp with time zone, timestamp with time zone, text);

            CREATE PROCEDURE linkpulse.sp_consultar_cliques_por_dia(
                IN id_link uuid,
                IN inicio timestamp with time zone,
                IN fim timestamp with time zone,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT coalesce(
                    jsonb_agg(
                        jsonb_build_object(
                            'Data', dados.data,
                            'Quantidade', dados.quantidade)
                        ORDER BY dados.data),
                    '[]'::jsonb)::text
                INTO resultado
                FROM (
                    SELECT
                        to_char(
                            (clique."RegistradoEm" AT TIME ZONE 'UTC')::date,
                            'YYYY-MM-DD') AS data,
                        count(*)::integer AS quantidade
                    FROM public."Cliques" clique
                    WHERE clique."IdLink" = id_link
                      AND clique."RegistradoEm" >= inicio
                      AND clique."RegistradoEm" < fim
                    GROUP BY (clique."RegistradoEm" AT TIME ZONE 'UTC')::date
                ) dados;
            END;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alternar_estado_link(text);

            CREATE PROCEDURE linkpulse.sp_alternar_estado_link(
                IN codigo text,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                id_alterado uuid;
            BEGIN
                UPDATE public."LinksEncurtados" link
                SET "Ativo" = NOT link."Ativo"
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                RETURNING link."Id" INTO id_alterado;

                SELECT jsonb_build_object(
                    'Id', link."Id",
                    'Codigo', link."Codigo",
                    'UrlOriginal', link."UrlOriginal",
                    'CriadoEm', link."CriadoEm",
                    'ExpiraEm', link."ExpiraEm",
                    'Ativo', link."Ativo",
                    'TotalCliques', (
                        SELECT count(*)::integer
                        FROM public."Cliques" clique
                        WHERE clique."IdLink" = link."Id"),
                    'Pasta', link."Pasta",
                    'Etiquetas', to_jsonb(
                        CASE
                            WHEN trim(both '|' from link."Etiquetas") = ''
                                THEN ARRAY[]::text[]
                            ELSE string_to_array(
                                trim(both '|' from link."Etiquetas"), '|')
                        END),
                    'DominioPersonalizado', link."DominioPersonalizado")::text
                INTO resultado
                FROM public."LinksEncurtados" link
                WHERE link."Id" = id_alterado;
            END;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alterar_expiracao_link(
                text, timestamp with time zone);

            CREATE PROCEDURE linkpulse.sp_alterar_expiracao_link(
                IN codigo text,
                IN expira_em timestamp with time zone,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                id_alterado uuid;
            BEGIN
                UPDATE public."LinksEncurtados" link
                SET "ExpiraEm" = expira_em,
                    "Ativo" = true
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                RETURNING link."Id" INTO id_alterado;

                SELECT jsonb_build_object(
                    'Id', link."Id",
                    'Codigo', link."Codigo",
                    'UrlOriginal', link."UrlOriginal",
                    'CriadoEm', link."CriadoEm",
                    'ExpiraEm', link."ExpiraEm",
                    'Ativo', link."Ativo",
                    'TotalCliques', (
                        SELECT count(*)::integer
                        FROM public."Cliques" clique
                        WHERE clique."IdLink" = link."Id"),
                    'Pasta', link."Pasta",
                    'Etiquetas', to_jsonb(
                        CASE
                            WHEN trim(both '|' from link."Etiquetas") = ''
                                THEN ARRAY[]::text[]
                            ELSE string_to_array(
                                trim(both '|' from link."Etiquetas"), '|')
                        END),
                    'DominioPersonalizado', link."DominioPersonalizado")::text
                INTO resultado
                FROM public."LinksEncurtados" link
                WHERE link."Id" = id_alterado;
            END;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alterar_metadados_link(text, text, text, text);

            CREATE PROCEDURE linkpulse.sp_alterar_metadados_link(
                IN codigo text,
                IN pasta text,
                IN etiquetas text,
                IN dominio text,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                id_alterado uuid;
            BEGIN
                UPDATE public."LinksEncurtados" link
                SET "Pasta" = pasta,
                    "Etiquetas" = etiquetas,
                    "DominioPersonalizado" = dominio
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                RETURNING link."Id" INTO id_alterado;

                SELECT jsonb_build_object(
                    'Id', link."Id",
                    'Codigo', link."Codigo",
                    'UrlOriginal', link."UrlOriginal",
                    'CriadoEm', link."CriadoEm",
                    'ExpiraEm', link."ExpiraEm",
                    'Ativo', link."Ativo",
                    'TotalCliques', (
                        SELECT count(*)::integer
                        FROM public."Cliques" clique
                        WHERE clique."IdLink" = link."Id"),
                    'Pasta', link."Pasta",
                    'Etiquetas', to_jsonb(
                        CASE
                            WHEN trim(both '|' from link."Etiquetas") = ''
                                THEN ARRAY[]::text[]
                            ELSE string_to_array(
                                trim(both '|' from link."Etiquetas"), '|')
                        END),
                    'DominioPersonalizado', link."DominioPersonalizado")::text
                INTO resultado
                FROM public."LinksEncurtados" link
                WHERE link."Id" = id_alterado;
            END;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_excluir_link(text);

            CREATE PROCEDURE linkpulse.sp_excluir_link(
                IN codigo text,
                INOUT excluido boolean)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                quantidade_excluida integer;
            BEGIN
                DELETE FROM public."LinksEncurtados" link
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;

                GET DIAGNOSTICS quantidade_excluida = ROW_COUNT;
                excluido := quantidade_excluida > 0;
            END;
            $procedure$;

            REVOKE EXECUTE ON PROCEDURE linkpulse.sp_consultar_cliques_por_dia(
                uuid, timestamp with time zone, timestamp with time zone, text)
                FROM PUBLIC;
            REVOKE EXECUTE ON PROCEDURE linkpulse.sp_alternar_estado_link(text, text)
                FROM PUBLIC;
            REVOKE EXECUTE ON PROCEDURE linkpulse.sp_alterar_expiracao_link(
                text, timestamp with time zone, text)
                FROM PUBLIC;
            REVOKE EXECUTE ON PROCEDURE linkpulse.sp_alterar_metadados_link(
                text, text, text, text, text)
                FROM PUBLIC;
            REVOKE EXECUTE ON PROCEDURE linkpulse.sp_excluir_link(text, boolean)
                FROM PUBLIC;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP PROCEDURE linkpulse.sp_consultar_cliques_por_dia(
                uuid, timestamp with time zone, timestamp with time zone, text);

            CREATE PROCEDURE linkpulse.sp_consultar_horarios_cliques(
                IN id_link uuid,
                IN inicio timestamp with time zone,
                IN fim timestamp with time zone,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT coalesce(
                    jsonb_agg(
                        to_jsonb(clique."RegistradoEm")
                        ORDER BY clique."RegistradoEm"),
                    '[]'::jsonb)::text
                INTO resultado
                FROM public."Cliques" clique
                WHERE clique."IdLink" = id_link
                  AND clique."RegistradoEm" >= inicio
                  AND clique."RegistradoEm" < fim;
            END;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alternar_estado_link(text, text);
            CREATE PROCEDURE linkpulse.sp_alternar_estado_link(codigo text)
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                UPDATE public."LinksEncurtados" link
                SET "Ativo" = NOT link."Ativo"
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alterar_expiracao_link(
                text, timestamp with time zone, text);
            CREATE PROCEDURE linkpulse.sp_alterar_expiracao_link(
                codigo text,
                expira_em timestamp with time zone)
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                UPDATE public."LinksEncurtados" link
                SET "ExpiraEm" = expira_em,
                    "Ativo" = true
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_alterar_metadados_link(
                text, text, text, text, text);
            CREATE PROCEDURE linkpulse.sp_alterar_metadados_link(
                codigo text,
                pasta text,
                etiquetas text,
                dominio text)
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                UPDATE public."LinksEncurtados" link
                SET "Pasta" = pasta,
                    "Etiquetas" = etiquetas,
                    "DominioPersonalizado" = dominio
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;
            $procedure$;

            DROP PROCEDURE linkpulse.sp_excluir_link(text, boolean);
            CREATE PROCEDURE linkpulse.sp_excluir_link(codigo text)
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                DELETE FROM public."LinksEncurtados" link
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;
            $procedure$;
            """);
    }
}

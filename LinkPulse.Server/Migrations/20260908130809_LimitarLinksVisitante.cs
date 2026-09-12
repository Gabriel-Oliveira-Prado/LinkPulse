using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    public partial class LimitarLinksVisitante : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE PROCEDURE public.sp_cadastrar_usuario(
                    id uuid,
                    id_proprietario text,
                    email text,
                    email_normalizado text,
                    hash_senha text,
                    hash_codigo_recuperacao text,
                    selo_seguranca text,
                    criado_em timestamp with time zone)
                LANGUAGE plpgsql
                SECURITY INVOKER
                SET search_path = pg_catalog, public
                AS $procedure$
                BEGIN
                    IF id_proprietario IS DISTINCT FROM
                        current_setting('linkpulse.id_proprietario', true) THEN
                        RAISE EXCEPTION 'O proprietário não corresponde à sessão.'
                            USING ERRCODE = '42501';
                    END IF;

                    PERFORM pg_advisory_xact_lock(hashtextextended(
                        'linkpulse:links:' || id_proprietario,
                        0));

                    INSERT INTO public."Usuarios" (
                        "Id",
                        "IdProprietario",
                        "Email",
                        "EmailNormalizado",
                        "HashSenha",
                        "HashCodigoRecuperacao",
                        "SeloSeguranca",
                        "TentativasFalhasLogin",
                        "BloqueadoAte",
                        "CriadoEm")
                    VALUES (
                        id,
                        id_proprietario,
                        email,
                        email_normalizado,
                        hash_senha,
                        hash_codigo_recuperacao,
                        selo_seguranca,
                        0,
                        NULL,
                        criado_em);

                    UPDATE public."LinksEncurtados" link
                    SET "IdUsuario" = id
                    WHERE link."IdProprietario" = id_proprietario
                      AND link."IdUsuario" IS NULL;
                END;
                $procedure$;

                DROP PROCEDURE public.sp_salvar_link(
                    uuid, text, text, text, text, text,
                    timestamp with time zone, timestamp with time zone, boolean);

                CREATE PROCEDURE public.sp_salvar_link(
                    id uuid,
                    codigo text,
                    url_original text,
                    dominio text,
                    pasta text,
                    etiquetas text,
                    criado_em timestamp with time zone,
                    expira_em timestamp with time zone,
                    ativo boolean,
                    limite_visitante integer)
                LANGUAGE plpgsql
                SECURITY INVOKER
                SET search_path = pg_catalog, public
                AS $procedure$
                DECLARE
                    id_proprietario_sessao text;
                    id_usuario_sessao uuid;
                BEGIN
                    id_proprietario_sessao :=
                        current_setting('linkpulse.id_proprietario', true);
                    id_usuario_sessao := NULLIF(
                        current_setting('linkpulse.id_usuario', true), '')::uuid;

                    IF id_proprietario_sessao IS NULL
                       OR trim(id_proprietario_sessao) = '' THEN
                        RAISE EXCEPTION 'A sessão não possui proprietário.'
                            USING ERRCODE = '42501';
                    END IF;

                    IF id_usuario_sessao IS NULL THEN
                        IF limite_visitante IS DISTINCT FROM 3 THEN
                            RAISE EXCEPTION 'O limite de visitante é inválido.'
                                USING ERRCODE = '22023';
                        END IF;

                        PERFORM pg_advisory_xact_lock(hashtextextended(
                            'linkpulse:links:' || id_proprietario_sessao,
                             0));

                        IF EXISTS (
                            SELECT 1
                            FROM public."Usuarios" usuario
                            WHERE usuario."IdProprietario" = id_proprietario_sessao
                        ) THEN
                            RAISE EXCEPTION 'A sessão visitante já foi convertida em uma conta.'
                                USING ERRCODE = 'LP004';
                        END IF;

                        IF (
                            SELECT count(*)
                            FROM public."LinksEncurtados" link
                            WHERE link."IdProprietario" = id_proprietario_sessao
                              AND link."IdUsuario" IS NULL
                        ) >= limite_visitante THEN
                            RAISE EXCEPTION 'Limite de links da sessão visitante atingido.'
                                USING ERRCODE = 'LP003';
                        END IF;
                    END IF;

                    INSERT INTO public."LinksEncurtados" (
                        "Id",
                        "IdUsuario",
                        "IdProprietario",
                        "Codigo",
                        "UrlOriginal",
                        "DominioPersonalizado",
                        "Pasta",
                        "Etiquetas",
                        "CriadoEm",
                        "ExpiraEm",
                        "Ativo")
                    VALUES (
                        id,
                        id_usuario_sessao,
                        id_proprietario_sessao,
                        codigo,
                        url_original,
                        dominio,
                        pasta,
                        etiquetas,
                        criado_em,
                        expira_em,
                        ativo);
                END;
                $procedure$;

                REVOKE EXECUTE ON PROCEDURE public.sp_salvar_link(
                    uuid, text, text, text, text, text,
                    timestamp with time zone, timestamp with time zone,
                    boolean, integer)
                FROM PUBLIC;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE PROCEDURE public.sp_cadastrar_usuario(
                    id uuid,
                    id_proprietario text,
                    email text,
                    email_normalizado text,
                    hash_senha text,
                    hash_codigo_recuperacao text,
                    selo_seguranca text,
                    criado_em timestamp with time zone)
                LANGUAGE plpgsql
                SECURITY INVOKER
                SET search_path = pg_catalog, public
                AS $procedure$
                BEGIN
                    IF id_proprietario IS DISTINCT FROM
                        current_setting('linkpulse.id_proprietario', true) THEN
                        RAISE EXCEPTION 'O proprietário não corresponde à sessão.'
                            USING ERRCODE = '42501';
                    END IF;

                    INSERT INTO public."Usuarios" (
                        "Id",
                        "IdProprietario",
                        "Email",
                        "EmailNormalizado",
                        "HashSenha",
                        "HashCodigoRecuperacao",
                        "SeloSeguranca",
                        "TentativasFalhasLogin",
                        "BloqueadoAte",
                        "CriadoEm")
                    VALUES (
                        id,
                        id_proprietario,
                        email,
                        email_normalizado,
                        hash_senha,
                        hash_codigo_recuperacao,
                        selo_seguranca,
                        0,
                        NULL,
                        criado_em);

                    UPDATE public."LinksEncurtados" link
                    SET "IdUsuario" = id
                    WHERE link."IdProprietario" = id_proprietario
                      AND link."IdUsuario" IS NULL;
                END;
                $procedure$;

                DROP PROCEDURE public.sp_salvar_link(
                    uuid, text, text, text, text, text,
                    timestamp with time zone, timestamp with time zone,
                    boolean, integer);

                CREATE PROCEDURE public.sp_salvar_link(
                    id uuid,
                    codigo text,
                    url_original text,
                    dominio text,
                    pasta text,
                    etiquetas text,
                    criado_em timestamp with time zone,
                    expira_em timestamp with time zone,
                    ativo boolean)
                LANGUAGE sql
                SECURITY INVOKER
                SET search_path = pg_catalog, public
                AS $procedure$
                    INSERT INTO public."LinksEncurtados" (
                        "Id",
                        "IdUsuario",
                        "IdProprietario",
                        "Codigo",
                        "UrlOriginal",
                        "DominioPersonalizado",
                        "Pasta",
                        "Etiquetas",
                        "CriadoEm",
                        "ExpiraEm",
                        "Ativo")
                    VALUES (
                        id,
                        NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid,
                        current_setting('linkpulse.id_proprietario', true),
                        codigo,
                        url_original,
                        dominio,
                        pasta,
                        etiquetas,
                        criado_em,
                        expira_em,
                        ativo);
                $procedure$;
                """);
        }
    }
}

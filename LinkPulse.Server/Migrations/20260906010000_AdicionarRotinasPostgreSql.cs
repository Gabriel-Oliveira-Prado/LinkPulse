using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations;

[DbContext(typeof(LinkPulseDbContext))]
[Migration("20260906010000_AdicionarRotinasPostgreSql")]
public sealed class AdicionarRotinasPostgreSql : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE PROCEDURE public.sp_definir_contexto_sessao(
                escopo text,
                id_proprietario text,
                id_usuario text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                IF escopo NOT IN ('proprietario', 'publico', 'interno', 'nenhum') THEN
                    RAISE EXCEPTION 'Escopo de sessão inválido.'
                        USING ERRCODE = '22023';
                END IF;

                PERFORM set_config('linkpulse.escopo', escopo, false);
                PERFORM set_config(
                    'linkpulse.id_proprietario',
                    coalesce(id_proprietario, ''),
                    false);
                PERFORM set_config(
                    'linkpulse.id_usuario',
                    coalesce(id_usuario, ''),
                    false);
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_usuario_email_existe(
                IN email_normalizado text,
                INOUT existe boolean)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT EXISTS (
                    SELECT 1
                    FROM public."Usuarios" usuario
                    WHERE usuario."EmailNormalizado" = email_normalizado)
                INTO existe;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_usuario_por_email(
                IN email_normalizado text,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT jsonb_build_object(
                    'Id', usuario."Id",
                    'IdProprietario', usuario."IdProprietario",
                    'Email', usuario."Email",
                    'EmailNormalizado', usuario."EmailNormalizado",
                    'HashSenha', usuario."HashSenha",
                    'HashCodigoRecuperacao', usuario."HashCodigoRecuperacao",
                    'SeloSeguranca', usuario."SeloSeguranca",
                    'TentativasFalhasLogin', usuario."TentativasFalhasLogin",
                    'BloqueadoAte', usuario."BloqueadoAte",
                    'CriadoEm', usuario."CriadoEm")::text
                INTO resultado
                FROM public."Usuarios" usuario
                WHERE usuario."EmailNormalizado" = email_normalizado
                LIMIT 1;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_usuario_por_id(
                IN id uuid,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT jsonb_build_object(
                    'Id', usuario."Id",
                    'IdProprietario', usuario."IdProprietario",
                    'Email', usuario."Email",
                    'EmailNormalizado', usuario."EmailNormalizado",
                    'HashSenha', usuario."HashSenha",
                    'HashCodigoRecuperacao', usuario."HashCodigoRecuperacao",
                    'SeloSeguranca', usuario."SeloSeguranca",
                    'TentativasFalhasLogin', usuario."TentativasFalhasLogin",
                    'BloqueadoAte', usuario."BloqueadoAte",
                    'CriadoEm', usuario."CriadoEm")::text
                INTO resultado
                FROM public."Usuarios" usuario
                WHERE usuario."Id" = id
                LIMIT 1;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_selo_usuario(
                IN id uuid,
                INOUT selo_seguranca text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT usuario."SeloSeguranca"::text
                INTO selo_seguranca
                FROM public."Usuarios" usuario
                WHERE usuario."Id" = id;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_cadastrar_usuario(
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

            CREATE PROCEDURE public.sp_salvar_usuario(
                id uuid,
                hash_senha text,
                hash_codigo_recuperacao text,
                selo_seguranca text,
                tentativas_falhas_login integer,
                bloqueado_ate timestamp with time zone,
                vincular_links_visitante boolean)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                id_proprietario_destino text;
                id_proprietario_visitante text;
            BEGIN
                UPDATE public."Usuarios" usuario
                SET "HashSenha" = hash_senha,
                    "HashCodigoRecuperacao" = hash_codigo_recuperacao,
                    "SeloSeguranca" = selo_seguranca,
                    "TentativasFalhasLogin" = tentativas_falhas_login,
                    "BloqueadoAte" = bloqueado_ate
                WHERE usuario."Id" = id
                RETURNING usuario."IdProprietario"
                INTO id_proprietario_destino;

                IF vincular_links_visitante AND id_proprietario_destino IS NOT NULL THEN
                    id_proprietario_visitante :=
                        current_setting('linkpulse.id_proprietario', true);
                    PERFORM set_config('linkpulse.escopo', 'interno', true);
                    PERFORM set_config('linkpulse.id_proprietario', '', true);
                    PERFORM set_config('linkpulse.id_usuario', '', true);

                    UPDATE public."LinksEncurtados" link
                    SET "IdProprietario" = id_proprietario_destino,
                        "IdUsuario" = id
                    WHERE link."IdProprietario" = id_proprietario_visitante
                      AND link."IdUsuario" IS NULL;
                END IF;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_excluir_usuario(id uuid)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            DECLARE
                id_proprietario_usuario text;
            BEGIN
                SELECT usuario."IdProprietario"
                INTO id_proprietario_usuario
                FROM public."Usuarios" usuario
                WHERE usuario."Id" = id;

                IF id_proprietario_usuario IS NULL THEN
                    RETURN;
                END IF;

                PERFORM set_config('linkpulse.escopo', 'interno', true);
                PERFORM set_config('linkpulse.id_proprietario', '', true);
                PERFORM set_config('linkpulse.id_usuario', '', true);
                DELETE FROM public."LinksEncurtados" link
                WHERE link."IdProprietario" = id_proprietario_usuario;
                DELETE FROM public."Usuarios" usuario
                WHERE usuario."Id" = id;
            END;
            $procedure$;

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

            CREATE PROCEDURE public.sp_consultar_link_privado(
                IN codigo text,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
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
                                trim(both '|' from link."Etiquetas"),
                                '|')
                        END),
                    'DominioPersonalizado', link."DominioPersonalizado")::text
                INTO resultado
                FROM public."LinksEncurtados" link
                WHERE link."Codigo" = codigo
                  AND link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                LIMIT 1;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_redirecionamento(
                IN codigo text,
                IN dominio text,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT jsonb_build_object(
                    'Id', link."Id",
                    'UrlOriginal', link."UrlOriginal",
                    'Ativo', link."Ativo",
                    'ExpiraEm', link."ExpiraEm")::text
                INTO resultado
                FROM public."LinksEncurtados" link
                WHERE link."Codigo" = codigo
                  AND (dominio IS NULL OR link."DominioPersonalizado" = dominio)
                LIMIT 1;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_links(
                IN busca text,
                IN pasta text,
                IN etiqueta text,
                IN status text,
                IN criado_inicio timestamp with time zone,
                IN criado_fim timestamp with time zone,
                IN pagina integer,
                IN tamanho integer,
                IN agora timestamp with time zone,
                INOUT itens text,
                INOUT total integer)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT count(*)::integer
                INTO total
                FROM public."LinksEncurtados" link
                WHERE link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                  AND (busca IS NULL
                       OR link."Codigo" ILIKE '%' || trim(busca) || '%'
                       OR link."UrlOriginal" ILIKE '%' || trim(busca) || '%')
                  AND (pasta IS NULL OR link."Pasta" = trim(pasta))
                  AND (etiqueta IS NULL OR position(
                        '|' || lower(trim(etiqueta)) || '|'
                        IN link."Etiquetas") > 0)
                  AND (
                      status IS NULL
                      OR lower(status) NOT IN ('active', 'inactive', 'expired')
                      OR (lower(status) = 'active'
                          AND link."Ativo"
                          AND (link."ExpiraEm" IS NULL OR link."ExpiraEm" > agora))
                      OR (lower(status) = 'inactive' AND NOT link."Ativo")
                      OR (lower(status) = 'expired'
                          AND link."ExpiraEm" IS NOT NULL
                          AND link."ExpiraEm" <= agora))
                  AND (criado_inicio IS NULL OR link."CriadoEm" >= criado_inicio)
                  AND (criado_fim IS NULL OR link."CriadoEm" < criado_fim);

                SELECT coalesce(
                    jsonb_agg(resultado.item ORDER BY resultado.criado_em DESC),
                    '[]'::jsonb)::text
                INTO itens
                FROM (
                    SELECT
                        link."CriadoEm" AS criado_em,
                        jsonb_build_object(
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
                                        trim(both '|' from link."Etiquetas"),
                                        '|')
                                END),
                            'DominioPersonalizado',
                                link."DominioPersonalizado") AS item
                    FROM public."LinksEncurtados" link
                    WHERE link."IdProprietario" =
                          current_setting('linkpulse.id_proprietario', true)
                      AND link."IdUsuario" IS NOT DISTINCT FROM
                          NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                      AND (busca IS NULL
                           OR link."Codigo" ILIKE '%' || trim(busca) || '%'
                           OR link."UrlOriginal" ILIKE '%' || trim(busca) || '%')
                      AND (pasta IS NULL OR link."Pasta" = trim(pasta))
                      AND (etiqueta IS NULL OR position(
                            '|' || lower(trim(etiqueta)) || '|'
                            IN link."Etiquetas") > 0)
                      AND (
                          status IS NULL
                          OR lower(status) NOT IN ('active', 'inactive', 'expired')
                          OR (lower(status) = 'active'
                              AND link."Ativo"
                              AND (link."ExpiraEm" IS NULL OR link."ExpiraEm" > agora))
                          OR (lower(status) = 'inactive' AND NOT link."Ativo")
                          OR (lower(status) = 'expired'
                              AND link."ExpiraEm" IS NOT NULL
                              AND link."ExpiraEm" <= agora))
                      AND (criado_inicio IS NULL
                           OR link."CriadoEm" >= criado_inicio)
                      AND (criado_fim IS NULL
                           OR link."CriadoEm" < criado_fim)
                    ORDER BY link."CriadoEm" DESC
                    OFFSET (
                        (greatest(pagina, 1)::bigint - 1) *
                        greatest(tamanho, 1)::bigint)
                    LIMIT greatest(tamanho, 1)
                ) resultado;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_links_exportacao(
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT coalesce(
                    jsonb_agg(resultado.item ORDER BY resultado.criado_em DESC),
                    '[]'::jsonb)::text
                INTO resultado
                FROM (
                    SELECT
                        link."CriadoEm" AS criado_em,
                        jsonb_build_object(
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
                                        trim(both '|' from link."Etiquetas"),
                                        '|')
                                END),
                            'DominioPersonalizado',
                                link."DominioPersonalizado") AS item
                    FROM public."LinksEncurtados" link
                    WHERE link."IdProprietario" =
                          current_setting('linkpulse.id_proprietario', true)
                      AND link."IdUsuario" IS NOT DISTINCT FROM
                          NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid
                ) resultado;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_alternar_estado_link(codigo text)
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

            CREATE PROCEDURE public.sp_alterar_expiracao_link(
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

            CREATE PROCEDURE public.sp_alterar_metadados_link(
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

            CREATE PROCEDURE public.sp_excluir_link(codigo text)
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

            CREATE PROCEDURE public.sp_excluir_links()
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                DELETE FROM public."LinksEncurtados" link
                WHERE link."IdProprietario" =
                      current_setting('linkpulse.id_proprietario', true)
                  AND link."IdUsuario" IS NOT DISTINCT FROM
                      NULLIF(current_setting('linkpulse.id_usuario', true), '')::uuid;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_primeiro_clique(
                IN id_link uuid,
                INOUT registrado_em timestamp with time zone)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT min(clique."RegistradoEm")
                INTO registrado_em
                FROM public."Cliques" clique
                WHERE clique."IdLink" = id_link;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_horarios_cliques(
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

            CREATE PROCEDURE public.sp_consultar_referenciadores(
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
                            'Referenciador', dados.referenciador,
                            'Quantidade', dados.quantidade)
                        ORDER BY dados.quantidade DESC),
                    '[]'::jsonb)::text
                INTO resultado
                FROM (
                    SELECT
                        coalesce(
                            clique."Referenciador",
                            'Direto / Desconhecido')::text AS referenciador,
                        count(*)::integer AS quantidade
                    FROM public."Cliques" clique
                    WHERE clique."IdLink" = id_link
                      AND clique."RegistradoEm" >= inicio
                      AND clique."RegistradoEm" < fim
                    GROUP BY coalesce(
                        clique."Referenciador",
                        'Direto / Desconhecido')
                    ORDER BY count(*) DESC
                    LIMIT 5
                ) dados;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_dispositivos(
                IN id_link uuid,
                IN inicio timestamp with time zone,
                IN fim timestamp with time zone,
                IN somente_qr boolean,
                INOUT resultado text)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                SELECT coalesce(
                    jsonb_agg(
                        jsonb_build_object(
                            'TipoDispositivo', dados.tipo_dispositivo,
                            'Quantidade', dados.quantidade)
                        ORDER BY dados.quantidade DESC),
                    '[]'::jsonb)::text
                INTO resultado
                FROM (
                    SELECT
                        coalesce(
                            clique."TipoDispositivo",
                            'Desconhecido')::text AS tipo_dispositivo,
                        count(*)::integer AS quantidade
                    FROM public."Cliques" clique
                    WHERE clique."IdLink" = id_link
                      AND clique."RegistradoEm" >= inicio
                      AND clique."RegistradoEm" < fim
                      AND (NOT somente_qr OR clique."OrigemAcesso" = 'qr')
                    GROUP BY coalesce(
                        clique."TipoDispositivo",
                        'Desconhecido')
                ) dados;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_consultar_origens(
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
                            'Origem', dados.origem,
                            'Quantidade', dados.quantidade)
                        ORDER BY dados.quantidade DESC),
                    '[]'::jsonb)::text
                INTO resultado
                FROM (
                    SELECT
                        CASE
                            WHEN clique."OrigemAcesso" = 'qr' THEN 'qr'
                            ELSE 'direct'
                        END::text AS origem,
                        count(*)::integer AS quantidade
                    FROM public."Cliques" clique
                    WHERE clique."IdLink" = id_link
                      AND clique."RegistradoEm" >= inicio
                      AND clique."RegistradoEm" < fim
                    GROUP BY CASE
                        WHEN clique."OrigemAcesso" = 'qr' THEN 'qr'
                        ELSE 'direct'
                    END
                ) dados;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_salvar_clique_pendente(
                id uuid,
                id_link uuid,
                registrado_em timestamp with time zone,
                referenciador text,
                tipo_dispositivo text,
                origem_acesso text)
            LANGUAGE sql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
                INSERT INTO public."CliquesPendentes" (
                    "Id",
                    "IdLink",
                    "RegistradoEm",
                    "Referenciador",
                    "TipoDispositivo",
                    "OrigemAcesso")
                VALUES (
                    id,
                    id_link,
                    registrado_em,
                    referenciador,
                    tipo_dispositivo,
                    origem_acesso);
            $procedure$;

            CREATE PROCEDURE public.sp_processar_cliques_pendentes(
                IN limite integer,
                INOUT processados integer)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                WITH selecionados AS MATERIALIZED (
                    SELECT pendente.*
                    FROM public."CliquesPendentes" pendente
                    ORDER BY pendente."RegistradoEm"
                    LIMIT greatest(limite, 1)
                    FOR UPDATE SKIP LOCKED
                ),
                inseridos AS (
                    INSERT INTO public."Cliques" (
                        "Id",
                        "IdLink",
                        "RegistradoEm",
                        "Referenciador",
                        "TipoDispositivo",
                        "OrigemAcesso")
                    SELECT
                        selecionado."Id",
                        selecionado."IdLink",
                        selecionado."RegistradoEm",
                        selecionado."Referenciador",
                        selecionado."TipoDispositivo",
                        selecionado."OrigemAcesso"
                    FROM selecionados selecionado
                    ON CONFLICT ("Id") DO NOTHING
                    RETURNING "Id"
                ),
                excluidos AS (
                    DELETE FROM public."CliquesPendentes" pendente
                    USING selecionados selecionado
                    WHERE pendente."Id" = selecionado."Id"
                    RETURNING pendente."Id"
                )
                SELECT count(*)::integer
                INTO processados
                FROM excluidos;
            END;
            $procedure$;

            CREATE PROCEDURE public.sp_excluir_analytics_visitantes_expirados(
                IN limite timestamp with time zone,
                INOUT cliques_excluidos integer,
                INOUT pendentes_excluidos integer)
            LANGUAGE plpgsql
            SECURITY INVOKER
            SET search_path = pg_catalog, public
            AS $procedure$
            BEGIN
                DELETE FROM public."CliquesPendentes" pendente
                USING public."LinksEncurtados" link
                WHERE pendente."IdLink" = link."Id"
                  AND link."IdUsuario" IS NULL
                  AND pendente."RegistradoEm" < limite;
                GET DIAGNOSTICS pendentes_excluidos = ROW_COUNT;

                DELETE FROM public."Cliques" clique
                USING public."LinksEncurtados" link
                WHERE clique."IdLink" = link."Id"
                  AND link."IdUsuario" IS NULL
                  AND clique."RegistradoEm" < limite;
                GET DIAGNOSTICS cliques_excluidos = ROW_COUNT;
            END;
            $procedure$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP PROCEDURE IF EXISTS public.sp_excluir_analytics_visitantes_expirados(
                timestamp with time zone, integer, integer);
            DROP PROCEDURE IF EXISTS public.sp_processar_cliques_pendentes(integer, integer);
            DROP PROCEDURE IF EXISTS public.sp_salvar_clique_pendente(
                uuid, uuid, timestamp with time zone, text, text, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_origens(
                uuid, timestamp with time zone, timestamp with time zone, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_dispositivos(
                uuid, timestamp with time zone, timestamp with time zone, boolean, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_referenciadores(
                uuid, timestamp with time zone, timestamp with time zone, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_horarios_cliques(
                uuid, timestamp with time zone, timestamp with time zone, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_primeiro_clique(
                uuid, timestamp with time zone);
            DROP PROCEDURE IF EXISTS public.sp_excluir_links();
            DROP PROCEDURE IF EXISTS public.sp_excluir_link(text);
            DROP PROCEDURE IF EXISTS public.sp_alterar_metadados_link(
                text, text, text, text);
            DROP PROCEDURE IF EXISTS public.sp_alterar_expiracao_link(
                text, timestamp with time zone);
            DROP PROCEDURE IF EXISTS public.sp_alternar_estado_link(text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_links_exportacao(text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_links(
                text, text, text, text,
                timestamp with time zone, timestamp with time zone,
                integer, integer, timestamp with time zone, text, integer);
            DROP PROCEDURE IF EXISTS public.sp_consultar_redirecionamento(
                text, text, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_link_privado(text, text);
            DROP PROCEDURE IF EXISTS public.sp_salvar_link(
                uuid, text, text, text, text, text,
                timestamp with time zone, timestamp with time zone, boolean);
            DROP PROCEDURE IF EXISTS public.sp_excluir_usuario(uuid);
            DROP PROCEDURE IF EXISTS public.sp_salvar_usuario(
                uuid, text, text, text, integer, timestamp with time zone, boolean);
            DROP PROCEDURE IF EXISTS public.sp_cadastrar_usuario(
                uuid, text, text, text, text, text, text, timestamp with time zone);
            DROP PROCEDURE IF EXISTS public.sp_consultar_selo_usuario(uuid, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_usuario_por_id(uuid, text);
            DROP PROCEDURE IF EXISTS public.sp_consultar_usuario_por_email(text, text);
            DROP PROCEDURE IF EXISTS public.sp_usuario_email_existe(text, boolean);
            DROP PROCEDURE IF EXISTS public.sp_definir_contexto_sessao(text, text, text);
            """);
    }
}

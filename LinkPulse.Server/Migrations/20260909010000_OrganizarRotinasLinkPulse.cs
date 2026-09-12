using LinkPulse.Server.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations;

[DbContext(typeof(LinkPulseDbContext))]
[Migration("20260909010000_OrganizarRotinasLinkPulse")]
public sealed class OrganizarRotinasLinkPulse : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE SCHEMA IF NOT EXISTS linkpulse;
            REVOKE CREATE ON SCHEMA linkpulse FROM PUBLIC;

            ALTER PROCEDURE public.sp_definir_contexto_sessao(text, text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_usuario_email_existe(text, boolean)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_usuario_por_email(text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_usuario_por_id(uuid, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_selo_usuario(uuid, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_cadastrar_usuario(
                uuid, text, text, text, text, text, text, timestamp with time zone)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_salvar_usuario(
                uuid, text, text, text, integer, timestamp with time zone, boolean)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_excluir_usuario(uuid)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_salvar_link(
                uuid, text, text, text, text, text,
                timestamp with time zone, timestamp with time zone, boolean, integer)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_link_privado(text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_redirecionamento(text, text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_links(
                text, text, text, text,
                timestamp with time zone, timestamp with time zone,
                integer, integer, timestamp with time zone, text, integer)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_links_exportacao(text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_alternar_estado_link(text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_alterar_expiracao_link(
                text, timestamp with time zone)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_alterar_metadados_link(text, text, text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_excluir_link(text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_excluir_links()
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_primeiro_clique(
                uuid, timestamp with time zone)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_horarios_cliques(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_referenciadores(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_dispositivos(
                uuid, timestamp with time zone, timestamp with time zone, boolean, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_consultar_origens(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_salvar_clique_pendente(
                uuid, uuid, timestamp with time zone, text, text, text)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_processar_cliques_pendentes(integer, integer)
                SET SCHEMA linkpulse;
            ALTER PROCEDURE public.sp_excluir_analytics_visitantes_expirados(
                timestamp with time zone, integer, integer)
                SET SCHEMA linkpulse;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER PROCEDURE linkpulse.sp_definir_contexto_sessao(text, text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_usuario_email_existe(text, boolean)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_usuario_por_email(text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_usuario_por_id(uuid, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_selo_usuario(uuid, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_cadastrar_usuario(
                uuid, text, text, text, text, text, text, timestamp with time zone)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_salvar_usuario(
                uuid, text, text, text, integer, timestamp with time zone, boolean)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_excluir_usuario(uuid)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_salvar_link(
                uuid, text, text, text, text, text,
                timestamp with time zone, timestamp with time zone, boolean, integer)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_link_privado(text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_redirecionamento(text, text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_links(
                text, text, text, text,
                timestamp with time zone, timestamp with time zone,
                integer, integer, timestamp with time zone, text, integer)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_links_exportacao(text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_alternar_estado_link(text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_alterar_expiracao_link(
                text, timestamp with time zone)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_alterar_metadados_link(text, text, text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_excluir_link(text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_excluir_links()
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_primeiro_clique(
                uuid, timestamp with time zone)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_horarios_cliques(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_referenciadores(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_dispositivos(
                uuid, timestamp with time zone, timestamp with time zone, boolean, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_consultar_origens(
                uuid, timestamp with time zone, timestamp with time zone, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_salvar_clique_pendente(
                uuid, uuid, timestamp with time zone, text, text, text)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_processar_cliques_pendentes(integer, integer)
                SET SCHEMA public;
            ALTER PROCEDURE linkpulse.sp_excluir_analytics_visitantes_expirados(
                timestamp with time zone, integer, integer)
                SET SCHEMA public;

            DROP SCHEMA linkpulse;
            """);
    }
}

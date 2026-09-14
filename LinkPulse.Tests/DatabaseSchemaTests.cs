using LinkPulse.Server.Data;
using LinkPulse.Server.Controllers;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using LinkPulse.Tests.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace LinkPulse.Tests;

public sealed class DatabaseSchemaTests(LinkPulseWebFactory fabrica)
    : IClassFixture<LinkPulseWebFactory>
{
    [Fact(DisplayName = "Modelos e DTOs do domínio devem usar nomes em português")]
    public void CodigoDominio_UsaNomesEmPortugues()
    {
        var assemblyServidor = typeof(LinkPulseDbContext).Assembly;
        Assert.Null(assemblyServidor.GetType("LinkPulse.Server.Models.Account"));
        Assert.Null(assemblyServidor.GetType("LinkPulse.Server.Models.Link"));
        Assert.Null(assemblyServidor.GetType("LinkPulse.Server.Models.Click"));
        Assert.Null(assemblyServidor.GetType("LinkPulse.Server.Models.PendingClick"));

        Assert.NotNull(typeof(Usuario).GetProperty(nameof(Usuario.IdProprietario)));
        Assert.NotNull(typeof(Usuario).GetProperty(nameof(Usuario.HashSenha)));
        Assert.NotNull(typeof(LinkEncurtado).GetProperty(nameof(LinkEncurtado.IdUsuario)));
        Assert.NotNull(typeof(LinkEncurtado).GetProperty(nameof(LinkEncurtado.UrlOriginal)));
        Assert.NotNull(typeof(Clique).GetProperty(nameof(Clique.RegistradoEm)));
        Assert.NotNull(typeof(CliquePendente).GetProperty(nameof(CliquePendente.OrigemAcesso)));
        Assert.Null(typeof(Clique).GetProperty("AgenteUsuario"));
        Assert.Null(typeof(CliquePendente).GetProperty("AgenteUsuario"));
        Assert.NotNull(typeof(CriarLinkDTO).GetProperty(nameof(CriarLinkDTO.UrlOriginal)));
        Assert.NotNull(typeof(ResultadoPaginadoDTO<LinkEncurtadoDTO>)
            .GetProperty(nameof(ResultadoPaginadoDTO<LinkEncurtadoDTO>.Itens)));

        Assert.Null(typeof(Usuario).GetProperty("LinksEncurtados"));
        Assert.Null(typeof(LinkEncurtado).GetProperty("Usuario"));
        Assert.Null(typeof(LinkEncurtado).GetProperty("Cliques"));
        Assert.Null(typeof(Clique).GetProperty("LinkEncurtado"));
        Assert.Null(typeof(CliquePendente).GetProperty("LinkEncurtado"));

        var tiposDTO = assemblyServidor.GetTypes()
            .Where(tipo => tipo.Namespace?.StartsWith(
                "LinkPulse.Server.Dtos",
                StringComparison.Ordinal) == true)
            .ToList();
        Assert.NotEmpty(tiposDTO);
        Assert.All(tiposDTO, tipo =>
            Assert.EndsWith("DTO", tipo.Name.Split('`')[0], StringComparison.Ordinal));

        var metodosController = typeof(LinksController)
            .GetMethods(System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.DeclaredOnly);
        Assert.DoesNotContain(metodosController, metodo => metodo.Name.EndsWith("Async", StringComparison.Ordinal));

        var propriedadesDTO = new[]
        {
            typeof(CriarLinkDTO),
            typeof(LinkEncurtadoDTO),
            typeof(EstatisticasLinkDTO),
            typeof(ResultadoPaginadoDTO<LinkEncurtadoDTO>)
        }.SelectMany(tipo => tipo.GetProperties());
        Assert.All(propriedadesDTO, propriedade =>
            Assert.Empty(propriedade.GetCustomAttributes(
                typeof(System.Text.Json.Serialization.JsonPropertyNameAttribute),
                inherit: false)));
    }

    [Fact(DisplayName = "Migrations devem usar procedures no schema LinkPulse e habilitar RLS")]
    public void Migracoes_UsamTiposNativosEHabilitamRls()
    {
        using var db = new LinkPulseDbContextFactory().CreateDbContext([]);
        var migrador = db.Database.GetService<IMigrator>();
        string script = migrador.GenerateScript();

        Assert.Contains("CREATE TABLE \"Usuarios\"", script);
        Assert.Contains("uuid", script);
        Assert.Contains("timestamp with time zone", script);
        Assert.Contains("ENABLE ROW LEVEL SECURITY", script);
        Assert.Contains("current_setting('linkpulse.escopo', true)", script);
        Assert.Contains("CREATE PROCEDURE public.sp_definir_contexto_sessao", script);
        Assert.Contains("CREATE PROCEDURE public.sp_salvar_link", script);
        Assert.Contains("limite_visitante integer", script);
        Assert.Contains("limite_visitante IS DISTINCT FROM 3", script);
        Assert.Contains("pg_advisory_xact_lock", script);
        Assert.Contains("ERRCODE = 'LP003'", script);
        Assert.Contains("ERRCODE = 'LP004'", script);
        Assert.Contains("REVOKE EXECUTE ON PROCEDURE public.sp_salvar_link", script);
        Assert.Contains("CREATE PROCEDURE public.sp_cadastrar_usuario", script);
        Assert.Contains(
            "CREATE PROCEDURE public.sp_excluir_analytics_visitantes_expirados",
            script);
        Assert.Contains("CREATE PROCEDURE public.sp_consultar_usuario_por_email", script);
        Assert.Contains("CREATE PROCEDURE public.sp_consultar_links", script);
        Assert.Contains("CREATE SCHEMA IF NOT EXISTS linkpulse", script);
        Assert.Contains(
            "ALTER PROCEDURE public.sp_definir_contexto_sessao(text, text, text)",
            script);
        Assert.Contains("ALTER TABLE \"Usuarios\" SET SCHEMA linkpulse", script);
        Assert.Contains("ALTER TABLE \"LinksEncurtados\" SET SCHEMA linkpulse", script);
        Assert.Contains("pg_get_functiondef(rotina.oid)", script);
        Assert.Contains("'public.\"', 'linkpulse.\"'", script);
        Assert.DoesNotContain("CREATE FUNCTION public.fn_", script);
        Assert.DoesNotContain("AgenteUsuario", script);
        Assert.DoesNotContain("CREATE TABLE \"Accounts\"", script);
    }

    [Fact(DisplayName = "PostgreSQL deve usar nomes em português, IDs únicos, FKs e RLS")]
    public async Task Banco_UsaNomesEmPortuguesIdsUnicosRelacionamentosERls()
    {
        // O teste de esquema manipula pendências diretamente, sem consumo pelo worker.
        await fabrica.PararProcessadorCliques();
        await using var escopo = fabrica.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<LinkPulseDbContext>();
        Assert.Contains("Npgsql", db.Database.ProviderName);

        Guid idUsuario = Guid.NewGuid();
        Guid idLink = Guid.NewGuid();
        Guid idClique = Guid.NewGuid();
        Guid idCliquePendente = Guid.NewGuid();
        string idProprietario = $"owner-{Guid.NewGuid():N}";
        string email = $"usuario-{Guid.NewGuid():N}@example.com";
        var agora = TimeProvider.System.GetUtcNow();

        db.Usuarios.Add(new Usuario
        {
            Id = idUsuario,
            IdProprietario = idProprietario,
            Email = email,
            EmailNormalizado = email.ToUpperInvariant(),
            HashSenha = "hash-de-teste",
            HashCodigoRecuperacao = "hash-recuperacao-teste",
            SeloSeguranca = Guid.NewGuid().ToString("N"),
            CriadoEm = agora
        });
        db.LinksEncurtados.Add(new LinkEncurtado
        {
            Id = idLink,
            IdUsuario = idUsuario,
            IdProprietario = idProprietario,
            Codigo = $"t{Guid.NewGuid():N}"[..12],
            UrlOriginal = "https://example.com",
            Etiquetas = "",
            CriadoEm = agora
        });
        db.Cliques.Add(new Clique
        {
            Id = idClique,
            IdLink = idLink,
            RegistradoEm = agora,
            TipoDispositivo = "Desktop"
        });
        db.CliquesPendentes.Add(new CliquePendente
        {
            Id = idCliquePendente,
            IdLink = idLink,
            RegistradoEm = agora,
            TipoDispositivo = "Mobile"
        });
        await db.SaveChangesAsync();

        var tabelas = await LerPrimeiraColuna(db, """
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = 'linkpulse';
            """);
        Assert.Contains("Usuarios", tabelas);
        Assert.Contains("LinksEncurtados", tabelas);
        Assert.Contains("Cliques", tabelas);
        Assert.Contains("CliquesPendentes", tabelas);

        var tabelasComRls = await LerPrimeiraColuna(db, """
            SELECT relname
            FROM pg_class
            WHERE relnamespace = 'linkpulse'::regnamespace
              AND relrowsecurity
              AND relforcerowsecurity;
            """);
        Assert.Contains("LinksEncurtados", tabelasComRls);
        Assert.Contains("Cliques", tabelasComRls);
        Assert.Contains("CliquesPendentes", tabelasComRls);

        var tabelasDominioEmPublic = await LerPrimeiraColuna(db, """
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = 'public'
              AND table_name IN ('Usuarios', 'LinksEncurtados', 'Cliques', 'CliquesPendentes');
            """);
        Assert.Empty(tabelasDominioEmPublic);

        var rotinas = await LerPrimeiraColuna(db, """
            SELECT proname || ':' || prokind::text
            FROM pg_proc
            WHERE pronamespace = 'linkpulse'::regnamespace;
            """);
        Assert.Contains("sp_definir_contexto_sessao:p", rotinas);
        Assert.Contains("sp_salvar_link:p", rotinas);
        Assert.Contains("sp_cadastrar_usuario:p", rotinas);
        Assert.Contains("sp_salvar_usuario:p", rotinas);
        Assert.Contains("sp_salvar_clique_pendente:p", rotinas);
        Assert.Contains("sp_processar_cliques_pendentes:p", rotinas);
        Assert.Contains("sp_excluir_analytics_visitantes_expirados:p", rotinas);
        Assert.Contains("sp_consultar_links:p", rotinas);
        Assert.Contains("sp_consultar_cliques_por_dia:p", rotinas);
        Assert.Contains("sp_consultar_usuario_por_email:p", rotinas);
        Assert.Contains("sp_consultar_redirecionamento:p", rotinas);
        Assert.DoesNotContain("sp_consultar_horarios_cliques:p", rotinas);
        Assert.DoesNotContain(rotinas, rotina => rotina.EndsWith(":f", StringComparison.Ordinal));

        var rotinasReferenciandoPublic = await LerPrimeiraColuna(db, """
            SELECT proname
            FROM pg_proc
            WHERE pronamespace = 'linkpulse'::regnamespace
              AND prokind = 'p'
              AND pg_get_functiondef(oid) LIKE '%public."%';
            """);
        Assert.Empty(rotinasReferenciandoPublic);

        Assert.Equal(4, new[] { idUsuario, idLink, idClique, idCliquePendente }.Distinct().Count());
        Assert.Equal(idUsuario,
            (await db.LinksEncurtados.SingleAsync(link => link.Id == idLink)).IdUsuario);

        db.Usuarios.Remove(await db.Usuarios.SingleAsync(usuario => usuario.Id == idUsuario));
        await db.SaveChangesAsync();
    }

    private static async Task<List<string>> LerPrimeiraColuna(
        LinkPulseDbContext db,
        string sql)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var comando = new NpgsqlCommand(sql, (NpgsqlConnection)db.Database.GetDbConnection());
            await using var leitor = await comando.ExecuteReaderAsync();
            var valores = new List<string>();
            while (await leitor.ReadAsync())
                valores.Add(leitor.GetString(0));
            return valores;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}

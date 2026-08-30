using LinkPulse.Server.Data;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace LinkPulse.Tests;

public sealed class DatabaseSchemaTests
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
        Assert.NotNull(typeof(CriarLinkRequest).GetProperty(nameof(CriarLinkRequest.UrlOriginal)));
        Assert.NotNull(typeof(ResultadoPaginado<LinkEncurtadoDto>)
            .GetProperty(nameof(ResultadoPaginado<LinkEncurtadoDto>.Itens)));
    }

    [Fact(DisplayName = "Migrations devem ser próprias para PostgreSQL e habilitar RLS")]
    public void PostgreSqlMigrations_UseNativeTypesAndEnableRls()
    {
        using var db = new LinkPulseDbContextFactory().CreateDbContext([]);
        var migrator = db.Database.GetService<IMigrator>();
        string script = migrator.GenerateScript();

        Assert.Contains("CREATE TABLE \"Usuarios\"", script);
        Assert.Contains("uuid", script);
        Assert.Contains("timestamp with time zone", script);
        Assert.Contains("ENABLE ROW LEVEL SECURITY", script);
        Assert.Contains("current_setting('linkpulse.escopo', true)", script);
        Assert.DoesNotContain("AgenteUsuario", script);
        Assert.DoesNotContain("CREATE TABLE \"Accounts\"", script);
    }

    [Fact(DisplayName = "Banco deve usar nomes em português, IDs únicos e chaves estrangeiras")]
    public async Task Schema_UsesPortugueseNamesAndRelationships()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<LinkPulseDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new LinkPulseDbContext(options);
        await db.Database.EnsureCreatedAsync();

        Guid accountId = Guid.NewGuid();
        Guid linkId = Guid.NewGuid();
        Guid clickId = Guid.NewGuid();
        Guid pendingClickId = Guid.NewGuid();
        string ownerId = $"owner-{Guid.NewGuid():N}";

        db.Usuarios.Add(new Usuario
        {
            Id = accountId,
            IdProprietario = ownerId,
            Email = "usuario-teste@example.com",
            EmailNormalizado = "USUARIO-TESTE@EXAMPLE.COM",
            HashSenha = "hash-de-teste",
            HashCodigoRecuperacao = "hash-recuperacao-teste",
            SeloSeguranca = Guid.NewGuid().ToString("N")
        });
        db.LinksEncurtados.Add(new LinkEncurtado
        {
            Id = linkId,
            IdUsuario = accountId,
            IdProprietario = ownerId,
            Codigo = "teste-db",
            UrlOriginal = "https://example.com"
        });
        db.Cliques.Add(new Clique
        {
            Id = clickId,
            IdLink = linkId,
            TipoDispositivo = "Desktop"
        });
        db.CliquesPendentes.Add(new CliquePendente
        {
            Id = pendingClickId,
            IdLink = linkId,
            TipoDispositivo = "Mobile"
        });
        await db.SaveChangesAsync();

        var tableNames = await ReadFirstColumnAsync(connection,
            "SELECT name FROM sqlite_master WHERE type = 'table';");
        Assert.Contains("Usuarios", tableNames);
        Assert.Contains("LinksEncurtados", tableNames);
        Assert.Contains("Cliques", tableNames);
        Assert.Contains("CliquesPendentes", tableNames);

        var accountColumns = await ReadPragmaColumnAsync(connection, "Usuarios", 1);
        Assert.Contains("Email", accountColumns);
        Assert.Contains("EmailNormalizado", accountColumns);
        Assert.Contains("HashSenha", accountColumns);
        var linkColumns = await ReadPragmaColumnAsync(connection, "LinksEncurtados", 1);
        Assert.Contains("IdUsuario", linkColumns);
        Assert.Contains("IdProprietario", linkColumns);
        Assert.Contains("Codigo", linkColumns);

        await using var foreignKeyCommand = connection.CreateCommand();
        foreignKeyCommand.CommandText = "PRAGMA foreign_key_list('LinksEncurtados');";
        await using var foreignKeyReader = await foreignKeyCommand.ExecuteReaderAsync();
        bool accountForeignKeyFound = false;
        while (await foreignKeyReader.ReadAsync())
        {
            if (foreignKeyReader.GetString(2) == "Usuarios" &&
                foreignKeyReader.GetString(3) == "IdUsuario" &&
                foreignKeyReader.GetString(4) == "Id")
            {
                accountForeignKeyFound = true;
            }
        }

        Assert.True(accountForeignKeyFound);
        Assert.Equal(4, new[] { accountId, linkId, clickId, pendingClickId }.Distinct().Count());
        Assert.Equal(1, await db.Usuarios.CountAsync());
        Assert.Equal(1, await db.LinksEncurtados.CountAsync());
        Assert.Equal(1, await db.Cliques.CountAsync());
        Assert.Equal(1, await db.CliquesPendentes.CountAsync());
        Assert.Equal(accountId, (await db.LinksEncurtados.SingleAsync()).IdUsuario);
    }

    private static async Task<List<string>> ReadFirstColumnAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(0));
        return values;
    }

    private static async Task<List<string>> ReadPragmaColumnAsync(
        SqliteConnection connection,
        string table,
        int columnIndex)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{table}');";
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
            values.Add(reader.GetString(columnIndex));
        return values;
    }
}

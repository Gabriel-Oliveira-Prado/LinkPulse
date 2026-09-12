using LinkPulse.Server.Configuration;
using LinkPulse.Server.Dtos;
using LinkPulse.Server.Interfaces;
using LinkPulse.Server.Models;
using LinkPulse.Server.Security;
using LinkPulse.Server.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace LinkPulse.Tests;

public sealed class GerenciadoresAutenticacaoTests
{
    private static readonly DateTimeOffset Agora =
        new(2026, 9, 12, 12, 0, 0, TimeSpan.Zero);

    [Fact(DisplayName = "Gerenciador deve criar conta com senha e recuperação protegidas")]
    public async Task Cadastrar_ProtegeCredenciais()
    {
        var repositorio = new RepositorioUsuariosMemoria();
        var contexto = CriarContexto(repositorio);

        var resultado = await contexto.Usuarios.Cadastrar(
            new CadastroUsuarioDTO
            {
                Email = " pessoa@example.com ",
                Senha = "senha-segura-123"
            },
            "proprietario-1",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("pessoa@example.com", resultado.Conta.Email);
        Assert.Equal("PESSOA@EXAMPLE.COM", resultado.Conta.EmailNormalizado);
        Assert.NotEqual("senha-segura-123", resultado.Conta.HashSenha);
        Assert.Equal(
            PasswordVerificationResult.Success,
            contexto.Hasher.VerifyHashedPassword(
                resultado.Conta,
                resultado.Conta.HashSenha!,
                "senha-segura-123"));
        Assert.Equal(Agora, resultado.Conta.CriadoEm);
    }

    [Fact(DisplayName = "Gerenciador deve bloquear a conta depois de cinco senhas incorretas")]
    public async Task Entrar_CincoFalhasBloqueiamConta()
    {
        var repositorio = new RepositorioUsuariosMemoria();
        var contexto = CriarContexto(repositorio);
        await contexto.Usuarios.Cadastrar(
            new CadastroUsuarioDTO
            {
                Email = "bloqueio@example.com",
                Senha = "senha-correta-123"
            },
            "proprietario-2",
            CancellationToken.None);

        ResultadoLogin? resultado = null;
        for (int tentativa = 0; tentativa < 5; tentativa++)
        {
            resultado = await contexto.Usuarios.Entrar(
                new LoginDTO
                {
                    Email = "bloqueio@example.com",
                    Senha = "senha-incorreta"
                },
                vincularLinksVisitante: false,
                CancellationToken.None);
        }

        Assert.Equal(StatusLogin.ContaBloqueada, resultado!.Status);
        Assert.Equal(TimeSpan.FromMinutes(15), resultado.TentarNovamenteEm);
        Assert.Equal(Agora.AddMinutes(15), repositorio.Conta!.BloqueadoAte);
        Assert.Equal(0, repositorio.Conta.TentativasFalhasLogin);
    }

    [Fact(DisplayName = "Alteração de senha deve trocar o hash e o selo de segurança")]
    public async Task AlterarSenha_RotacionaCredenciais()
    {
        var repositorio = new RepositorioUsuariosMemoria();
        var contexto = CriarContexto(repositorio);
        var cadastro = await contexto.Usuarios.Cadastrar(
            new CadastroUsuarioDTO
            {
                Email = "alteracao@example.com",
                Senha = "senha-original-123"
            },
            "proprietario-3",
            CancellationToken.None);
        string seloAnterior = cadastro!.Conta.SeloSeguranca;

        var resultado = await contexto.Usuarios.AlterarSenha(
            cadastro.Conta.Id,
            new AlterarSenhaDTO
            {
                SenhaAtual = "senha-original-123",
                NovaSenha = "senha-atualizada-123"
            },
            CancellationToken.None);

        Assert.Equal(StatusOperacaoConta.Sucesso, resultado.Status);
        Assert.NotEqual(seloAnterior, resultado.Conta!.SeloSeguranca);
        Assert.Equal(
            PasswordVerificationResult.Success,
            contexto.Hasher.VerifyHashedPassword(
                resultado.Conta,
                resultado.Conta.HashSenha!,
                "senha-atualizada-123"));
    }

    [Fact(DisplayName = "Código de recuperação deve ser rotacionado depois do uso")]
    public async Task RecuperarComCodigo_RotacionaCodigo()
    {
        var repositorio = new RepositorioUsuariosMemoria();
        var contexto = CriarContexto(repositorio);
        var cadastro = await contexto.Usuarios.Cadastrar(
            new CadastroUsuarioDTO
            {
                Email = "recuperacao@example.com",
                Senha = "senha-original-123"
            },
            "proprietario-4",
            CancellationToken.None);
        var recuperacao = CriarGerenciadorRecuperacao(repositorio, contexto.Hasher);

        var resultado = await recuperacao.RecuperarComCodigo(
            cadastro!.Conta.Email,
            cadastro.CodigoRecuperacao,
            "senha-recuperada-123",
            vincularLinksVisitante: false,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotEqual(cadastro.CodigoRecuperacao, resultado.CodigoRecuperacao);
        Assert.Equal(
            PasswordVerificationResult.Success,
            contexto.Hasher.VerifyHashedPassword(
                resultado.Conta,
                resultado.Conta.HashSenha!,
                "senha-recuperada-123"));

        var segundaTentativa = await recuperacao.RecuperarComCodigo(
            cadastro.Conta.Email,
            cadastro.CodigoRecuperacao,
            "outra-senha-segura-123",
            vincularLinksVisitante: false,
            CancellationToken.None);
        Assert.Null(segundaTentativa);
    }

    private static ContextoTeste CriarContexto(RepositorioUsuariosMemoria repositorio)
    {
        var hasher = new PasswordHasher<Usuario>();
        var relogio = new RelogioFixo(Agora);
        var usuarios = new GerenciadorUsuarios(
            repositorio,
            hasher,
            new VerificadorTempoCredencial(hasher),
            new LinkCache(NullLogger<LinkCache>.Instance, relogio),
            relogio);
        return new ContextoTeste(usuarios, hasher);
    }

    private static GerenciadorRecuperacaoConta CriarGerenciadorRecuperacao(
        IUsuario repositorio,
        IPasswordHasher<Usuario> hasher)
    {
        var configuracao = Options.Create(new ConfiguracaoEmail());
        return new GerenciadorRecuperacaoConta(
            repositorio,
            hasher,
            new VerificadorTempoCredencial(hasher),
            new GerenciadorTokenRedefinicaoSenha(
                new EphemeralDataProtectionProvider(),
                configuracao),
            new EmissorEmailAutenticacao(configuracao),
            NullLogger<GerenciadorRecuperacaoConta>.Instance);
    }

    private sealed record ContextoTeste(
        GerenciadorUsuarios Usuarios,
        IPasswordHasher<Usuario> Hasher);

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }

    private sealed class RepositorioUsuariosMemoria : IUsuario
    {
        public Usuario? Conta { get; private set; }

        public Task<bool> EmailExiste(
            string emailNormalizado,
            CancellationToken cancellationToken) =>
            Task.FromResult(Conta?.EmailNormalizado == emailNormalizado);

        public Task<Usuario?> ConsultarPorEmail(
            string emailNormalizado,
            CancellationToken cancellationToken) =>
            Task.FromResult(
                Conta?.EmailNormalizado == emailNormalizado ? Conta : null);

        public Task<Usuario?> ConsultarPorId(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Conta?.Id == id ? Conta : null);

        public Task<string?> ConsultarSelo(
            Guid id,
            CancellationToken cancellationToken) =>
            Task.FromResult(Conta?.Id == id ? Conta.SeloSeguranca : null);

        public Task Cadastrar(
            Usuario usuario,
            CancellationToken cancellationToken)
        {
            Conta = usuario;
            return Task.CompletedTask;
        }

        public Task Salvar(
            Usuario usuario,
            bool vincularLinksVisitante,
            CancellationToken cancellationToken)
        {
            Conta = usuario;
            return Task.CompletedTask;
        }

        public Task Excluir(Guid id, CancellationToken cancellationToken)
        {
            if (Conta?.Id == id)
                Conta = null;

            return Task.CompletedTask;
        }
    }
}

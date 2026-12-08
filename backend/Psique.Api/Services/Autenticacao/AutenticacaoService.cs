using Psique.Api.Data.Cifra;
using System.Security.Cryptography;
using System.Text;
using Psique.Api.Configuracoes;
using Psique.Api.Data;
using Psique.Api.DTOs.Autenticacao;
using Psique.Api.Models;
using Psique.Api.Services.Comunicacao;
using Psique.Api.Services.Seguranca;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Psique.Api.Services.Autenticacao;

public sealed class AutenticacaoService(
    AppDbContext dbContext,
    IPasswordHasher<Usuario> passwordHasher,
    ITokenService tokenService,
    IEstadoAutenticacao estadoAutenticacao,
    IProtecaoDadosService protecaoDados,
    IEmailTransacionalService emailTransacional,
    IOptions<JwtConfiguracao> jwtConfiguracao,
    IOptions<SegurancaConfiguracao> segurancaConfiguracao,
    IConfirmacaoEmailCadastroService confirmacaoEmail,
    IOptions<ImplantacaoConfiguracao>? implantacaoConfiguracao = null)
    : IAutenticacaoService
{
    private readonly JwtConfiguracao _jwtConfiguracao = jwtConfiguracao.Value;
    private readonly SegurancaConfiguracao _seguranca = segurancaConfiguracao.Value;
    private readonly Usuario _usuarioDummy = new();
    private readonly string _senhaDummyHash =
        passwordHasher.HashPassword(new Usuario(), "senha-dummy-nao-utilizada");

    public async Task<ResultadoAutenticacao> CriarContaAsync(
        CriarContaRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var identificadorCadastro = CriarIdentificador(
            "cadastro-ip",
            ip ?? "sem-ip");
        var cadastrosRecentes = await estadoAutenticacao.ObterTentativasLoginAsync(
            identificadorCadastro,
            cancellationToken);

        if (cadastrosRecentes >= _seguranca.MaximoCadastrosPorHora)
        {
            throw new RegraNegocioException(
                "Limite temporário de criação de contas atingido.",
                StatusCodes.Status429TooManyRequests);
        }

        var email = NormalizarEmail(request.Email);

        // O comprovante vem antes: só quem provou ser dono do e-mail descobre se ele já tem conta.
        // Na ordem inversa, o cadastro viraria um oráculo de e-mails cadastrados.
        await confirmacaoEmail.ConsumirComprovanteAsync(email, request.TokenEmail, cancellationToken);

        if (await dbContext.Usuarios.AnyAsync(
                usuario => usuario.EmailHash == CifraDeColuna.HashEmail(email),
                cancellationToken))
        {
            throw new RegraNegocioException("Já existe uma conta associada a este e-mail.");
        }

        var usuario = await GravarNovaContaAsync(
            email, request.Senha, null, _seguranca.VersaoTermosUso, "Conta profissional criada.", cancellationToken);

        await estadoAutenticacao.RegistrarTentativaLoginAsync(
            identificadorCadastro,
            TimeSpan.FromHours(1),
            cancellationToken);

        return await GerarAutenticacaoAsync(usuario, cancellationToken);
    }

    public async Task<ImplantacaoResponse> ObterImplantacaoAsync(CancellationToken cancellationToken)
    {
        var local = implantacaoConfiguracao?.Value.EhLocal == true;
        return new ImplantacaoResponse(
            local ? ImplantacaoConfiguracao.ModoLocal : ImplantacaoConfiguracao.ModoHospedado,
            local && !await dbContext.Usuarios.AnyAsync(cancellationToken));
    }

    public async Task<ResultadoPrimeiroAcesso> ConfigurarPrimeiroAcessoAsync(
        PrimeiroAcessoRequest request,
        CancellationToken cancellationToken)
    {
        var implantacao = implantacaoConfiguracao?.Value ?? new ImplantacaoConfiguracao();
        var tokenEsperado = Encoding.UTF8.GetBytes(implantacao.TokenInstalacao);
        // Fora do app desktop, ou sem o token que só o Electron conhece, o primeiro acesso não existe.
        if (!implantacao.EhLocal ||
            tokenEsperado.Length < 32 ||
            !CryptographicOperations.FixedTimeEquals(tokenEsperado, Encoding.UTF8.GetBytes(request.TokenInstalacao)))
        {
            throw new RegraNegocioException("Recurso não encontrado.", StatusCodes.Status404NotFound);
        }

        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, "primeiro-acesso", cancellationToken);
        if (await dbContext.Usuarios.AnyAsync(cancellationToken))
        {
            throw new RegraNegocioException("Este computador já tem um consultório configurado. Entre com seu e-mail e senha.", StatusCodes.Status409Conflict);
        }

        await using var transacao = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var codigoRecuperacao = GerarCodigoRecuperacao();
        var usuario = await GravarNovaContaAsync(
            NormalizarEmail(request.Email),
            request.Senha,
            protecaoDados.HashToken(NormalizarCodigoRecuperacao(codigoRecuperacao)),
            null,
            "Consultório configurado no primeiro acesso do app desktop.",
            cancellationToken);

        var autenticacao = await GerarAutenticacaoAsync(usuario, cancellationToken);
        if (transacao is not null)
            await transacao.CommitAsync(cancellationToken);
        return new ResultadoPrimeiroAcesso(autenticacao, codigoRecuperacao);
    }

    public async Task<string> RecuperarAcessoLocalAsync(
        RecuperarAcessoLocalRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var implantacao = implantacaoConfiguracao?.Value ?? new ImplantacaoConfiguracao();
        if (!implantacao.EhLocal)
        {
            throw new RegraNegocioException("Recurso não encontrado.", StatusCodes.Status404NotFound);
        }

        await using var trava = await Shared.Concorrencia.TravaOperacao.AdquirirAsync(
            dbContext, "recuperacao-local", cancellationToken);
        var email = NormalizarEmail(request.Email);
        string[] identificadores =
        [
            CriarIdentificador("recuperacao-local-email", email),
            CriarIdentificador("recuperacao-local-ip", ip ?? "sem-ip")
        ];
        var tentativas = await Task.WhenAll(identificadores.Select(identificador =>
            estadoAutenticacao.ObterTentativasLoginAsync(identificador, cancellationToken)));
        if (tentativas.Any(valor => valor >= _seguranca.MaximoTentativasLogin))
        {
            throw new RegraNegocioException("Muitas tentativas. Aguarde alguns minutos.", StatusCodes.Status429TooManyRequests);
        }

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(item => item.EmailHash == CifraDeColuna.HashEmail(email), cancellationToken);
        var hashInformado = Encoding.UTF8.GetBytes(protecaoDados.HashToken(NormalizarCodigoRecuperacao(request.CodigoRecuperacao)));
        var hashGuardado = Encoding.UTF8.GetBytes(usuario?.CodigoRecuperacaoHash ?? new string('0', hashInformado.Length));
        if (usuario?.CodigoRecuperacaoHash is null ||
            !CryptographicOperations.FixedTimeEquals(hashInformado, hashGuardado) ||
            usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
        {
            await RegistrarFalhaLoginAsync(identificadores, cancellationToken);
            throw new RegraNegocioException("E-mail ou código de recuperação inválidos.");
        }

        // O código é de uso único: a senha muda, as sessões abertas caem e um novo código é entregue.
        var novoCodigo = GerarCodigoRecuperacao();
        usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.NovaSenha);
        usuario.CodigoRecuperacaoHash = protecaoDados.HashToken(NormalizarCodigoRecuperacao(novoCodigo));
        usuario.VersaoAutenticacao++;
        usuario.AtualizadoEm = DateTimeOffset.UtcNow;
        // Limpe o contador antes de gravar. A versão persistida invalida JWTs e refresh tokens
        // anteriores no mesmo commit que troca o código, inclusive quando o Redis está indisponível.
        await Task.WhenAll(identificadores.Select(identificador =>
            estadoAutenticacao.LimparTentativasLoginAsync(identificador, cancellationToken)));
        dbContext.LogsAuditoria.Add(CriarLog(
            usuario,
            "RecuperacaoAcessoLocal",
            "Senha redefinida com o código de recuperação; sessões anteriores revogadas e novo código emitido."));
        await dbContext.SaveChangesAsync(cancellationToken);
        return novoCodigo;
    }

    private async Task<Usuario> GravarNovaContaAsync(
        string email,
        string senha,
        string? codigoRecuperacaoHash,
        string? versaoTermosAceitos,
        string descricaoAuditoria,
        CancellationToken cancellationToken)
    {
        var contaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var conta = new ContaPsicologo
        {
            Id = contaId,
            Status = StatusContaPsicologo.Ativa
        };

        var usuario = new Usuario
        {
            Id = usuarioId,
            ContaPsicologoId = contaId,
            Email = email,
            Perfil = PerfilUsuario.Psicologo,
            Status = StatusUsuario.Ativo,
            TermosAceitosEm = versaoTermosAceitos is null ? null : DateTimeOffset.UtcNow,
            VersaoTermosAceitos = versaoTermosAceitos,
            CodigoRecuperacaoHash = codigoRecuperacaoHash
        };
        usuario.SenhaHash = passwordHasher.HashPassword(usuario, senha);

        var configuracaoAtendimento = new ConfiguracaoAtendimento
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId
        };

        var configuracaoSeguranca = new ConfiguracaoSegurancaConta
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId,
            MaximoTentativasInvalidas = _seguranca.MaximoTentativasLogin
        };

        var auditoria = new LogAuditoria
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId,
            UsuarioId = usuarioId,
            TipoAcao = "CriacaoConta",
            Entidade = nameof(ContaPsicologo),
            EntidadeId = contaId,
            Descricao = descricaoAuditoria
        };

        await using var transacao = dbContext.Database.IsRelational() && dbContext.Database.CurrentTransaction is null
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        dbContext.ContasPsicologo.Add(conta);
        dbContext.Usuarios.Add(usuario);
        dbContext.ConfiguracoesAtendimento.Add(configuracaoAtendimento);
        dbContext.ConfiguracoesSegurancaConta.Add(configuracaoSeguranca);
        dbContext.LogsAuditoria.Add(auditoria);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transacao is not null)
        {
            await transacao.CommitAsync(cancellationToken);
        }

        return usuario;
    }

    /// <summary>20 caracteres sem ambiguidade (sem 0/O, 1/I/L), em grupos de 4: cerca de 100 bits.</summary>
    private static string GerarCodigoRecuperacao()
    {
        const string alfabeto = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        var caracteres = Enumerable.Range(0, 20).Select(_ => alfabeto[RandomNumberGenerator.GetInt32(alfabeto.Length)]).ToArray();
        return string.Join('-', caracteres.Chunk(4).Select(grupo => new string(grupo)));
    }

    private static string NormalizarCodigoRecuperacao(string codigo) =>
        new(codigo.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public async Task<ResultadoAutenticacao> LoginAsync(
        LoginRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var email = NormalizarEmail(request.Email);
        var identificadores = CriarIdentificadoresLogin(email, ip);
        var tentativas = await Task.WhenAll(
            identificadores.Select(identificador =>
                estadoAutenticacao.ObterTentativasLoginAsync(
                    identificador,
                    cancellationToken)));

        if (tentativas.Any(valor => valor >= _seguranca.MaximoTentativasLogin))
        {
            throw new RegraNegocioException(
                "Muitas tentativas de acesso. Aguarde alguns minutos.",
                StatusCodes.Status429TooManyRequests);
        }

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(item => item.EmailHash == CifraDeColuna.HashEmail(email), cancellationToken);

        if (usuario is null)
        {
            _ = passwordHasher.VerifyHashedPassword(
                _usuarioDummy,
                _senhaDummyHash,
                request.Senha);
            await RegistrarFalhaLoginAsync(identificadores, cancellationToken);
            throw CredenciaisInvalidas();
        }

        var resultadoSenha = passwordHasher.VerifyHashedPassword(
            usuario,
            usuario.SenhaHash,
            request.Senha);

        if (resultadoSenha == PasswordVerificationResult.Failed)
        {
            await RegistrarFalhaLoginAsync(identificadores, cancellationToken);
            throw CredenciaisInvalidas();
        }

        if (usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
        {
            throw new RegraNegocioException(
                "O acesso a esta conta não está disponível.",
                StatusCodes.Status403Forbidden);
        }

        if (resultadoSenha == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.Senha);
        }

        await Task.WhenAll(
            identificadores.Select(identificador =>
                estadoAutenticacao.LimparTentativasLoginAsync(
                    identificador,
                    cancellationToken)));

        usuario.UltimoAcessoEm = DateTimeOffset.UtcNow;
        dbContext.LogsAuditoria.Add(CriarLog(
            usuario,
            "Login",
            "Acesso autenticado."));
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GerarAutenticacaoAsync(usuario, cancellationToken);
    }

    public async Task SolicitarRecuperacaoSenhaAsync(
        SolicitarRecuperacaoSenhaRequest request,
        string? ip,
        CancellationToken cancellationToken)
    {
        var email = NormalizarEmail(request.Email);
        var identificadores = new[]
        {
            CriarIdentificador("recuperacao-email", email),
            CriarIdentificador("recuperacao-ip", ip ?? "sem-ip")
        };
        var solicitacoes = await Task.WhenAll(
            identificadores.Select(identificador =>
                estadoAutenticacao.ObterTentativasLoginAsync(
                    identificador,
                    cancellationToken)));

        if (solicitacoes.Any(
                valor => valor >= _seguranca.MaximoSolicitacoesRecuperacao))
        {
            return;
        }

        await Task.WhenAll(
            identificadores.Select(identificador =>
                estadoAutenticacao.RegistrarTentativaLoginAsync(
                    identificador,
                    TimeSpan.FromMinutes(_seguranca.DuracaoBloqueioLoginMinutos),
                    cancellationToken)));

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(item => item.EmailHash == CifraDeColuna.HashEmail(email), cancellationToken);

        if (usuario is null ||
            usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
        {
            return;
        }

        var token = protecaoDados.GerarTokenSeguro();
        var tokenHash = protecaoDados.HashToken(token);
        var expiracao = TimeSpan.FromMinutes(
            _seguranca.DuracaoTokenRecuperacaoMinutos);

        await estadoAutenticacao.ArmazenarTokenRecuperacaoAsync(
            tokenHash,
            usuario.Id,
            expiracao,
            cancellationToken);

        var enviado = await emailTransacional.EnviarRecuperacaoSenhaAsync(
            usuario.Email,
            usuario.NomeCompleto,
            token,
            cancellationToken);

        if (!enviado)
        {
            await estadoAutenticacao.RemoverTokenRecuperacaoAsync(
                tokenHash,
                cancellationToken);
            return;
        }

        dbContext.LogsAuditoria.Add(CriarLog(
            usuario,
            "SolicitacaoRecuperacaoSenha",
            "Recuperação de senha solicitada."));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RedefinirSenhaAsync(
        RedefinirSenhaRequest request,
        CancellationToken cancellationToken)
    {
        var tokenHash = protecaoDados.HashToken(request.Token);
        var usuarioId = await estadoAutenticacao.ConsumirTokenRecuperacaoAsync(
            tokenHash,
            cancellationToken);

        if (usuarioId is null)
        {
            throw TokenRecuperacaoInvalido();
        }

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(item => item.Id == usuarioId, cancellationToken);

        if (usuario is null ||
            usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
        {
            throw TokenRecuperacaoInvalido();
        }

        usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.NovaSenha);
        usuario.VersaoAutenticacao++;
        usuario.AtualizadoEm = DateTimeOffset.UtcNow;
        await estadoAutenticacao.RevogarRefreshTokensUsuarioAsync(
            usuario.Id,
            cancellationToken);

        dbContext.LogsAuditoria.Add(CriarLog(
            usuario,
            "RedefinicaoSenha",
            "Senha redefinida e sessões anteriores revogadas."));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResultadoAutenticacao> AlterarSenhaAsync(
        Guid usuarioId,
        Guid contaId,
        AlterarSenhaRequest request,
        CancellationToken cancellationToken)
    {
        await using var trava = implantacaoConfiguracao?.Value.EhLocal == true
            ? await Shared.Concorrencia.TravaOperacao.AdquirirAsync(dbContext, "recuperacao-local", cancellationToken)
            : null;
        var identificador = CriarIdentificador("alterar-senha", usuarioId.ToString());
        var tentativas = await estadoAutenticacao.ObterTentativasLoginAsync(
            identificador,
            cancellationToken);

        if (tentativas >= _seguranca.MaximoTentativasLogin)
        {
            throw new RegraNegocioException(
                "Muitas tentativas. Aguarde alguns minutos.",
                StatusCodes.Status429TooManyRequests);
        }

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(
                item => item.Id == usuarioId && item.ContaPsicologoId == contaId,
                cancellationToken);

        if (usuario is null ||
            usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa)
        {
            throw SessaoInvalida();
        }

        var resultadoSenha = passwordHasher.VerifyHashedPassword(
            usuario,
            usuario.SenhaHash,
            request.SenhaAtual);

        if (resultadoSenha == PasswordVerificationResult.Failed)
        {
            await estadoAutenticacao.RegistrarTentativaLoginAsync(
                identificador,
                TimeSpan.FromMinutes(_seguranca.DuracaoBloqueioLoginMinutos),
                cancellationToken);
            // 400 e não 401: a sessão continua válida, só o dado informado está errado.
            throw new RegraNegocioException("A senha atual está incorreta.");
        }

        if (string.Equals(request.NovaSenha, request.SenhaAtual, StringComparison.Ordinal))
        {
            throw new RegraNegocioException("A nova senha deve ser diferente da senha atual.");
        }

        await estadoAutenticacao.LimparTentativasLoginAsync(identificador, cancellationToken);

        usuario.SenhaHash = passwordHasher.HashPassword(usuario, request.NovaSenha);
        usuario.VersaoAutenticacao++;
        usuario.AtualizadoEm = DateTimeOffset.UtcNow;
        await estadoAutenticacao.RevogarRefreshTokensUsuarioAsync(
            usuario.Id,
            cancellationToken);

        dbContext.LogsAuditoria.Add(CriarLog(
            usuario,
            "AlteracaoSenha",
            "Senha alterada pelo próprio usuário; as demais sessões foram revogadas."));
        await dbContext.SaveChangesAsync(cancellationToken);

        // Quem trocou a senha continua conectado: recebe uma sessão nova na versão atual.
        return await GerarAutenticacaoAsync(usuario, cancellationToken);
    }

    public async Task<ResultadoAutenticacao> RenovarTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = protecaoDados.HashToken(refreshToken);
        var estado = await estadoAutenticacao.ConsumirRefreshTokenAsync(
            tokenHash,
            cancellationToken);

        if (estado is null)
        {
            throw SessaoInvalida();
        }

        var usuario = await dbContext.Usuarios
            .Include(item => item.ContaPsicologo)
            .SingleOrDefaultAsync(
                item => item.Id == estado.UsuarioId &&
                        item.ContaPsicologoId == estado.ContaPsicologoId,
                cancellationToken);

        if (usuario is null ||
            usuario.Status != StatusUsuario.Ativo ||
            usuario.ContaPsicologo.Status != StatusContaPsicologo.Ativa ||
            usuario.VersaoAutenticacao != estado.VersaoAutenticacao)
        {
            throw SessaoInvalida();
        }

        return await GerarAutenticacaoAsync(usuario, cancellationToken);
    }

    public async Task EncerrarSessaoAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = protecaoDados.HashToken(refreshToken);
        _ = await estadoAutenticacao.ConsumirRefreshTokenAsync(
            tokenHash,
            cancellationToken);
    }

    private async Task<ResultadoAutenticacao> GerarAutenticacaoAsync(
        Usuario usuario,
        CancellationToken cancellationToken)
    {
        if (usuario.PerfilAcessoId is { } perfilAcessoId && usuario.PerfilAcesso is null)
        {
            usuario.PerfilAcesso = await dbContext.PerfisAcesso.AsNoTracking()
                .SingleOrDefaultAsync(perfil => perfil.Id == perfilAcessoId && perfil.ContaPsicologoId == usuario.ContaPsicologoId, cancellationToken);
        }

        var accessToken = tokenService.GerarAccessToken(usuario);
        var refreshToken = protecaoDados.GerarTokenSeguro();
        var refreshTokenHash = protecaoDados.HashToken(refreshToken);
        var expiracaoRefresh = TimeSpan.FromDays(
            _jwtConfiguracao.DuracaoRefreshTokenDias);

        await estadoAutenticacao.ArmazenarRefreshTokenAsync(
            refreshTokenHash,
            new EstadoRefreshToken(usuario.Id, usuario.ContaPsicologoId, usuario.VersaoAutenticacao),
            expiracaoRefresh,
            cancellationToken);

        return new ResultadoAutenticacao(
            new AutenticacaoResponse(
                accessToken.Token,
                accessToken.ExpiraEm,
                new UsuarioAutenticadoResponse(
                    usuario.Id,
                    usuario.NomeCompleto,
                    usuario.Email,
                    usuario.Perfil.ToString(),
                    PermissoesEfetivas.Para(usuario).Select(permissao => permissao.ToString()).Order().ToArray(),
                    usuario.PerfilAcesso?.Nome)),
            refreshToken,
            DateTimeOffset.UtcNow.Add(expiracaoRefresh));
    }

    private async Task RegistrarFalhaLoginAsync(
        IEnumerable<string> identificadores,
        CancellationToken cancellationToken)
    {
        var expiracao = TimeSpan.FromMinutes(
            _seguranca.DuracaoBloqueioLoginMinutos);
        await Task.WhenAll(
            identificadores.Select(identificador =>
                estadoAutenticacao.RegistrarTentativaLoginAsync(
                    identificador,
                    expiracao,
                    cancellationToken)));
    }

    private static LogAuditoria CriarLog(
        Usuario usuario,
        string tipoAcao,
        string descricao) =>
        new()
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = usuario.ContaPsicologoId,
            UsuarioId = usuario.Id,
            TipoAcao = tipoAcao,
            Entidade = nameof(Usuario),
            EntidadeId = usuario.Id,
            Descricao = descricao
        };

    private static RegraNegocioException CredenciaisInvalidas() =>
        new("E-mail ou senha inválidos.", StatusCodes.Status401Unauthorized);

    private static RegraNegocioException TokenRecuperacaoInvalido() =>
        new("O link de recuperação é inválido ou expirou.");

    private static RegraNegocioException SessaoInvalida() =>
        new("Sessão inválida ou expirada.", StatusCodes.Status401Unauthorized);

    private static string NormalizarEmail(string email) =>
        email.Trim().ToLowerInvariant();

    private static string[] CriarIdentificadoresLogin(string email, string? ip) =>
    [
        CriarIdentificador("login-email", email),
        CriarIdentificador("login-ip", ip ?? "sem-ip")
    ];

    private static string CriarIdentificador(string finalidade, string valor)
    {
        return Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes($"{finalidade}|{valor}")));
    }
}

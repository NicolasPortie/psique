using Microsoft.EntityFrameworkCore;
using Psique.Api.Data;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Models;
using Psique.Api.Services.Seguranca;
using Psique.Api.Services.WhatsApp;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;

namespace Psique.Api.Tests;

public sealed class PrivacidadeConversasTests
{
    [Fact]
    public async Task CaixaReservada_IndependeDeDestinoEConclusaoAdministrativaEMantemHistorico()
    {
        await using var db = CriarDb();
        var (psicologo, conversa) = await Semear(db);
        var recepcao = new Usuario { Id = Guid.NewGuid(), ContaPsicologoId = psicologo.ContaPsicologoId, Perfil = PerfilUsuario.Recepcionista, Email = "recepcao@exemplo.com" };
        db.Add(recepcao);
        db.Add(new ConfiguracaoAssistente { Id = Guid.NewGuid(), ContaPsicologoId = psicologo.ContaPsicologoId, RecepcaoHumanaAtiva = true, EquipeRecepcaoIds = recepcao.Id.ToString() });
        await db.SaveChangesAsync();
        var service = CriarService(db);
        await service.EncaminharAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, DestinoAtendimento.Psicologo, null, null, default);
        await service.EncaminharAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, DestinoAtendimento.Recepcao, null, null, default);
        await service.AssumirAtendimentoHumanoAsync(recepcao.Id, recepcao.ContaPsicologoId, conversa.Id, new(), null, null, default);
        var item = Assert.Single((await service.ListarReservadasAsync(psicologo.Id, psicologo.ContaPsicologoId, 1, 20, default)).Itens);
        Assert.NotNull(item.PendenciaReservadaEm); Assert.Null(item.PreviaUltimaMensagem);
        Assert.Null((await service.ObterAsync(recepcao.Id, recepcao.ContaPsicologoId, conversa.Id, default)).PendenciaReservadaEm);
        await service.AlterarStatusAsync(recepcao.Id, recepcao.ContaPsicologoId, conversa.Id, StatusConversaWhatsApp.Finalizada, null, null, default);
        var detalhe = await service.ObterReservadaAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, null, null, default);
        Assert.NotNull(detalhe.PendenciaReservadaEm);
        Assert.Equal(409, (await Assert.ThrowsAsync<RegraNegocioException>(() => service.ConcluirReservadaAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, new() { PendenciaReservadaEm = detalhe.PendenciaReservadaEm!.Value.AddSeconds(-1) }, null, null, default))).StatusCode);
        await service.ConcluirReservadaAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, new() { PendenciaReservadaEm = detalhe.PendenciaReservadaEm }, null, null, default);
        Assert.Null(Assert.Single((await service.ListarReservadasAsync(psicologo.Id, psicologo.ContaPsicologoId, 1, 20, default)).Itens).PendenciaReservadaEm);
        Assert.Contains((await service.ObterReservadaAsync(psicologo.Id, psicologo.ContaPsicologoId, conversa.Id, null, null, default)).Mensagens, m => m.Conteudo == "relato íntimo");
        Assert.Equal(403, (await Assert.ThrowsAsync<RegraNegocioException>(() => service.ListarReservadasAsync(recepcao.Id, recepcao.ContaPsicologoId, 1, 20, default))).StatusCode);
        var (outraConta, _) = await Semear(db);
        Assert.DoesNotContain((await service.ListarReservadasAsync(outraConta.Id, outraConta.ContaPsicologoId, 1, 20, default)).Itens, c => c.Id == conversa.Id);
    }
    [Theory]
    [InlineData("encaminhar")]
    [InlineData("devolver")]
    [InlineData("finalizar")]
    [InlineData("bloquear")]
    public async Task OutroResponsavel_NaoPodeEncerrarOuTransferirAtendimento(string acao)
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db);
        conversa.ResponsavelUsuarioId = Guid.NewGuid();
        conversa.Status = StatusConversaWhatsApp.AtendimentoHumano;
        await db.SaveChangesAsync();
        var service = CriarService(db);
        var erro = await Assert.ThrowsAsync<RegraNegocioException>(() => acao switch
        {
            "encaminhar" => service.EncaminharAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, DestinoAtendimento.Psicologo, null, null, default),
            "devolver" => service.DevolverAoAssistenteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, null, null, default),
            _ => service.AlterarStatusAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, acao == "finalizar" ? StatusConversaWhatsApp.Finalizada : StatusConversaWhatsApp.Bloqueada, null, null, default)
        });
        Assert.Equal(409, erro.StatusCode);
        Assert.Equal(StatusConversaWhatsApp.AtendimentoHumano, conversa.Status);
    }
    [Theory]
    [InlineData(PerfilUsuario.Recepcionista)]
    [InlineData(PerfilUsuario.Administrador)]
    [InlineData(PerfilUsuario.Psicologo)]
    public async Task ProjecaoAdministrativa_NuncaRetornaOriginaisNemPrevia(PerfilUsuario perfil)
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db, perfil);
        var service = CriarService(db);
        var detalhe = await service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, default);
        Assert.Empty(detalhe.Mensagens);
        Assert.Null(detalhe.NomeContato);
        Assert.Null(detalhe.MotivoAtendimentoHumano);
        var lista = await service.ListarAsync(usuario.Id, usuario.ContaPsicologoId, new(), default);
        Assert.Null(Assert.Single(lista.Itens).PreviaUltimaMensagem);
    }

    [Theory]
    [InlineData(PerfilUsuario.Recepcionista)]
    [InlineData(PerfilUsuario.Administrador)]
    public async Task SaidaLivre_ExclusivaDoPsicologo(PerfilUsuario perfil)
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db, perfil);
        var erro = await Assert.ThrowsAsync<RegraNegocioException>(() => CriarService(db).EnviarMensagemAdministrativaAsync(
            usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { Conteudo = "relato íntimo" }, null, null, default));
        Assert.Equal(403, erro.StatusCode);
    }

    [Fact]
    public async Task LeituraReservada_EhAuditadaENaoAceitaAdministradorNemOutraConta()
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db);
        var service = CriarService(db);
        var detalhe = await service.ObterReservadaAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, null, null, default);
        Assert.Contains(detalhe.Mensagens, m => m.Conteudo == "relato íntimo");
        Assert.Contains(await db.LogsAuditoria.ToArrayAsync(), l => l.TipoAcao == "LeituraMensagensReservadas" && l.DadosDepoisJson == null);
        var (outro, _) = await Semear(db);
        var erro = await Assert.ThrowsAsync<RegraNegocioException>(() => service.ObterReservadaAsync(outro.Id, outro.ContaPsicologoId, conversa.Id, null, null, default));
        Assert.Equal(404, erro.StatusCode);
        usuario.Perfil = PerfilUsuario.Administrador;
        await db.SaveChangesAsync();
        Assert.Equal(403, (await Assert.ThrowsAsync<RegraNegocioException>(() => service.ObterReservadaAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, null, null, default))).StatusCode);
    }

    [Fact]
    public async Task Vinculo_ExigeEvidenciaENaoExpiraEmAtividadeValida()
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db);
        var paciente = new Paciente { Id = Guid.NewGuid(), ContaPsicologoId = usuario.ContaPsicologoId, NomeCompleto = "Paciente" };
        db.Add(paciente); await db.SaveChangesAsync();
        var service = CriarService(db);
        await Assert.ThrowsAsync<RegraNegocioException>(() => service.VincularPacienteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { PacienteId = paciente.Id }, null, null, default));
        var vinculo = await service.VincularPacienteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { PacienteId = paciente.Id, Metodo = "Verificação presencial", Evidencia = "Documento conferido" }, null, null, default);
        Assert.Equal(paciente.Id, vinculo.PacienteId);
        paciente.Telefone = "telefone-alterado";
        await db.SaveChangesAsync();
        Assert.Null((await service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, default)).PacienteId);
        await service.VincularPacienteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { PacienteId = paciente.Id, Metodo = "Presencial", Evidencia = "Contato reconferido" }, null, null, default);
        conversa.IdentidadeUltimaAtividadeEm = DateTimeOffset.UtcNow.AddMinutes(-31);
        await db.SaveChangesAsync();
        Assert.Null((await service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, default)).PacienteId);
    }

    [Fact]
    public async Task Assuncao_PreservaReciboEBloqueiaMenusSemPermitirOutroResponsavel()
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db);
        var service = CriarService(db);
        await service.EncaminharAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, DestinoAtendimento.Psicologo, null, null, default);
        var menu = new MensagemWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = usuario.ContaPsicologoId, ConversaWhatsAppId = conversa.Id, FinalidadeSaida = FinalidadeSaidaWhatsApp.Menu, Direcao = DirecaoMensagem.Saida };
        var recibo = new MensagemWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = usuario.ContaPsicologoId, ConversaWhatsAppId = conversa.Id, FinalidadeSaida = FinalidadeSaidaWhatsApp.Recibo, Direcao = DirecaoMensagem.Saida };
        db.AddRange(menu, recibo); await db.SaveChangesAsync();
        await service.AssumirAtendimentoHumanoAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new(), null, null, default);
        Assert.True(menu.EnvioBloqueado); Assert.False(recibo.EnvioBloqueado);
        Assert.Equal(usuario.Id, Assert.Single(await service.ListarSolicitacoesAsync(usuario.Id, usuario.ContaPsicologoId, DestinoAtendimento.Psicologo, default)).ResponsavelUsuarioId);
        var segundo = new Usuario { Id = Guid.NewGuid(), ContaPsicologoId = usuario.ContaPsicologoId, Perfil = PerfilUsuario.Psicologo, Email = "segundo@exemplo.com" };
        db.Add(segundo); await db.SaveChangesAsync();
        Assert.Equal(409, (await Assert.ThrowsAsync<RegraNegocioException>(() => service.AssumirAtendimentoHumanoAsync(segundo.Id, usuario.ContaPsicologoId, conversa.Id, new(), null, null, default))).StatusCode);
    }

    [Fact]
    public async Task Recepcao_NaoAbreNemAlteraFilaReservadaMesmoComUrlDireta()
    {
        await using var db = CriarDb();
        var (usuario, conversa) = await Semear(db, PerfilUsuario.Recepcionista);
        conversa.Destino = DestinoAtendimento.Psicologo;
        await db.SaveChangesAsync();
        var service = CriarService(db);
        Assert.Empty((await service.ListarAsync(usuario.Id, usuario.ContaPsicologoId, new(), default)).Itens);
        Assert.Equal(403, (await Assert.ThrowsAsync<RegraNegocioException>(() => service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, default))).StatusCode);
        await Assert.ThrowsAsync<RegraNegocioException>(() => service.AssumirAtendimentoHumanoAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new(), null, null, default));
        await Assert.ThrowsAsync<RegraNegocioException>(() => service.AlterarStatusAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, StatusConversaWhatsApp.Finalizada, null, null, default));
    }

    [Fact]
    public async Task Configuracao_DefaultsNaoCriamCadastroENaoPermitemIaSemServidor()
    {
        await using var db = CriarDb();
        var (usuario, _) = await Semear(db);
        var service = new ConfiguracaoAssistenteService(db, new AutorizacaoContaService(db), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), new AuditoriaService(db, new Protecao()));
        var padrao = await service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, default);
        Assert.True(padrao.AutoatendimentoAtivo); Assert.False(padrao.IaDisponivel);
        Assert.Empty(db.ConfiguracoesAssistente);
        Assert.Contains("assistente virtual", padrao.PreviaMensagemInicial);
        await Assert.ThrowsAsync<RegraNegocioException>(() => service.SalvarAsync(usuario.Id, usuario.ContaPsicologoId, new() { IaInterpretacaoAtiva = true }, default));
        await service.SalvarAsync(usuario.Id, usuario.ContaPsicologoId, new() { AutoatendimentoAtivo = false }, default);
        Assert.False((await service.ObterAsync(usuario.Id, usuario.ContaPsicologoId, default)).AutoatendimentoAtivo);
        await service.SalvarAsync(usuario.Id, usuario.ContaPsicologoId, new(), default);
        Assert.Equal(2, await db.MensagensWhatsApp.CountAsync());
    }

    internal static AppDbContext CriarDb() => new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    internal static ConversasWhatsAppService CriarService(AppDbContext db) => new(db, new AutorizacaoContaService(db), new AuditoriaService(db, new Protecao()), new Protecao());
    internal static async Task<(Usuario, ConversaWhatsApp)> Semear(AppDbContext db, PerfilUsuario perfil = PerfilUsuario.Psicologo)
    {
        var conta = new ContaPsicologo { Id = Guid.NewGuid(), NomeConta = "Consultório" };
        var usuario = new Usuario { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id, Perfil = perfil, NomeCompleto = "Pessoa", Email = Guid.NewGuid()+"@exemplo.com" };
        var integracao = new IntegracaoWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id };
        var conversa = new ConversaWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id, IntegracaoWhatsAppId = integracao.Id, Telefone = "5511999999999", NomeContato = "história íntima", MotivoAtendimentoHumano = "relato privado" };
        db.AddRange(conta, usuario, integracao, conversa);
        if (perfil != PerfilUsuario.Psicologo)
        {
            conversa.Destino = DestinoAtendimento.Recepcao;
            db.Add(new ConfiguracaoAssistente { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id, RecepcaoHumanaAtiva = true, EquipeRecepcaoIds = usuario.Id.ToString() });
        }
        db.Add(new MensagemWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id, ConversaWhatsAppId = conversa.Id, Conteudo = "protegido:relato íntimo", Direcao = DirecaoMensagem.Entrada });
        db.Add(new MensagemWhatsApp { Id = Guid.NewGuid(), ContaPsicologoId = conta.Id, ConversaWhatsAppId = conversa.Id, Conteudo = "protegido:saída privada", Direcao = DirecaoMensagem.Saida });
        await db.SaveChangesAsync();
        return (usuario, conversa);
    }
    internal sealed class Protecao : IProtecaoDadosService
    {
        public string Proteger(string valor) => "protegido:"+valor;
        public string Desproteger(string valor) => valor.StartsWith("protegido:") ? valor[10..] : valor;
        public string HashDeterministico(string valor) => valor;
        public string HashToken(string valor) => valor;
        public string GerarTokenSeguro() => "token";
    }
}

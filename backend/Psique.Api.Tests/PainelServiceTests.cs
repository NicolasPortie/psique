using Psique.Api.Data;
using Psique.Api.Models;
using Psique.Api.Services.Painel;
using Psique.Api.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Psique.Api.Tests;

public sealed class PainelServiceTests
{
    [Fact]
    public async Task Painel_UsaDiaHoraESemanaDoConsultorioMesmoComDatasEmUtc()
    {
        await using var contexto = CriarContexto();
        var contaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var tipoId = Guid.NewGuid();
        contexto.AddRange(
            new ContaPsicologo { Id = contaId },
            new Usuario { Id = usuarioId, ContaPsicologoId = contaId, NomeCompleto = "Ana Silva", Email = "ana@teste.local", SenhaHash = "hash", Perfil = PerfilUsuario.Psicologo },
            new ConfiguracaoAtendimento { Id = Guid.NewGuid(), ContaPsicologoId = contaId, FusoHorario = "America/Rio_Branco" },
            new Paciente { Id = pacienteId, ContaPsicologoId = contaId, NomeCompleto = "Paciente" },
            new TipoAtendimento { Id = tipoId, ContaPsicologoId = contaId, Nome = "Sessão" });
        foreach (var dia in new[] { 30, 31 })
        {
            var inicio = new DateTimeOffset(2026, 10, dia, 23, 30, 0, TimeSpan.FromHours(-5)).ToUniversalTime();
            contexto.Add(new Consulta { Id = Guid.NewGuid(), ContaPsicologoId = contaId, PacienteId = pacienteId, TipoAtendimentoId = tipoId,
                InicioEm = inicio, FimEm = inicio.AddMinutes(50), Status = StatusConsulta.Confirmada });
        }
        await contexto.SaveChangesAsync();
        var relogio = new RelogioFixo(new DateTimeOffset(2026, 10, 31, 2, 0, 0, TimeSpan.Zero));
        var resultado = await new PainelService(contexto, relogio).ObterResumoAsync(usuarioId, contaId, CancellationToken.None);
        Assert.Equal("23:30", Assert.Single(resultado.ConsultasHoje).HorarioInicio);
        var amanha = resultado.VisaoSemana.First();
        Assert.Equal(new DateOnly(2026, 10, 31), amanha.Data);
        Assert.Equal("Amanhã", amanha.Rotulo);
        Assert.Equal(1, amanha.Consultas);
    }

    [Fact]
    public async Task SessoesSemDesfecho_InformaTotalRealAlemDaListaLimitada()
    {
        await using var contexto = CriarContexto();
        var contaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var pacienteId = Guid.NewGuid();
        var tipoId = Guid.NewGuid();
        contexto.AddRange(
            new ContaPsicologo { Id = contaId },
            new Usuario { Id = usuarioId, ContaPsicologoId = contaId, NomeCompleto = "Ana Silva", Email = "ana@teste.local", SenhaHash = "hash", Perfil = PerfilUsuario.Psicologo },
            new ConfiguracaoAtendimento { Id = Guid.NewGuid(), ContaPsicologoId = contaId, FusoHorario = "America/Sao_Paulo" },
            new Paciente { Id = pacienteId, ContaPsicologoId = contaId, NomeCompleto = "Paciente" },
            new TipoAtendimento { Id = tipoId, ContaPsicologoId = contaId, Nome = "Sessão" });
        var agora = new DateTimeOffset(2026, 11, 19, 18, 0, 0, TimeSpan.Zero);
        for (var i = 1; i <= 25; i++)
        {
            var inicio = agora.AddDays(-i);
            contexto.Add(new Consulta { Id = Guid.NewGuid(), ContaPsicologoId = contaId, PacienteId = pacienteId, TipoAtendimentoId = tipoId,
                InicioEm = inicio, FimEm = inicio.AddMinutes(50), Status = StatusConsulta.Confirmada });
        }
        await contexto.SaveChangesAsync();
        var resultado = await new PainelService(contexto, new RelogioFixo(agora)).ObterResumoAsync(usuarioId, contaId, CancellationToken.None);
        Assert.Equal(20, resultado.ConsultasSemDesfecho!.Count);
        Assert.Equal(25, resultado.TotalSemDesfecho);
    }

    [Fact]
    public async Task RespostasNaoEntregues_ViramAlertaSemContarLembreteEncerradoOuAntigo()
    {
        await using var contexto = CriarContexto();
        var contaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var conversaId = Guid.NewGuid();
        var agora = new DateTimeOffset(2026, 11, 19, 18, 0, 0, TimeSpan.Zero);
        contexto.AddRange(
            new ContaPsicologo { Id = contaId },
            new Usuario { Id = usuarioId, ContaPsicologoId = contaId, NomeCompleto = "Ana Silva", Email = "ana@teste.local", SenhaHash = "hash", Perfil = PerfilUsuario.Psicologo });
        MensagemWhatsApp Saida(Action<MensagemWhatsApp> ajustar)
        {
            var mensagem = new MensagemWhatsApp
            {
                Id = Guid.NewGuid(), ContaPsicologoId = contaId, ConversaWhatsAppId = conversaId, Direcao = DirecaoMensagem.Saida,
                Status = StatusMensagemWhatsApp.Falhou, EnvioIniciadoEm = agora.AddHours(-1), CriadoEm = agora.AddHours(-1),
            };
            ajustar(mensagem);
            return mensagem;
        }
        contexto.AddRange(
            Saida(_ => { }),
            Saida(m => m.LembreteId = Guid.NewGuid()),
            Saida(m => m.EnvioIniciadoEm = null),
            Saida(m => m.CriadoEm = agora.AddDays(-2)),
            Saida(m => m.Status = StatusMensagemWhatsApp.Entregue),
            Saida(m => m.ContaPsicologoId = Guid.NewGuid()));
        await contexto.SaveChangesAsync();

        var resultado = await new PainelService(contexto, new RelogioFixo(agora)).ObterResumoAsync(usuarioId, contaId, CancellationToken.None);

        var alerta = resultado.Prioridades.First();
        Assert.Equal("Respostas do WhatsApp não entregues", alerta.Titulo);
        Assert.StartsWith("1 resposta não chegou", alerta.Mensagem);
        Assert.Equal("/configuracoes/whatsapp", alerta.Rota);
    }

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }

    [Fact]
    public async Task ObterResumo_DeveRetornarSomenteDadosDaContaAutenticada()
    {
        await using var contexto = CriarContexto();
        var contaId = Guid.NewGuid();
        var outraContaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        // Relogio fixo: com DateTimeOffset.Now o teste falhava quando o dia em UTC
        // (runner do CI) ja era outro no fuso padrao do consultorio.
        var agora = new DateTimeOffset(2026, 11, 19, 15, 0, 0, TimeSpan.Zero);

        var conta = new ContaPsicologo
        {
            Id = contaId,
            NomeConta = "Consultório Principal",
            Status = StatusContaPsicologo.Ativa
        };
        var outraConta = new ContaPsicologo
        {
            Id = outraContaId,
            NomeConta = "Outra Conta",
            Status = StatusContaPsicologo.Ativa
        };
        var usuario = new Usuario
        {
            Id = usuarioId,
            ContaPsicologoId = contaId,
            NomeCompleto = "Dra. Ana Souza",
            Email = "ana@psique.local",
            SenhaHash = "hash",
            Perfil = PerfilUsuario.Psicologo,
            Status = StatusUsuario.Ativo
        };
        var tipo = new TipoAtendimento
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId,
            Nome = "Psicoterapia",
            DuracaoMinutos = 50,
            ModalidadePadrao = ModalidadeAtendimento.Online
        };
        var paciente = new Paciente
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = contaId,
            NomeCompleto = "Paciente Conta",
            Status = StatusPaciente.Ativo
        };
        var outroPaciente = new Paciente
        {
            Id = Guid.NewGuid(),
            ContaPsicologoId = outraContaId,
            NomeCompleto = "Paciente Outra Conta",
            Status = StatusPaciente.Ativo
        };

        contexto.AddRange(
            conta,
            outraConta,
            usuario,
            tipo,
            paciente,
            outroPaciente,
            new Consulta
            {
                Id = Guid.NewGuid(),
                ContaPsicologoId = contaId,
                PacienteId = paciente.Id,
                TipoAtendimentoId = tipo.Id,
                InicioEm = agora.AddHours(3),
                FimEm = agora.AddHours(4),
                Status = StatusConsulta.Confirmada,
                Modalidade = ModalidadeAtendimento.Online
            },
            new Consulta
            {
                Id = Guid.NewGuid(),
                ContaPsicologoId = outraContaId,
                PacienteId = outroPaciente.Id,
                TipoAtendimentoId = Guid.NewGuid(),
                InicioEm = agora.AddHours(5),
                FimEm = agora.AddHours(6),
                Status = StatusConsulta.Confirmada,
                Modalidade = ModalidadeAtendimento.Presencial
            },
            new Pagamento
            {
                Id = Guid.NewGuid(),
                ContaPsicologoId = contaId,
                PacienteId = paciente.Id,
                Valor = 250,
                Status = StatusPagamento.Pendente
            },
            new Pagamento
            {
                Id = Guid.NewGuid(),
                ContaPsicologoId = outraContaId,
                PacienteId = outroPaciente.Id,
                Valor = 999,
                Status = StatusPagamento.Pendente
            });
        await contexto.SaveChangesAsync();

        var service = new PainelService(contexto, new RelogioFixo(agora));

        var resumo = await service.ObterResumoAsync(
            usuarioId,
            contaId,
            CancellationToken.None);

        Assert.Equal("Ana", resumo.Usuario.PrimeiroNome);
        Assert.Equal(1, resumo.Indicadores.ConsultasHoje);
        Assert.Equal(1, resumo.Indicadores.PacientesAtivos);
        Assert.Equal(250, resumo.Indicadores.PagamentosPendentes);
        Assert.Single(resumo.ConsultasHoje);
        Assert.Equal("Paciente Conta", resumo.ConsultasHoje.Single().Paciente);
        Assert.Contains(
            resumo.Prioridades,
            prioridade => prioridade.Rota == "/pagamentos");
    }

    private static AppDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}

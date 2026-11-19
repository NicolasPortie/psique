using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Psique.Api.Shared.Enums;
namespace Psique.Api.Tests;

public sealed class PrivacidadeConversasMigracaoTests
{
    [SqlServerFact]
    public async Task AssuncaoConcorrente_TemUmResponsavelEPendenciaUnicaAposReencaminhar()
    {
        var banco = new BancoIntegridadeRelacional();
        try
        {
            await banco.InitializeAsync();
            await using var db = banco.CriarContexto();
            var (usuario, conversa) = await PrivacidadeConversasTests.Semear(db);
            var segundo = new Psique.Api.Models.Usuario { Id = Guid.NewGuid(), ContaPsicologoId = usuario.ContaPsicologoId, Email = "segundo@teste.invalid", Perfil = PerfilUsuario.Psicologo };
            db.Add(segundo); await db.SaveChangesAsync();
            var service = PrivacidadeConversasTests.CriarService(db);
            await service.EncaminharAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, DestinoAtendimento.Psicologo, null, null, default);
            await service.EncaminharAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, DestinoAtendimento.Recepcao, null, null, default);
            Assert.Single(await service.ListarSolicitacoesAsync(usuario.Id, usuario.ContaPsicologoId, DestinoAtendimento.Psicologo, default));
            async Task<int> Assumir(Guid id)
            {
                await using var instancia = banco.CriarContexto();
                try
                {
                    await PrivacidadeConversasTests.CriarService(instancia).AssumirAtendimentoHumanoAsync(id, usuario.ContaPsicologoId, conversa.Id, new(), null, null, default);
                    return 200;
                }
                catch (Psique.Api.Shared.Excecoes.RegraNegocioException erro) { return erro.StatusCode; }
            }
            var resultados = await Task.WhenAll(Assumir(usuario.Id), Assumir(segundo.Id));
            Assert.Equal(new[] { 200, 409 }, resultados.Order().ToArray());
        }
        finally { await banco.DisposeAsync(); }
    }

    [SqlServerFact]
    public async Task Migracao_ReservaLegadoBloqueiaSaidasPreservaPendenciaEInvalidaSessao()
    {
        var banco = new BancoIntegridadeRelacional();
        try
        {
            await using var db = banco.CriarContexto();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261101045315_ProtegerTentativasEmailInterrompidas");
            var conta = Guid.NewGuid(); var integracao = Guid.NewGuid(); var conversa = Guid.NewGuid();
            var entrada = Guid.NewGuid(); var saida = Guid.NewGuid(); var iniciada = Guid.NewGuid(); var sessao = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO ContasPsicologo (Id, NomeConta, Status, CriadoEm) VALUES ({conta}, 'Consultório fictício', 'Ativa', SYSDATETIMEOFFSET());
                INSERT INTO IntegracoesWhatsApp (Id, ContaPsicologoId, Nome, Provedor, UrlBaseBridge, TokenCriptografado, TokenHash, NumeroWhatsApp, Status, Ativo, CriadoEm)
                VALUES ({integracao}, {conta}, 'Teste', 'Bridge', 'https://teste.invalid', 'teste', {integracao.ToString()}, '5511999999999', 'Ativa', 1, SYSDATETIMEOFFSET());
                INSERT INTO ConversasWhatsApp (Id, ContaPsicologoId, IntegracaoWhatsAppId, Telefone, Status, AtendimentoHumanoNecessario, CriadoEm)
                VALUES ({conversa}, {conta}, {integracao}, '5511999999999', 'AtendimentoHumano', 0, SYSDATETIMEOFFSET());
                INSERT INTO MensagensWhatsApp (Id, ContaPsicologoId, ConversaWhatsAppId, Direcao, TipoMensagem, Conteudo, Status, CriadoEm)
                VALUES ({entrada}, {conta}, {conversa}, 'Entrada', 'Texto', 'original fictício', 'Recebida', SYSDATETIMEOFFSET()),
                ({saida}, {conta}, {conversa}, 'Saida', 'Texto', 'saída fictícia', 'Pendente', SYSDATETIMEOFFSET()),
                ({iniciada}, {conta}, {conversa}, 'Saida', 'Texto', 'saída incerta', 'Pendente', SYSDATETIMEOFFSET());
                UPDATE MensagensWhatsApp SET EnvioIniciadoEm = SYSDATETIMEOFFSET() WHERE Id = {iniciada};
                INSERT INTO SessoesBot (Id, ContaPsicologoId, ConversaWhatsAppId, IntencaoAtual, Status, ExpiraEm, CriadoEm)
                VALUES ({sessao}, {conta}, {conversa}, 'agendar_consulta', 'Aberta', DATEADD(hour, 1, SYSDATETIMEOFFSET()), SYSDATETIMEOFFSET());
                """);
            await migrator.MigrateAsync("20261102041142_RecepcaoAdministrativaSegura");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ConversasWhatsApp SET Destino = 'Recepcao', Status = 'Finalizada' WHERE Id = {conversa}");
            await migrator.MigrateAsync();
            var mensagens = await db.MensagensWhatsApp.ToArrayAsync();
            Assert.All(mensagens, m => Assert.Equal(VisibilidadeMensagem.OriginalReservado, m.Visibilidade));
            Assert.True(mensagens.Single(m => m.Id == saida).EnvioBloqueado);
            Assert.NotNull(mensagens.Single(m => m.Id == iniciada).EnvioIniciadoEm);
            Assert.Equal(StatusSessaoBot.Finalizada, (await db.SessoesBot.SingleAsync()).Status);
            var pendencia = await db.SolicitacoesAtendimento.SingleAsync();
            Assert.Equal(DestinoAtendimento.Psicologo, pendencia.Destino);
            Assert.Equal(EstadoSolicitacaoAtendimento.Pendente, pendencia.Estado);
            Assert.NotNull((await db.ConversasWhatsApp.SingleAsync()).PendenciaReservadaEm);
            Assert.Contains(await db.LogsAuditoria.ToArrayAsync(), l => l.TipoAcao == "CortePrivacidadeWhatsAppV2");
        }
        finally { await banco.DisposeAsync(); }
    }
}

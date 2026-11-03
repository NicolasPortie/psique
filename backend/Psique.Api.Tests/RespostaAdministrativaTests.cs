using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Shared.Enums;
using Psique.Api.Shared.Excecoes;
namespace Psique.Api.Tests;
public sealed class RespostaAdministrativaTests
{
    [Fact]
    public async Task RespostaCatalogo_ExigeAssuncaoEMantemOriginalReservado()
    {
        await using var db = PrivacidadeConversasTests.CriarDb();
        var (usuario, conversa) = await PrivacidadeConversasTests.Semear(db, PerfilUsuario.Recepcionista);
        var servico = PrivacidadeConversasTests.CriarService(db);
        await Assert.ThrowsAsync<RegraNegocioException>(() => servico.ResponderAdministrativamenteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { Resposta = RespostaAdministrativa.SolicitacaoRecebida }, null, null, default));
        await servico.AssumirAtendimentoHumanoAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new(), null, null, default);
        var saida = await servico.ResponderAdministrativamenteAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, new() { Resposta = RespostaAdministrativa.SolicitacaoRecebida }, null, null, default);
        Assert.Equal(VisibilidadeMensagem.EventoAdministrativo, saida.Visibilidade);
        Assert.DoesNotContain("íntimo", saida.Conteudo);
        Assert.DoesNotContain((await servico.ObterAsync(usuario.Id, usuario.ContaPsicologoId, conversa.Id, default)).Mensagens, m => m.Visibilidade == VisibilidadeMensagem.OriginalReservado);
    }
}

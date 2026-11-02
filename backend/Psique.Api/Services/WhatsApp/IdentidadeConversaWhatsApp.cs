using Psique.Api.Models;
namespace Psique.Api.Services.WhatsApp;

public static class IdentidadeConversaWhatsApp
{
    public static bool Valida(ConversaWhatsApp conversa) => conversa.PacienteId is not null && conversa.Paciente?.Status == Shared.Enums.StatusPaciente.Ativo &&
        conversa.IdentidadeContatosPacienteHash == HashContatos(conversa.Paciente) && conversa.IdentidadeTelefoneHash == Data.Cifra.CifraDeColuna.HashTelefone(conversa.Telefone) &&
        conversa.IdentidadeValidadaPorUsuarioId is not null && conversa.IdentidadeValidadaEm is not null &&
        conversa.IdentidadeUltimaAtividadeEm is { } atividade && atividade > DateTimeOffset.UtcNow.AddMinutes(-30);
    // Mudança de contato/responsável exige nova conferência; o hash não contém dado pessoal em aberto.
    public static string HashContatos(Paciente paciente) => Data.Cifra.CifraDeColuna.Hash(
        string.Join('|', paciente.Telefone, paciente.Email, string.Join(';', paciente.Contatos.OrderBy(c => c.Id).Select(c => $"{c.Id}:{c.TipoContato}:{c.ValorHash}:{c.Nome}:{c.Principal}"))));
    public static void RegistrarAtividade(ConversaWhatsApp conversa)
    {
        if (Valida(conversa)) conversa.IdentidadeUltimaAtividadeEm = DateTimeOffset.UtcNow;
        else { conversa.IdentidadeValidadaEm = null; conversa.IdentidadeUltimaAtividadeEm = null; conversa.IdentidadeValidadaPorUsuarioId = null; }
    }
}

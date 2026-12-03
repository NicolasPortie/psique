namespace Psique.Api.Configuracoes;

/// <summary>
/// Como esta instalação roda. Hospedado é o padrão (servidor com Redis, HTTPS e e-mail); Local é o app
/// desktop, com a API como processo único ao lado do Electron. Ver docs/adr/0006.
/// </summary>
public sealed class ImplantacaoConfiguracao
{
    public const string Secao = "Implantacao";
    public const string ModoLocal = "Local";
    public const string ModoHospedado = "Hospedado";

    public string Modo { get; set; } = ModoHospedado;

    /// <summary>Pasta de dados do app desktop (chaves da Data Protection). Obrigatória no modo Local.</summary>
    public string PastaDados { get; set; } = string.Empty;

    /// <summary>Pasta com a SPA compilada, servida pela própria API. Vazia: a API não serve o front.</summary>
    public string PastaFrontend { get; set; } = string.Empty;

    /// <summary>Token gerado pelo Electron a cada abertura; autoriza o primeiro acesso. Só no modo Local.</summary>
    public string TokenInstalacao { get; set; } = string.Empty;

    public bool EhLocal => string.Equals(Modo, ModoLocal, StringComparison.OrdinalIgnoreCase);

    public static bool EhModoLocal(IConfiguration configuracao) =>
        string.Equals(configuracao[$"{Secao}:Modo"], ModoLocal, StringComparison.OrdinalIgnoreCase);

    /// <summary>Estado temporário em memória: só com uma instância garantida (Development ou modo Local).</summary>
    public static bool PermiteEstadoEmMemoria(IConfiguration configuracao, IHostEnvironment ambiente) =>
        ambiente.IsDevelopment() || EhModoLocal(configuracao);
}

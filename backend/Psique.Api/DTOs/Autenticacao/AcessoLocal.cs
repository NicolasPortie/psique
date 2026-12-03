using System.ComponentModel.DataAnnotations;

namespace Psique.Api.DTOs.Autenticacao;

public sealed class PrimeiroAcessoRequest
{
    [Required, RegularExpression("^[a-f0-9]{64}$")]
    public string TokenInstalacao { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(180)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(200)]
    public string Senha { get; init; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "É necessário aceitar os termos.")]
    public bool AceitouTermos { get; init; }
}

public sealed class RecuperarAcessoLocalRequest
{
    [Required, EmailAddress, MaxLength(180)]
    public string Email { get; init; } = string.Empty;

    [Required, RegularExpression("(?i)^(?:[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{20}|(?:[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{4}-){4}[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{4})$")]
    public string CodigoRecuperacao { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(200)]
    public string NovaSenha { get; init; } = string.Empty;
}

public sealed record ImplantacaoResponse(string Modo, bool PrimeiroAcesso);
public sealed record PrimeiroAcessoResponse(AutenticacaoResponse Autenticacao, string CodigoRecuperacao);
public sealed record RecuperarAcessoLocalResponse(string CodigoRecuperacao);

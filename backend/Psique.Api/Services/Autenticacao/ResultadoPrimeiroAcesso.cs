namespace Psique.Api.Services.Autenticacao;

public sealed record ResultadoPrimeiroAcesso(ResultadoAutenticacao Autenticacao, string CodigoRecuperacao);

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Psique.Api.Configuracoes;

namespace Psique.Api.Shared;

/// <summary>
/// Restringe um endpoint a um modo de implantação (ADR 0006). Fora dele, responde 404: o endpoint não existe
/// para aquela instalação. Ex.: cadastro público só no hospedado; primeiro acesso só no app desktop.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ModoImplantacaoAttribute(string modo) : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext contexto)
    {
        var configuracao = contexto.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var local = ImplantacaoConfiguracao.EhModoLocal(configuracao);
        var permitido = modo == ImplantacaoConfiguracao.ModoLocal ? local : !local;
        if (!permitido) contexto.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext contexto) { }
}

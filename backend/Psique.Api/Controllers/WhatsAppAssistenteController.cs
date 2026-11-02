using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Psique.Api.DTOs.WhatsApp;
using Psique.Api.Services.WhatsApp;
using Psique.Api.Shared;
using Psique.Api.Shared.Respostas;
namespace Psique.Api.Controllers;

[ApiController]
[Authorize(Policy = Politicas.IntegracaoWhatsApp)]
[Route("api/v1/whatsapp/assistente")]
public sealed class WhatsAppAssistenteController(ConfiguracaoAssistenteService service) : ControllerAutenticadoBase
{
    [HttpGet]
    public async Task<IActionResult> Obter(CancellationToken ct) => Ok(RespostaApi<ConfiguracaoAssistenteResponse>.ComSucesso(await service.ObterAsync(ObterUsuarioId(), ObterContaPsicologoId(), ct)));
    [HttpPut]
    public async Task<IActionResult> Salvar(SalvarConfiguracaoAssistenteRequest request, CancellationToken ct) => Ok(RespostaApi<ConfiguracaoAssistenteResponse>.ComSucesso(await service.SalvarAsync(ObterUsuarioId(), ObterContaPsicologoId(), request, ct)));
    [HttpPost("restaurar-padroes")]
    public async Task<IActionResult> Restaurar(CancellationToken ct) => Ok(RespostaApi<ConfiguracaoAssistenteResponse>.ComSucesso(await service.SalvarAsync(ObterUsuarioId(), ObterContaPsicologoId(), new(), ct)));
}

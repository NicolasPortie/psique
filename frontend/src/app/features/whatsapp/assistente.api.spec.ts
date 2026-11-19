import { afterEach, expect, it, vi } from 'vitest';
import {
  obterConversaReservada,
  responderAdministrativamente,
  whatsappKeys,
  vincularPacienteConversa,
  restaurarConfiguracaoAssistente,
  listarConversasReservadas,
  concluirPendenciaReservada,
} from './whatsapp.api';
afterEach(() => vi.unstubAllGlobals());
function preparar() {
  const fetch = vi.fn().mockResolvedValue({
    ok: true,
    status: 200,
    json: () => Promise.resolve({ sucesso: true, dados: {} }),
  });
  vi.stubGlobal('fetch', fetch);
  return fetch;
}
it('isola leitura e chave de cache reservadas da projeção administrativa', async () => {
  const fetch = preparar();
  await obterConversaReservada('conversa');
  expect(fetch).toHaveBeenCalledWith(
    expect.stringContaining('/conversas/conversa/reservada'),
    expect.anything(),
  );
  expect(whatsappKeys.reservada('conversa')).not.toEqual(whatsappKeys.conversa('conversa'));
});
it('lista histórico reservado independentemente do destino e conclui somente a versão lida', async () => {
  const fetch = preparar();
  await listarConversasReservadas({ pagina: 2, tamanhoPagina: 20 });
  expect(fetch).toHaveBeenCalledWith(
    expect.stringContaining('/whatsapp/conversas/reservadas?pagina=2&tamanhoPagina=20'),
    expect.anything(),
  );
  const instante = '2026-11-03T00:00:00Z';
  await concluirPendenciaReservada('conversa', instante);
  expect(JSON.parse((fetch.mock.lastCall?.[1] as RequestInit).body as string)).toEqual({
    pendenciaReservadaEm: instante,
  });
});
it('restaura preferências pelo endpoint próprio sem enviar conversas ou mensagens', async () => {
  const fetch = preparar();
  await restaurarConfiguracaoAssistente();
  expect(fetch).toHaveBeenCalledWith(
    expect.stringContaining('/whatsapp/assistente/restaurar-padroes'),
    expect.objectContaining({ method: 'POST', body: undefined }),
  );
});
it('envia somente a opção fechada na resposta administrativa', async () => {
  const fetch = preparar();
  await responderAdministrativamente('conversa', 'SolicitacaoRecebida');
  expect(JSON.parse((fetch.mock.lastCall?.[1] as RequestInit).body as string)).toEqual({
    resposta: 'SolicitacaoRecebida',
  });
});
it('registra método e evidência junto do paciente na validação exclusiva do psicólogo', async () => {
  const fetch = preparar();
  await vincularPacienteConversa('conversa', 'paciente', 'Presencial', 'Conferência presencial');
  expect(JSON.parse((fetch.mock.lastCall?.[1] as RequestInit).body as string)).toEqual({
    pacienteId: 'paciente',
    metodo: 'Presencial',
    evidencia: 'Conferência presencial',
  });
});

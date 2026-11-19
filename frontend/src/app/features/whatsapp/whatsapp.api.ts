import { requisicaoApi } from '../../core/api/cliente-api';
import { aplicarPaginacaoAQuery, type ResultadoPaginado } from '../../core/api/paginacao';
import { ErroApi, extrairDados, type RespostaApi } from '../../core/api/resposta-api';

export type StatusIntegracao = 'Ativa' | 'Inativa' | 'Erro' | 'Pendente';
export type StatusConversaWhatsApp =
  'Aberta' | 'Finalizada' | 'Expirada' | 'AtendimentoHumano' | 'Bloqueada';

export interface IntegracaoWhatsApp {
  id: string;
  nome: string;
  provedor: string;
  instancia?: string | null;
  urlBaseBridge: string;
  tokenMascarado: string;
  numeroWhatsApp: string;
  status: StatusIntegracao;
  ativo: boolean;
  ultimoErro: string | null;
  ultimaConexaoTestadaEm: string | null;
  criadoEm: string;
  atualizadoEm: string | null;
  /** Respostas (assistente ou equipe) que tentaram sair e não chegaram, nas últimas 24 horas. Lembretes à parte. */
  enviosNaoEntregues24h?: number;
}

export interface SalvarIntegracaoRequest {
  nome: string;
  provedor: string;
  instancia?: string | null;
  urlBaseBridge: string;
  token?: string | null;
  numeroWhatsApp: string;
  ativo: boolean;
}

export interface TesteConexaoBridge {
  sucesso: boolean;
  status: StatusIntegracao;
  mensagem: string;
  testadoEm: string;
}

export interface EventoBridgeResumo {
  id: string;
  tipoEvento: string;
  processado: boolean;
  erroProcessamento: string | null;
  criadoEm: string;
  processadoEm: string | null;
}

export interface ConversaLista {
  pendenciaReservadaEm?: string | null;
  destino: DestinoAtendimento;
  responsavelUsuarioId: string | null;
  identidadeValida: boolean;
  identidadeExpiraEm: string | null;
  id: string;
  integracaoWhatsAppId: string;
  pacienteId: string | null;
  paciente: string | null;
  telefone: string;
  nomeContato: string | null;
  status: StatusConversaWhatsApp;
  ultimaMensagemEm: string | null;
  atendimentoHumanoNecessario: boolean;
  motivoAtendimentoHumano: string | null;
  previaUltimaMensagem: string | null;
  criadoEm: string;
}

export interface MensagemWhatsApp {
  visibilidade: 'OriginalReservado' | 'EventoAdministrativo';
  id: string;
  direcao: 'Entrada' | 'Saida';
  tipoMensagem: string;
  conteudo: string | null;
  status: string;
  enviadaEm: string | null;
  recebidaEm: string | null;
  erroEnvio: string | null;
  criadoEm: string;
}

export interface ConversaDetalhe extends Omit<ConversaLista, 'previaUltimaMensagem'> {
  mensagens: MensagemWhatsApp[];
}

/** Contrato da fila administrativa: originais nunca pertencem a esta projeção. */
export interface ConversaAdministrativa extends Omit<ConversaDetalhe, 'mensagens'> {
  mensagens: Array<MensagemWhatsApp & { visibilidade: 'EventoAdministrativo' }>;
}

export interface ListarConversasFiltro {
  atendimentoHumanoNecessario?: boolean;
  pagina?: number;
  tamanhoPagina?: number;
}

export const whatsappKeys = {
  todos: ['whatsapp', 'recepcao-v2'] as const,
  integracao: () => [...whatsappKeys.todos, 'integracao'] as const,
  eventos: () => [...whatsappKeys.todos, 'eventos'] as const,
  conversas: (filtro: ListarConversasFiltro) =>
    [...whatsappKeys.todos, 'conversas', filtro] as const,
  conversa: (id: string) => [...whatsappKeys.todos, 'conversa', id] as const,
  reservada: (id: string) => [...whatsappKeys.todos, 'reservada', id] as const,
  reservadas: (filtro: ListarConversasFiltro) =>
    [...whatsappKeys.todos, 'reservadas', filtro] as const,
  solicitacoes: (destino: DestinoAtendimento) =>
    [...whatsappKeys.todos, 'solicitacoes', destino] as const,
  assistente: () => [...whatsappKeys.todos, 'assistente'] as const,
};

export async function obterIntegracaoWhatsApp({ signal }: { signal?: AbortSignal } = {}) {
  const resposta = await requisicaoApi<RespostaApi<IntegracaoWhatsApp | null>>(
    '/whatsapp/integracao',
    { signal },
  );
  if (!resposta.sucesso) {
    throw new ErroApi(
      resposta.erros?.[0] ?? resposta.mensagem ?? 'Não foi possível carregar a integração.',
      422,
      resposta.erros ?? [],
    );
  }
  // A API pode retornar dados nulos quando a conta ainda nao configurou o bridge.
  return resposta.dados ?? null;
}

export async function salvarIntegracaoWhatsApp(request: SalvarIntegracaoRequest) {
  const resposta = await requisicaoApi<RespostaApi<IntegracaoWhatsApp>>('/whatsapp/integracao', {
    method: 'PUT',
    body: request,
  });
  return extrairDados(resposta, 'Não foi possível salvar a integração.');
}

export async function testarConexaoWhatsApp() {
  const resposta = await requisicaoApi<RespostaApi<TesteConexaoBridge>>(
    '/whatsapp/integracao/testar-conexao',
    {
      method: 'POST',
    },
  );
  return extrairDados(resposta, 'Não foi possível testar a conexão.');
}

export async function listarEventosBridge({ signal }: { signal?: AbortSignal } = {}) {
  const resposta = await requisicaoApi<RespostaApi<EventoBridgeResumo[]>>(
    '/whatsapp/integracao/eventos',
    { signal },
  );
  return extrairDados(resposta, 'Não foi possível carregar os eventos.');
}

export async function listarConversasWhatsApp(
  filtro: ListarConversasFiltro = {},
  { signal }: { signal?: AbortSignal } = {},
) {
  const params = new URLSearchParams();
  aplicarPaginacaoAQuery(params, filtro);
  if (filtro.atendimentoHumanoNecessario !== undefined) {
    params.set('atendimentoHumanoNecessario', String(filtro.atendimentoHumanoNecessario));
  }
  const resposta = await requisicaoApi<RespostaApi<ResultadoPaginado<ConversaLista>>>(
    `/whatsapp/conversas?${params}`,
    { signal },
  );
  return extrairDados(resposta, 'Não foi possível carregar as conversas.');
}

export async function obterConversaWhatsApp(id: string, { signal }: { signal?: AbortSignal } = {}) {
  const resposta = await requisicaoApi<RespostaApi<ConversaAdministrativa>>(
    `/whatsapp/conversas/${id}`,
    {
      signal,
    },
  );
  return extrairDados(resposta, 'Não foi possível carregar a conversa.');
}

export async function assumirAtendimentoHumano(id: string, motivo?: string) {
  const resposta = await requisicaoApi<RespostaApi<ConversaDetalhe>>(
    `/whatsapp/conversas/${id}/assumir-humano`,
    {
      method: 'POST',
      body: { motivo: motivo ?? null },
    },
  );
  return extrairDados(resposta, 'Não foi possível assumir o atendimento.');
}

export async function devolverConversaAoAssistente(id: string) {
  const resposta = await requisicaoApi<RespostaApi<ConversaDetalhe>>(
    `/whatsapp/conversas/${id}/devolver-ao-assistente`,
    {
      method: 'POST',
    },
  );
  return extrairDados(resposta, 'Não foi possível devolver a conversa ao assistente.');
}

export async function finalizarConversa(id: string) {
  const resposta = await requisicaoApi<RespostaApi<ConversaDetalhe>>(
    `/whatsapp/conversas/${id}/finalizar`,
    {
      method: 'POST',
    },
  );
  return extrairDados(resposta, 'Não foi possível finalizar a conversa.');
}

export async function enviarMensagemConversa(id: string, conteudo: string) {
  const resposta = await requisicaoApi<RespostaApi<MensagemWhatsApp>>(
    `/whatsapp/conversas/${id}/mensagens`,
    {
      method: 'POST',
      body: { conteudo },
    },
  );
  return extrairDados(resposta, 'Não foi possível enviar a mensagem.');
}

export async function vincularPacienteConversa(
  id: string,
  pacienteId: string,
  metodo: string,
  evidencia: string,
) {
  const resposta = await requisicaoApi<RespostaApi<ConversaDetalhe>>(
    `/whatsapp/conversas/${id}/vincular-paciente`,
    {
      method: 'POST',
      body: { pacienteId, metodo, evidencia },
    },
  );
  return extrairDados(resposta, 'Não foi possível vincular o paciente.');
}

export type DestinoAtendimento = 'Recepcao' | 'Psicologo';
export type RespostaAdministrativa =
  'SolicitacaoRecebida' | 'HorariosResposta' | 'RetomarAgenda' | 'ContatoPsicologo';
export interface SolicitacaoAtendimento {
  id: string;
  conversaWhatsAppId: string;
  destino: DestinoAtendimento;
  estado: 'Pendente' | 'Assumido' | 'Concluido';
  responsavelUsuarioId: string | null;
  destinoIndisponivel: boolean;
  criadoEm: string;
}
export interface PreferenciasAssistente {
  autoatendimentoAtivo: boolean;
  recepcaoHumanaAtiva: boolean;
  equipeRecepcaoIds: string[];
  complementoBoasVindas: string;
  horariosRespostaHumana: string;
  tiposAtendimentoIds: string[];
  modalidades: Array<'Online' | 'Presencial' | 'Hibrido'>;
  iaInterpretacaoAtiva: boolean;
  limiteRequisicoesIa: number;
}
export interface ConfiguracaoAssistente extends PreferenciasAssistente {
  iaDisponivel: boolean;
  previaMensagemInicial: string;
  versaoFluxo: number;
}
export async function obterConversaReservada(
  id: string,
  { signal }: { signal?: AbortSignal } = {},
) {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConversaDetalhe>>(`/whatsapp/conversas/${id}/reservada`, {
      signal,
    }),
    'Não foi possível carregar os dados.',
  );
}

export async function listarConversasReservadas(
  filtro: ListarConversasFiltro,
  { signal }: { signal?: AbortSignal } = {},
) {
  const params = new URLSearchParams();
  aplicarPaginacaoAQuery(params, filtro);
  return extrairDados(
    await requisicaoApi<RespostaApi<ResultadoPaginado<ConversaLista>>>(
      `/whatsapp/conversas/reservadas?${params}`,
      { signal },
    ),
    'Não foi possível carregar a caixa reservada.',
  );
}

export async function concluirPendenciaReservada(id: string, pendenciaReservadaEm: string) {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConversaDetalhe>>(
      `/whatsapp/conversas/${id}/reservada/concluir`,
      { method: 'POST', body: { pendenciaReservadaEm } },
    ),
    'Não foi possível concluir a pendência reservada.',
  );
}
export async function listarSolicitacoes(
  destino: DestinoAtendimento,
  { signal }: { signal?: AbortSignal } = {},
) {
  return extrairDados(
    await requisicaoApi<RespostaApi<SolicitacaoAtendimento[]>>(
      `/whatsapp/conversas/solicitacoes?destino=${destino}`,
      { signal },
    ),
    'Não foi possível carregar os dados.',
  );
}
export async function encaminharConversa(id: string, destino: DestinoAtendimento) {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConversaDetalhe>>(`/whatsapp/conversas/${id}/encaminhar`, {
      method: 'POST',
      body: { destino },
    }),
    'Não foi possível encaminhar a conversa.',
  );
}
export async function responderAdministrativamente(id: string, resposta: RespostaAdministrativa) {
  return extrairDados(
    await requisicaoApi<RespostaApi<MensagemWhatsApp>>(
      `/whatsapp/conversas/${id}/resposta-administrativa`,
      { method: 'POST', body: { resposta } },
    ),
    'Não foi possível enviar a resposta.',
  );
}
export async function obterConfiguracaoAssistente({ signal }: { signal?: AbortSignal } = {}) {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConfiguracaoAssistente>>('/whatsapp/assistente', { signal }),
    'Não foi possível carregar os dados.',
  );
}
export async function salvarConfiguracaoAssistente(preferencias: PreferenciasAssistente) {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConfiguracaoAssistente>>('/whatsapp/assistente', {
      method: 'PUT',
      body: preferencias,
    }),
    'Não foi possível salvar as preferências.',
  );
}
export async function restaurarConfiguracaoAssistente() {
  return extrairDados(
    await requisicaoApi<RespostaApi<ConfiguracaoAssistente>>(
      '/whatsapp/assistente/restaurar-padroes',
      { method: 'POST' },
    ),
    'Não foi possível restaurar as preferências.',
  );
}

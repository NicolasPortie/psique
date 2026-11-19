import type { DescricaoEstado } from '../../core/dominio/estado';
import { formatarTelefone } from '../../core/formatacao/pessoas';
import type { StatusConversaWhatsApp, StatusIntegracao } from './whatsapp.api';

export const estadosConversa: Record<StatusConversaWhatsApp, DescricaoEstado> = {
  Aberta: { rotulo: 'Com o assistente', tom: 'acento', marca: 'cheio' },
  Finalizada: { rotulo: 'Finalizada', tom: 'sucesso', marca: 'check' },
  Expirada: { rotulo: 'Expirada', tom: 'neutro', marca: 'anel' },
  AtendimentoHumano: { rotulo: 'Com a equipe', tom: 'aviso', marca: 'meio' },
  Bloqueada: { rotulo: 'Bloqueada', tom: 'perigo', marca: 'riscado' },
};

export const estadosIntegracao: Record<StatusIntegracao, DescricaoEstado> = {
  Ativa: { rotulo: 'Ativa', tom: 'sucesso', marca: 'cheio' },
  Inativa: { rotulo: 'Inativa', tom: 'neutro', marca: 'anel' },
  Erro: { rotulo: 'Com erro', tom: 'perigo', marca: 'x' },
  Pendente: { rotulo: 'Pendente', tom: 'aviso', marca: 'meio' },
};

const rotulosEvento: Record<string, string> = {
  'mensagem.recebida': 'Mensagem recebida',
  'message.received': 'Mensagem recebida',
  mensagem_recebida: 'Mensagem recebida',
  'mensagem.entregue': 'Mensagem entregue',
  'message.delivered': 'Mensagem entregue',
  'mensagem.lida': 'Mensagem lida',
  'message.read': 'Mensagem lida',
  'mensagem.falhou': 'Mensagem não enviada',
  'message.failed': 'Mensagem não enviada',
};

/** Tipo de evento enviado pelo Bridge, em linguagem de consultório. Tipos novos aparecem como vieram. */
export function rotuloEvento(tipoEvento: string) {
  return rotulosEvento[tipoEvento.trim().toLowerCase()] ?? tipoEvento;
}

export const rotulosDestino = { Recepcao: 'Recepção', Psicologo: 'Psicólogo' };
export const estadosSolicitacao: Record<string, DescricaoEstado> = {
  Pendente: { rotulo: 'Aguardando pessoa', tom: 'aviso', marca: 'meio' },
  Assumido: { rotulo: 'Assumido', tom: 'acento', marca: 'cheio' },
  Concluido: { rotulo: 'Concluído', tom: 'sucesso', marca: 'check' },
};
export const respostasAdministrativas = {
  SolicitacaoRecebida: 'Confirmar recebimento do pedido',
  HorariosResposta: 'Informar horários de resposta humana',
  RetomarAgenda: 'Retomar o autoatendimento de agenda',
  ContatoPsicologo: 'Encaminhar contato ao psicólogo',
};

export const estadosPendenciaReservada: Record<'Pendente' | 'Concluida', DescricaoEstado> = {
  Pendente: { rotulo: 'Aguardando psicólogo', tom: 'aviso', marca: 'meio' },
  Concluida: { rotulo: 'Histórico reservado', tom: 'neutro', marca: 'anel' },
};

/**
 * Nome de quem escreveu: paciente vinculado, nome do contato ou o número.
 * A API mascara o número até a identidade ser confirmada; nesse caso mostra só o final, de forma legível.
 */
export function rotuloContato(contato: {
  paciente?: string | null;
  nomeContato?: string | null;
  telefone?: string | null;
}) {
  if (contato.paciente) return contato.paciente;
  if (contato.nomeContato) return contato.nomeContato;
  const telefone = contato.telefone ?? '';
  const digitos = telefone.replace(/\D/g, '');
  if (!digitos) return 'Contato sem número';
  if (telefone.includes('*')) return `Número com final ${digitos.slice(-4)}`;
  return formatarTelefone(
    digitos.startsWith('55') && digitos.length > 11 ? digitos.slice(2) : digitos,
  );
}

import type { DescricaoEstado } from '../../core/dominio/estado';
import { formatarHora, mesmoDia } from '../../core/formatacao/datas';
import { capitalizar, pluralizar } from '../../core/formatacao/texto';
import type { PainelConsulta, PainelResumo } from './painel.types';

type Prioridade = PainelResumo['prioridades'][number];

export function saudacao(hora: number) {
  if (hora < 12) return 'Bom dia';
  if (hora < 18) return 'Boa tarde';
  return 'Boa noite';
}

/** Frase de abertura do dia, montada só com números que a API já entrega. */
export function resumoDoDia(indicadores: Pick<PainelResumo['indicadores'], 'consultasHoje' | 'consultasRestantesHoje'>) {
  const { consultasHoje, consultasRestantesHoje } = indicadores;
  if (consultasHoje === 0) return 'Não há consultas marcadas para hoje.';
  const total = pluralizar(consultasHoje, 'consulta');
  if (consultasRestantesHoje === 0) return consultasHoje === 1 ? 'A consulta de hoje já passou.' : `As ${consultasHoje} consultas de hoje já passaram.`;
  if (consultasRestantesHoje === consultasHoje) return `Você tem ${total} hoje, ${consultasHoje === 1 ? 'ainda por vir' : 'todas ainda por vir'}.`;
  return `Você tem ${total} hoje; ${consultasRestantesHoje === 1 ? '1 ainda por vir' : `${consultasRestantesHoje} ainda por vir`}.`;
}

/** O tom que a API envia para cada prioridade vira a marca correspondente. */
export function estadoDaPrioridade(tom: Prioridade['tom']): DescricaoEstado {
  switch (tom) {
    case 'erro':
      return { rotulo: 'Urgente', tom: 'perigo', marca: 'x' };
    case 'alerta':
    case 'atencao':
      return { rotulo: 'Atenção', tom: 'aviso', marca: 'meio' };
    case 'ok':
      return { rotulo: 'Em dia', tom: 'sucesso', marca: 'check' };
    default:
      // Ponto, não anel: o anel já quer dizer "Agendada" na legenda das consultas.
      return { rotulo: 'Informativo', tom: 'neutro', marca: 'ponto' };
  }
}

/** Minutos desde 00:00 a partir de "HH:mm" ou "HH:mm:ss"; NaN se o texto for inesperado. */
export function minutosDeHorario(horario: string): number {
  const [horas, minutos] = horario.split(':').map(Number);
  return (horas ?? Number.NaN) * 60 + (minutos ?? Number.NaN);
}

export type SituacaoNoDia = 'passada' | 'andamento' | 'proxima' | 'futura';

/** Classifica cada consulta do dia em relação ao instante atual, para destacar a próxima e marcar "agora". */
export function situacoesDoDia(
  consultas: ReadonlyArray<{ horarioInicio: string; duracaoMinutos: number }>,
  minutosAgora: number,
): SituacaoNoDia[] {
  let proximaMarcada = false;
  return consultas.map((consulta) => {
    const inicio = minutosDeHorario(consulta.horarioInicio);
    const fim = inicio + consulta.duracaoMinutos;
    if (fim <= minutosAgora) return 'passada';
    if (inicio <= minutosAgora) return 'andamento';
    if (!proximaMarcada) {
      proximaMarcada = true;
      return 'proxima';
    }
    return 'futura';
  });
}

const diaLongo = new Intl.DateTimeFormat('pt-BR', { weekday: 'long', day: 'numeric', month: 'long' });

/** "agora", "em 25 minutos", "hoje às 14:00", "amanhã às 09:00", "segunda-feira, 19 de outubro às 09:00". */
export function quandoSera(inicio: Date, fim: Date, agora: Date) {
  if (inicio <= agora && fim > agora) return 'Em andamento';
  const minutos = Math.round((inicio.getTime() - agora.getTime()) / 60_000);
  if (minutos <= 60) return minutos <= 1 ? 'Começa agora' : `Em ${minutos} minutos`;
  const amanha = new Date(agora.getFullYear(), agora.getMonth(), agora.getDate() + 1);
  if (mesmoDia(inicio, agora)) return `Hoje às ${formatarHora(inicio)}`;
  if (mesmoDia(inicio, amanha)) return `Amanhã às ${formatarHora(inicio)}`;
  return `${capitalizar(diaLongo.format(inicio))} às ${formatarHora(inicio)}`;
}

export const linkValido = (consulta: PainelConsulta) =>
  consulta.linkOnline && /^https?:\/\//i.test(consulta.linkOnline) ? consulta.linkOnline : null;
export const comecaEmBreve = (consulta: PainelConsulta, agora: Date) => new Date(consulta.inicioEm).getTime() - agora.getTime() < 30 * 60_000;

/** "Entrar na sessão" aparece: o painel usa para manter uma única ação primária na tela. */
export const podeEntrarNaSessao = (consulta: PainelConsulta, agora: Date) => Boolean(linkValido(consulta)) && comecaEmBreve(consulta, agora);

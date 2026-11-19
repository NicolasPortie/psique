import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, MessageCircle } from 'lucide-react';
import { useState } from 'react';
import { AcessoRestrito } from '../../components/feedback/acesso-restrito';
import { CarregandoPagina, EsqueletoLinhas } from '../../components/feedback/esqueleto';
import { EstadoErro, EstadoVazio } from '../../components/feedback/estados';
import { Aviso } from '../../components/feedback/aviso';
import { notificar } from '../../components/feedback/notificar';
import { CabecalhoPagina, Pagina } from '../../components/layout/pagina';
import { Botao, BotaoLink } from '../../components/ui/botao';
import { cn } from '../../components/ui/cn';
import { Confirmacao } from '../../components/ui/dialogo';
import { EstadoRotulado } from '../../components/ui/marca-estado';
import { Paginacao } from '../../components/ui/paginacao';
import { usePermissoes } from '../../core/autenticacao/permissoes';
import { descreverEstado } from '../../core/dominio/estado';
import { mensagemDeErro } from '../../core/erros/mensagem-de-erro';
import { formatarDataHora, formatarTempoRelativo } from '../../core/formatacao/datas';
import { useParametrosUrl } from '../../core/hooks/use-parametros-url';
import { painelKeys } from '../painel/painel.api';
import { FioDaConversa } from './components/fio-da-conversa';
import {
  RespostaAdministrativaForm,
  RespostaReservadaForm,
  ValidacaoIdentidade,
} from './conversa-formularios';
import {
  assumirAtendimentoHumano,
  concluirPendenciaReservada,
  devolverConversaAoAssistente,
  encaminharConversa,
  finalizarConversa,
  listarConversasWhatsApp,
  listarConversasReservadas,
  listarSolicitacoes,
  obterConversaReservada,
  obterConversaWhatsApp,
  whatsappKeys,
} from './whatsapp.api';
import {
  estadosConversa,
  estadosSolicitacao,
  rotulosDestino,
  estadosPendenciaReservada,
  rotuloContato,
} from './whatsapp.rotulos';

export default function WhatsAppConversasPage({ reservada = false }: { reservada?: boolean }) {
  const { acessoClinico } = usePermissoes();
  if (reservada && !acessoClinico)
    return (
      <AcessoRestrito
        mensagem="Mensagens reservadas são abertas somente pelo psicólogo responsável."
        acao={
          <BotaoLink to="/conversas" variante="secundario">
            Abrir fila administrativa
          </BotaoLink>
        }
      />
    );
  return <CaixaConversas key={reservada ? 'reservada' : 'administrativa'} reservada={reservada} />;
}
function CaixaConversas({ reservada }: { reservada: boolean }) {
  const cliente = useQueryClient();
  const { acessoClinico, usuario } = usePermissoes();
  const { params, atualizar, pagina } = useParametrosUrl();
  const id = params.get('conversa') ?? '';
  const destino = reservada ? 'Psicologo' : 'Recepcao';
  const [finalizando, setFinalizando] = useState(false);
  const solicitacoes = useQuery({
    queryKey: whatsappKeys.solicitacoes(destino),
    queryFn: ({ signal }) => listarSolicitacoes(destino, { signal }),
    enabled: !reservada,
    refetchInterval: 20000,
  });
  const filtro = { pagina: 1, tamanhoPagina: 100 };
  const lista = useQuery({
    queryKey: whatsappKeys.conversas(filtro),
    queryFn: ({ signal }) => listarConversasWhatsApp(filtro, { signal }),
    enabled: !reservada,
    refetchInterval: 20000,
  });
  const filtroReservado = { pagina, tamanhoPagina: 20 };
  const listaReservada = useQuery({
    queryKey: whatsappKeys.reservadas(filtroReservado),
    queryFn: ({ signal }) => listarConversasReservadas(filtroReservado, { signal }),
    enabled: reservada,
    refetchInterval: 20000,
    gcTime: 0,
  });
  const consulta = useQuery({
    queryKey: reservada ? whatsappKeys.reservada(id) : whatsappKeys.conversa(id),
    queryFn: ({ signal }) =>
      reservada ? obterConversaReservada(id, { signal }) : obterConversaWhatsApp(id, { signal }),
    enabled: Boolean(id),
    refetchInterval: 10000,
    gcTime: reservada ? 0 : 300000,
  });
  async function atualizarDados() {
    await Promise.all([
      cliente.invalidateQueries({ queryKey: whatsappKeys.todos }),
      cliente.invalidateQueries({ queryKey: painelKeys.todos }),
    ]);
  }
  const acao = useMutation({
    mutationFn: async (tipo: 'assumir' | 'devolver' | 'finalizar' | 'encaminhar') => {
      if (tipo === 'assumir') await assumirAtendimentoHumano(id);
      else if (tipo === 'devolver') await devolverConversaAoAssistente(id);
      else if (tipo === 'finalizar') await finalizarConversa(id);
      else await encaminharConversa(id, reservada ? 'Recepcao' : 'Psicologo');
    },
    onSuccess: async (_, tipo) => {
      setFinalizando(false);
      await atualizarDados();
      notificar.sucesso(
        tipo === 'assumir'
          ? 'Você assumiu a conversa.'
          : tipo === 'devolver'
            ? 'Conversa devolvida ao assistente.'
            : tipo === 'finalizar'
              ? 'Conversa finalizada.'
              : 'Pedido encaminhado. O histórico permanece reservado.',
      );
    },
    onError: () => {
      void atualizarDados();
    },
  });
  const concluirReservada = useMutation({
    mutationFn: (instante: string) => concluirPendenciaReservada(id, instante),
    onSuccess: async () => {
      await atualizarDados();
      notificar.sucesso('Pendência reservada concluída. O histórico foi preservado.');
    },
    onError: () => {
      void atualizarDados();
    },
  });
  const detalhe = consulta.data;
  const pedido = solicitacoes.data?.find((s) => s.conversaWhatsAppId === id);
  const encerrada = detalhe && ['Finalizada', 'Expirada', 'Bloqueada'].includes(detalhe.status);
  const souResponsavel = detalhe?.responsavelUsuarioId === usuario?.id;
  // Fila vazia e nada aberto: um só aviso, sem um segundo "selecione um pedido" ao lado.
  const filaVazia =
    !id &&
    (reservada
      ? listaReservada.isSuccess && !listaReservada.data.itens.length
      : solicitacoes.isSuccess && !solicitacoes.data.length);
  return (
    <Pagina largura="total" className="gap-6">
      <CabecalhoPagina
        titulo={reservada ? 'Caixa reservada' : 'Conversas'}
        descricao={
          reservada
            ? 'Mensagens livres e pedidos de contato ao psicólogo. Este canal é assíncrono e não substitui o prontuário.'
            : 'Pedidos administrativos da recepção. Respostas livres ficam reservadas ao psicólogo, inclusive quando parecem tratar de agenda.'
        }
        acoes={
          acessoClinico ? (
            <BotaoLink
              variante="secundario"
              to={reservada ? '/conversas' : '/conversas/reservadas'}
            >
              {reservada ? 'Fila administrativa' : 'Caixa reservada'}
            </BotaoLink>
          ) : undefined
        }
      />
      <div
        className={cn(
          'grid min-w-0 gap-6',
          !filaVazia && 'lg:grid-cols-[minmax(16rem,21rem)_minmax(0,1fr)]',
        )}
      >
        <section aria-label="Lista de pedidos" className={cn('min-w-0', id && 'max-lg:hidden')}>
          {reservada ? (
            listaReservada.isPending ? (
              <EsqueletoLinhas quantidade={5} />
            ) : listaReservada.error ? (
              <EstadoErro
                titulo="Caixa reservada indisponível"
                mensagem={mensagemDeErro(listaReservada.error, 'Tente novamente.')}
                aoTentarNovamente={() => void listaReservada.refetch()}
              />
            ) : !listaReservada.data?.itens.length ? (
              <EstadoVazio
                compacto
                icone={MessageCircle}
                titulo="Nenhuma mensagem reservada"
                descricao="Mensagens livres e pedidos ao psicólogo aparecem aqui, mesmo quando a recepção cuida da agenda."
              />
            ) : (
              <>
                <ul className="divide-y divide-line rounded-lg border border-line bg-surface">
                  {listaReservada.data.itens.map((c) => (
                    <li key={c.id}>
                      <button
                        type="button"
                        className={cn(
                          'grid w-full min-w-0 gap-2 p-3 text-left hover:bg-hover',
                          c.id === id && 'bg-selected',
                        )}
                        aria-current={c.id === id ? 'true' : undefined}
                        onClick={() => atualizar({ conversa: c.id })}
                      >
                        <span className="break-words font-medium">{rotuloContato(c)}</span>
                        <EstadoRotulado
                          compacto
                          estado={
                            estadosPendenciaReservada[
                              c.pendenciaReservadaEm ? 'Pendente' : 'Concluida'
                            ]
                          }
                        />
                        <span className="text-sm text-ink-muted">
                          {formatarTempoRelativo(
                            c.pendenciaReservadaEm ?? c.ultimaMensagemEm ?? c.criadoEm,
                          )}
                        </span>
                      </button>
                    </li>
                  ))}
                </ul>
                <Paginacao
                  variante="compacta"
                  pagina={listaReservada.data.pagina}
                  total={listaReservada.data.total}
                  tamanhoPagina={listaReservada.data.tamanhoPagina}
                  aoMudarPagina={(p) => atualizar({ pagina: p === 1 ? null : String(p) })}
                  desabilitado={listaReservada.isFetching}
                />
              </>
            )
          ) : solicitacoes.isPending ? (
            <EsqueletoLinhas quantidade={5} />
          ) : solicitacoes.error ? (
            <EstadoErro
              titulo="Fila indisponível"
              mensagem={mensagemDeErro(solicitacoes.error, 'Tente novamente.')}
              aoTentarNovamente={() => void solicitacoes.refetch()}
            />
          ) : !solicitacoes.data?.length ? (
            <EstadoVazio
              compacto
              icone={MessageCircle}
              titulo="Nenhum pedido aguardando"
              descricao="Novos pedidos de contato aparecem aqui."
            />
          ) : (
            <ul className="divide-y divide-line rounded-lg border border-line bg-surface">
              {solicitacoes.data.map((s, indice) => {
                const c = lista.data?.itens.find((c) => c.id === s.conversaWhatsAppId);
                return (
                  <li key={s.id}>
                    <button
                      type="button"
                      className={cn(
                        'grid w-full min-w-0 gap-2 p-3 text-left hover:bg-hover',
                        id === s.conversaWhatsAppId && 'bg-selected',
                      )}
                      aria-current={id === s.conversaWhatsAppId ? 'true' : undefined}
                      onClick={() => atualizar({ conversa: s.conversaWhatsAppId })}
                    >
                      <span className="break-words font-medium">
                        {c ? rotuloContato(c) : `Contato ${indice + 1}`}
                      </span>
                      <EstadoRotulado
                        compacto
                        estado={descreverEstado(estadosSolicitacao, s.estado)}
                      />
                      <span className="text-sm text-ink-muted">
                        {rotulosDestino[s.destino]} · {formatarTempoRelativo(s.criadoEm)}
                      </span>
                      {s.responsavelUsuarioId ? (
                        <span className="text-sm text-ink-muted">
                          {s.responsavelUsuarioId === usuario?.id
                            ? 'Com você'
                            : 'Com outra pessoa da equipe'}
                        </span>
                      ) : null}
                      {s.destinoIndisponivel ? (
                        <span className="text-sm text-ink-muted">
                          Recepção indisponível; pedido dirigido ao psicólogo.
                        </span>
                      ) : null}
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
          {!reservada && lista.error && !solicitacoes.error ? (
            <p className="mt-2 text-sm text-ink-muted">
              Os nomes dos contatos não puderam ser carregados. Você ainda pode abrir os pedidos.
            </p>
          ) : null}
        </section>
        <section
          aria-label="Conversa selecionada"
          hidden={filaVazia}
          className={cn(
            'grid min-w-0 content-start gap-4 lg:border-l lg:border-line lg:pl-6',
            !id && 'max-lg:hidden',
          )}
        >
          {!id ? (
            <EstadoVazio
              compacto
              icone={MessageCircle}
              titulo="Selecione um pedido"
              descricao={
                reservada
                  ? 'As mensagens reservadas aparecem aqui.'
                  : 'As informações administrativas aparecem aqui.'
              }
            />
          ) : consulta.isPending ? (
            <CarregandoPagina rotulo="Carregando a conversa…" />
          ) : consulta.error || !detalhe ? (
            <EstadoErro
              titulo="Conversa indisponível"
              mensagem={mensagemDeErro(consulta.error, 'Atualize a conversa e tente novamente.')}
              aoTentarNovamente={() => void consulta.refetch()}
            />
          ) : (
            <>
              <header className="grid gap-3 border-b border-line pb-4">
                <Botao
                  className="w-fit lg:hidden"
                  variante="discreto"
                  onClick={() => atualizar({ conversa: null })}
                >
                  <ArrowLeft size={16} aria-hidden="true" />
                  Voltar aos pedidos
                </Botao>
                <h2 className="break-words text-lg font-semibold">{rotuloContato(detalhe)}</h2>
                <div className="flex flex-wrap gap-2">
                  {reservada ? (
                    <EstadoRotulado
                      compacto
                      estado={
                        estadosPendenciaReservada[
                          detalhe.pendenciaReservadaEm ? 'Pendente' : 'Concluida'
                        ]
                      }
                    />
                  ) : null}
                  <EstadoRotulado
                    compacto
                    estado={descreverEstado(estadosConversa, detalhe.status)}
                  />
                  {pedido ? (
                    <EstadoRotulado
                      compacto
                      estado={descreverEstado(estadosSolicitacao, pedido.estado)}
                    />
                  ) : null}
                </div>
                <p className="text-sm text-ink-muted">
                  {reservada ? 'Atendimento da conversa' : 'Destino'}:{' '}
                  {rotulosDestino[detalhe.destino]}. Responsável:{' '}
                  {detalhe.responsavelUsuarioId
                    ? souResponsavel
                      ? 'você'
                      : 'outra pessoa da equipe'
                    : 'aguardando alguém assumir'}
                  .
                </p>
                <p className="text-sm text-ink-muted">
                  {detalhe.identidadeValida
                    ? `Identidade validada até ${formatarDataHora(detalhe.identidadeExpiraEm)}.`
                    : 'Identidade não validada ou expirada. O telefone não autoriza acesso à agenda do paciente.'}
                </p>
                {reservada && detalhe.pendenciaReservadaEm ? (
                  <Botao
                    variante="secundario"
                    carregando={concluirReservada.isPending}
                    onClick={() => concluirReservada.mutate(detalhe.pendenciaReservadaEm!)}
                  >
                    Concluir pendência reservada
                  </Botao>
                ) : null}
                {concluirReservada.error ? (
                  <Aviso tom="perigo">
                    {mensagemDeErro(
                      concluirReservada.error,
                      'Não foi possível concluir. Atualize a conversa e tente novamente.',
                    )}
                  </Aviso>
                ) : null}
                {!encerrada && (!reservada || detalhe.destino === 'Psicologo') ? (
                  <div className="flex flex-wrap gap-2">
                    {!detalhe.responsavelUsuarioId ? (
                      <Botao
                        variante="secundario"
                        carregando={acao.isPending}
                        onClick={() => acao.mutate('assumir')}
                      >
                        Assumir a conversa
                      </Botao>
                    ) : null}
                    {souResponsavel ? (
                      <Botao
                        variante="secundario"
                        disabled={acao.isPending}
                        onClick={() => acao.mutate('devolver')}
                      >
                        Devolver ao assistente
                      </Botao>
                    ) : null}
                    <Botao
                      variante="secundario"
                      disabled={
                        acao.isPending || Boolean(detalhe.responsavelUsuarioId && !souResponsavel)
                      }
                      onClick={() => acao.mutate('encaminhar')}
                    >
                      {reservada ? 'Encaminhar à recepção' : 'Encaminhar ao psicólogo'}
                    </Botao>
                    <Botao
                      variante="secundario"
                      disabled={
                        acao.isPending || Boolean(detalhe.responsavelUsuarioId && !souResponsavel)
                      }
                      onClick={() => setFinalizando(true)}
                    >
                      Finalizar
                    </Botao>
                  </div>
                ) : null}
                {acao.error ? (
                  <Aviso tom="perigo">
                    {mensagemDeErro(
                      acao.error,
                      'Não foi possível concluir. Atualize e tente novamente.',
                    )}
                  </Aviso>
                ) : null}
                {reservada && acessoClinico ? (
                  <ValidacaoIdentidade key={id} id={id} aoSalvar={atualizarDados} />
                ) : null}
              </header>
              <div
                className="min-w-0"
                aria-label={reservada ? 'Mensagens reservadas' : 'Eventos administrativos'}
              >
                <FioDaConversa mensagens={detalhe.mensagens} />
              </div>
              {!encerrada ? (
                reservada ? (
                  <RespostaReservadaForm key={id} id={id} aoSalvar={atualizarDados} />
                ) : (
                  <RespostaAdministrativaForm
                    key={id}
                    id={id}
                    habilitado={souResponsavel && detalhe.destino === 'Recepcao'}
                    aoSalvar={atualizarDados}
                  />
                )
              ) : (
                <p className="text-sm text-ink-muted">Esta conversa não aceita novas respostas.</p>
              )}
            </>
          )}
        </section>
      </div>
      <Confirmacao
        aberto={finalizando}
        aoMudar={setFinalizando}
        titulo="Finalizar esta conversa?"
        descricao="O pedido deixa a fila. Uma nova mensagem do contato abre outra conversa."
        rotuloConfirmar="Finalizar"
        carregando={acao.isPending}
        aoConfirmar={() => acao.mutate('finalizar')}
      />
    </Pagina>
  );
}

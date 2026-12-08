import { useMutation, useQueryClient } from '@tanstack/react-query';
import { Check, X } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';

import { notificar } from '../../../components/feedback/notificar';
import { Secao } from '../../../components/layout/pagina';
import { Botao } from '../../../components/ui/botao';
import { ItemLista, ListaRegulada } from '../../../components/ui/lista';
import { formatarData, formatarDiaSemanaCurto, formatarHora } from '../../../core/formatacao/datas';
import { mensagemDeErro } from '../../../core/erros/mensagem-de-erro';
import { capitalizar, pluralizar } from '../../../core/formatacao/texto';
import { agendaKeys, alterarStatusConsulta } from '../../agenda/agenda.api';
import { ConfirmarFalta } from '../../agenda/components/confirmar-falta';
import { useDesfazerRealizada } from '../../agenda/use-desfazer-realizada';
import type { StatusConsulta } from '../../agenda/agenda.types';
import { pacientesKeys } from '../../pacientes/pacientes.keys';
import { painelKeys } from '../painel.api';
import type { PainelConsulta } from '../painel.types';

const VISIVEIS = 6;

/**
 * Fechamento do dia: sessões que já terminaram e ainda não dizem se aconteceram.
 * Um toque marca realizada; a falta pede confirmação, porque encerra a consulta e pode gerar cobrança.
 * Sem o desfecho, contagens de sessões, faltas e cobranças ficam erradas.
 */
export function SessoesSemDesfecho({ consultas, total = consultas.length }: { consultas: PainelConsulta[]; total?: number }) {
  const queryClient = useQueryClient();
  const oferecerDesfazer = useDesfazerRealizada();
  const [faltaPendente, setFaltaPendente] = useState<PainelConsulta | null>(null);
  const [erroFalta, setErroFalta] = useState('');
  const registrar = useMutation({
    mutationFn: ({ id, status }: { id: string; status: StatusConsulta }) => alterarStatusConsulta(id, { status }),
    onSuccess: async (consulta, { status }) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: painelKeys.todos }),
        queryClient.invalidateQueries({ queryKey: agendaKeys.todos }),
        queryClient.invalidateQueries({ queryKey: pacientesKeys.todos }),
      ]);
      if (status === 'Realizada') oferecerDesfazer(consulta.id);
      else notificar.sucesso('Falta registrada.');
      fecharFalta();
    },
    onError: (erro, { status }) => {
      const mensagem = mensagemDeErro(erro, 'Não foi possível registrar o desfecho.');
      if (status === 'NaoCompareceu') setErroFalta(mensagem);
      else notificar.erro(mensagem);
    },
  });

  function fecharFalta() {
    setFaltaPendente(null);
    setErroFalta('');
  }

  if (consultas.length === 0) return null;
  const visiveis = consultas.slice(0, VISIVEIS);
  // A API devolve só as mais recentes; o total vem à parte para o número não travar no limite.
  const pendentes = Math.max(total, consultas.length);

  return (
    <Secao
      id="sem-desfecho"
      titulo="Sessões para fechar"
      descricao={`${pluralizar(pendentes, 'sessão já passou', 'sessões já passaram')} sem registro. Diga se aconteceu: isso acerta faltas, contagens e cobranças.`}
    >
      <ListaRegulada>
        {visiveis.map((consulta) => {
          const inicio = new Date(consulta.inicioEm);
          const ocupada = registrar.isPending && registrar.variables?.id === consulta.id;
          const marcandoRealizada = ocupada && registrar.variables?.status === 'Realizada';
          return (
            <ItemLista key={consulta.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
              <span className="grid min-w-0">
                <Link to={`/consultas/${consulta.id}`} className="truncate font-medium text-ink no-underline hover:underline">
                  {consulta.paciente}
                </Link>
                <span className="num text-sm text-ink-muted">
                  {capitalizar(formatarDiaSemanaCurto(inicio))}, {formatarData(inicio)} · {formatarHora(inicio)}
                </span>
              </span>
              <span className="flex gap-1.5">
                <Botao
                  variante="secundario"
                  tamanho="pequeno"
                  disabled={ocupada}
                  carregando={marcandoRealizada}
                  onClick={() => registrar.mutate({ id: consulta.id, status: 'Realizada' })}
                  aria-label={`Marcar sessão de ${consulta.paciente} como realizada`}
                >
                  <Check size={15} aria-hidden="true" />
                  Realizada
                </Botao>
                <Botao
                  variante="discreto"
                  tamanho="pequeno"
                  disabled={ocupada}
                  onClick={() => setFaltaPendente(consulta)}
                  aria-label={`Registrar falta de ${consulta.paciente}`}
                >
                  <X size={15} aria-hidden="true" />
                  Faltou
                </Botao>
              </span>
            </ItemLista>
          );
        })}
      </ListaRegulada>
      {pendentes > VISIVEIS ? (
        <p className="text-sm text-ink-muted">
          E mais {pluralizar(pendentes - visiveis.length, 'sessão', 'sessões')}. Elas aparecem aqui conforme você fecha as primeiras.
        </p>
      ) : null}
      <ConfirmarFalta
        aberto={faltaPendente !== null}
        aoMudar={(aberto) => !aberto && fecharFalta()}
        paciente={faltaPendente?.paciente ?? ''}
        carregando={registrar.isPending && registrar.variables?.status === 'NaoCompareceu'}
        erro={erroFalta}
        aoConfirmar={() => faltaPendente && registrar.mutate({ id: faltaPendente.id, status: 'NaoCompareceu' })}
      />
    </Secao>
  );
}

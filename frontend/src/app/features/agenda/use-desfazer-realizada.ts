import { useQueryClient } from '@tanstack/react-query';

import { notificar } from '../../components/feedback/notificar';
import { mensagemDeErro } from '../../core/erros/mensagem-de-erro';
import { lembretesKeys } from '../lembretes/lembretes.api';
import { pacientesKeys } from '../pacientes/pacientes.keys';
import { pagamentosKeys } from '../pagamentos/pagamentos.api';
import { painelKeys } from '../painel/painel.api';
import { agendaKeys, desfazerConsultaRealizada } from './agenda.api';

/**
 * Heurística 3 (controle e liberdade): "Marcar como realizada" gera cobrança, então o aviso de sucesso traz
 * "Desfazer". Quem desfaz é a API, que recusa fora do prazo ou se a cobrança já foi movimentada; a tela
 * nunca reverte por conta própria.
 */
export function useDesfazerRealizada() {
  const queryClient = useQueryClient();

  async function atualizar() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: agendaKeys.todos }),
      queryClient.invalidateQueries({ queryKey: painelKeys.todos }),
      queryClient.invalidateQueries({ queryKey: pagamentosKeys.todos }),
      queryClient.invalidateQueries({ queryKey: lembretesKeys.todos }),
      queryClient.invalidateQueries({ queryKey: pacientesKeys.todos }),
    ]);
  }

  async function desfazer(id: string) {
    try {
      await desfazerConsultaRealizada(id);
      await atualizar();
      notificar.sucesso('Pronto: a sessão voltou a aguardar o registro.');
    } catch (erro) {
      notificar.erro(mensagemDeErro(erro, 'Não foi possível desfazer.'));
    }
  }

  /** Mostra o sucesso de "realizada" com a saída ao lado. */
  return (id: string) => notificar.sucessoComAcao('Sessão marcada como realizada.', 'Desfazer', () => void desfazer(id));
}

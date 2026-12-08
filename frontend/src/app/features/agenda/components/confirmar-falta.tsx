import { useQuery } from '@tanstack/react-query';

import { Confirmacao } from '../../../components/ui/dialogo';
import { agendaKeys, obterConfiguracaoAgenda } from '../agenda.api';

interface ConfirmarFaltaProps {
  aberto: boolean;
  aoMudar: (aberto: boolean) => void;
  paciente: string;
  carregando?: boolean;
  erro?: string;
  aoConfirmar: () => void;
}

/**
 * Prevenção de erro: a falta encerra a consulta para sempre e pode gerar cobrança, então pede confirmação
 * no Hoje e na consulta, com o mesmo texto. A cobrança só é citada quando a regra da agenda a liga.
 */
export function ConfirmarFalta({ aberto, aoMudar, paciente, carregando, erro, aoConfirmar }: ConfirmarFaltaProps) {
  const configuracao = useQuery({
    queryKey: agendaKeys.configuracao(),
    queryFn: ({ signal }) => obterConfiguracaoAgenda({ signal }),
    enabled: aberto,
  });
  const cobra = configuracao.data?.cobrarFalta === true;

  return (
    <Confirmacao
      aberto={aberto}
      aoMudar={aoMudar}
      titulo="Registrar falta?"
      descricao={`A sessão de ${paciente} fica registrada como falta e a consulta é encerrada; depois disso ela não pode ser reaberta.${cobra ? ' Pela regra da agenda, a falta gera a cobrança da sessão.' : ''}`}
      rotuloConfirmar="Registrar falta"
      rotuloCancelar="Voltar"
      carregando={carregando}
      aoConfirmar={aoConfirmar}
    >
      {erro ? (
        <p role="alert" className="text-sm text-danger-ink">
          {erro}
        </p>
      ) : null}
    </Confirmacao>
  );
}

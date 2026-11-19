import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { Controller, useForm } from 'react-hook-form';
import { z } from 'zod';
import { Aviso } from '../../components/feedback/aviso';
import { Botao } from '../../components/ui/botao';
import { AreaTexto, Campo, Entrada, OpcaoMarcavel, Selecao } from '../../components/ui/campo';
import { mensagemDeErro } from '../../core/erros/mensagem-de-erro';
import { SeletorPaciente } from '../pacientes/components/seletor-paciente';
import {
  enviarMensagemConversa,
  responderAdministrativamente,
  vincularPacienteConversa,
} from './whatsapp.api';
import { respostasAdministrativas } from './whatsapp.rotulos';

const identidadeSchema = z.object({
  pacienteId: z.string().min(1, 'Escolha o paciente.'),
  metodo: z.string().trim().min(1, 'Informe como conferiu a identidade.').max(120),
  evidencia: z.string().trim().min(1, 'Registre uma referência da conferência.').max(1000),
  canalIndependente: z.literal(true, {
    error: 'Confirme a verificação por outro canal ou presencialmente.',
  }),
});
export function ValidacaoIdentidade({
  id,
  aoSalvar,
}: {
  id: string;
  aoSalvar: () => Promise<void>;
}) {
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { errors },
  } = useForm<z.infer<typeof identidadeSchema>>({
    resolver: zodResolver(identidadeSchema),
    defaultValues: { pacienteId: '', metodo: '', evidencia: '' },
  });
  const salvar = useMutation({
    mutationFn: (v: z.infer<typeof identidadeSchema>) =>
      vincularPacienteConversa(id, v.pacienteId, v.metodo, v.evidencia),
    onSuccess: async () => {
      reset();
      await aoSalvar();
    },
  });
  return (
    <details className="rounded-md border border-line p-3">
      <summary className="cursor-pointer text-sm font-medium">
        Validar identidade e vincular paciente
      </summary>
      <form
        className="mt-3 grid gap-3"
        noValidate
        onSubmit={(evento) => void handleSubmit((v) => salvar.mutate(v))(evento)}
      >
        <p className="text-sm text-ink-muted">
          O telefone não comprova identidade. Confira por um canal previamente estabelecido ou
          presencialmente. Não registre documentos nem relatos nesta referência.
        </p>
        <Campo rotulo="Paciente" erro={errors.pacienteId?.message}>
          <Controller
            name="pacienteId"
            control={control}
            render={({ field }) => <SeletorPaciente valor={field.value} aoMudar={field.onChange} />}
          />
        </Campo>
        <Campo
          rotulo="Método de verificação"
          dica="Como você confirmou que é a própria pessoa. Escolha uma sugestão ou descreva."
          erro={errors.metodo?.message}
        >
          <Entrada
            maxLength={120}
            list="metodos-verificacao"
            placeholder="Ex.: ligação para o telefone do cadastro"
            {...register('metodo')}
          />
        </Campo>
        <datalist id="metodos-verificacao">
          <option value="Ligação para o telefone do cadastro" />
          <option value="Confirmação presencial na sessão" />
          <option value="Confirmação por videochamada" />
          <option value="Pergunta que só a pessoa saberia responder" />
        </datalist>
        <Campo
          rotulo="Referência da evidência"
          dica="Um registro curto para auditoria: quando e como foi. Não escreva conteúdo clínico."
          erro={errors.evidencia?.message}
        >
          <Entrada
            maxLength={1000}
            placeholder="Ex.: liguei em 19/11 às 14h e a pessoa confirmou o pedido"
            {...register('evidencia')}
          />
        </Campo>
        <OpcaoMarcavel
          rotulo="Conferi presencialmente ou por um canal independente deste WhatsApp"
          {...register('canalIndependente')}
        />
        {errors.canalIndependente ? (
          <p role="alert" className="text-sm text-danger-ink">
            {errors.canalIndependente.message}
          </p>
        ) : null}
        {salvar.error ? (
          <Aviso tom="perigo">
            {mensagemDeErro(salvar.error, 'Não foi possível validar. Confira e tente novamente.')}
          </Aviso>
        ) : null}
        <Botao type="submit" variante="secundario" carregando={salvar.isPending}>
          Validar identidade
        </Botao>
      </form>
    </details>
  );
}
const respostaSchema = z.object({
  resposta: z.enum([
    'SolicitacaoRecebida',
    'HorariosResposta',
    'RetomarAgenda',
    'ContatoPsicologo',
  ]),
});
export function RespostaAdministrativaForm({
  id,
  habilitado,
  aoSalvar,
}: {
  id: string;
  habilitado: boolean;
  aoSalvar: () => Promise<void>;
}) {
  const { register, handleSubmit } = useForm<z.infer<typeof respostaSchema>>({
    resolver: zodResolver(respostaSchema),
    defaultValues: { resposta: 'SolicitacaoRecebida' },
  });
  const enviar = useMutation({
    mutationFn: (v: z.infer<typeof respostaSchema>) => responderAdministrativamente(id, v.resposta),
    onSuccess: aoSalvar,
  });
  return (
    <form
      className="grid gap-3 border-t border-line pt-3"
      onSubmit={(evento) => void handleSubmit((v) => enviar.mutate(v))(evento)}
    >
      <Campo
        rotulo="Resposta administrativa"
        dica="O texto é preparado pelo consultório a partir da opção escolhida."
      >
        <Selecao disabled={!habilitado} {...register('resposta')}>
          {Object.entries(respostasAdministrativas).map(([valor, rotulo]) => (
            <option key={valor} value={valor}>
              {rotulo}
            </option>
          ))}
        </Selecao>
      </Campo>
      {!habilitado ? (
        <p className="text-sm text-ink-muted">Assuma este pedido de recepção para responder.</p>
      ) : null}
      {enviar.error ? (
        <Aviso tom="perigo">
          {mensagemDeErro(
            enviar.error,
            'Não foi possível enviar. Atualize a conversa e tente novamente.',
          )}
        </Aviso>
      ) : null}
      <Botao type="submit" disabled={!habilitado} carregando={enviar.isPending}>
        Enviar resposta administrativa
      </Botao>
    </form>
  );
}
const mensagemSchema = z.object({
  conteudo: z
    .string()
    .trim()
    .min(1, 'Escreva uma mensagem.')
    .max(4000, 'Use até 4.000 caracteres.'),
});
export function RespostaReservadaForm({
  id,
  aoSalvar,
}: {
  id: string;
  aoSalvar: () => Promise<void>;
}) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<z.infer<typeof mensagemSchema>>({
    resolver: zodResolver(mensagemSchema),
    defaultValues: { conteudo: '' },
  });
  const enviar = useMutation({
    mutationFn: (v: z.infer<typeof mensagemSchema>) => enviarMensagemConversa(id, v.conteudo),
    onSuccess: async () => {
      reset();
      await aoSalvar();
    },
  });
  return (
    <form
      className="grid gap-3 border-t border-line pt-3"
      onSubmit={(evento) => void handleSubmit((v) => enviar.mutate(v))(evento)}
    >
      <Campo
        rotulo="Resposta reservada"
        dica="Ao enviar, você assume a conversa. A mensagem fica reservada ao psicólogo nesta aplicação."
        erro={errors.conteudo?.message}
      >
        <AreaTexto rows={3} maxLength={4000} {...register('conteudo')} />
      </Campo>
      {enviar.error ? (
        <Aviso tom="perigo">
          {mensagemDeErro(enviar.error, 'Não foi possível enviar. Tente novamente.')}
        </Aviso>
      ) : null}
      <Botao type="submit" carregando={enviar.isPending}>
        Enviar mensagem reservada
      </Botao>
    </form>
  );
}

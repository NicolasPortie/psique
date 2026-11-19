import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { Aviso } from '../../components/feedback/aviso';
import { CarregandoPagina } from '../../components/feedback/esqueleto';
import { EstadoErro } from '../../components/feedback/estados';
import { notificar } from '../../components/feedback/notificar';
import { Secao } from '../../components/layout/pagina';
import { Botao } from '../../components/ui/botao';
import { AreaTexto, Campo, Entrada, OpcaoMarcavel } from '../../components/ui/campo';
import { Confirmacao } from '../../components/ui/dialogo';
import { usePermissoes } from '../../core/autenticacao/permissoes';
import { mensagemDeErro } from '../../core/erros/mensagem-de-erro';
import { listarTiposAtendimento } from '../agenda/agenda.api';
import { rotulosModalidade } from '../agenda/agenda.rotulos';
import { listarUsuarios, usuariosKeys } from '../usuarios/usuarios.api';
import {
  obterConfiguracaoAssistente,
  salvarConfiguracaoAssistente,
  restaurarConfiguracaoAssistente,
  whatsappKeys,
} from './whatsapp.api';

const schema = z
  .object({
    autoatendimentoAtivo: z.boolean(),
    recepcaoHumanaAtiva: z.boolean(),
    equipeRecepcaoIds: z.array(z.string()).max(100),
    tiposAtendimentoIds: z.array(z.string()).max(100),
    modalidades: z.array(z.enum(['Online', 'Presencial', 'Hibrido'])),
    complementoBoasVindas: z.string().max(500, 'Use até 500 caracteres.'),
    horariosRespostaHumana: z.string().max(300, 'Use até 300 caracteres.'),
    iaInterpretacaoAtiva: z.boolean(),
    limiteRequisicoesIa: z
      .number()
      .int()
      .min(1, 'Informe pelo menos 1 chamada.')
      .max(10000, 'Use até 10.000 chamadas.'),
  })
  .refine((v) => !v.recepcaoHumanaAtiva || v.equipeRecepcaoIds.length > 0, {
    path: ['equipeRecepcaoIds'],
    message: 'Escolha ao menos uma pessoa para a recepção.',
  });
type Formulario = z.infer<typeof schema>;

export function ConfiguracaoAssistente() {
  const cliente = useQueryClient();
  const { pode } = usePermissoes();
  const [confirmar, setConfirmar] = useState(false);
  const config = useQuery({
    queryKey: whatsappKeys.assistente(),
    queryFn: ({ signal }) => obterConfiguracaoAssistente({ signal }),
  });
  const equipe = useQuery({
    queryKey: usuariosKeys.lista(),
    queryFn: ({ signal }) => listarUsuarios({ signal }),
    enabled: pode('Equipe'),
  });
  const tipos = useQuery({
    queryKey: ['tipos-atendimento'],
    queryFn: ({ signal }) => listarTiposAtendimento({ signal }),
    enabled: pode('Agenda'),
  });
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isDirty },
  } = useForm<Formulario>({ resolver: zodResolver(schema) });
  useEffect(() => {
    if (config.data) reset(schema.parse(config.data));
  }, [config.data, reset]);
  const salvar = useMutation({
    mutationFn: salvarConfiguracaoAssistente,
    onSuccess: async (dados) => {
      cliente.setQueryData(whatsappKeys.assistente(), dados);
      reset(schema.parse(dados));
      await cliente.invalidateQueries({ queryKey: whatsappKeys.todos });
      notificar.sucesso('Preferências do assistente salvas.');
    },
  });
  const restaurar = useMutation({
    mutationFn: restaurarConfiguracaoAssistente,
    onSuccess: async (dados) => {
      cliente.setQueryData(whatsappKeys.assistente(), dados);
      reset(schema.parse(dados));
      setConfirmar(false);
      await cliente.invalidateQueries({ queryKey: whatsappKeys.todos });
      notificar.sucesso('Preferências padrão restauradas.');
    },
  });
  if (config.isPending) return <CarregandoPagina rotulo="Carregando o assistente…" />;
  if (config.error || !config.data)
    return (
      <EstadoErro
        titulo="Assistente indisponível"
        mensagem={mensagemDeErro(config.error, 'Tente novamente.')}
        aoTentarNovamente={() => void config.refetch()}
      />
    );
  const dados = config.data;
  return (
    <Secao
      titulo="Assistente administrativo"
      descricao="Defina as opções oferecidas no WhatsApp. As regras da agenda continuam valendo."
    >
      <form
        className="grid gap-6"
        noValidate
        onSubmit={(evento) => void handleSubmit((valores) => salvar.mutate(valores))(evento)}
      >
        <OpcaoMarcavel
          tipo="interruptor"
          rotulo="Autoatendimento ativo"
          descricao="O contato reservado com o psicólogo permanece disponível mesmo com o autoatendimento desligado."
          {...register('autoatendimentoAtivo')}
        />
        <OpcaoMarcavel
          tipo="interruptor"
          rotulo="Oferecer recepção humana"
          descricao="A opção só aparece quando há uma pessoa ativa e autorizada na equipe escolhida."
          {...register('recepcaoHumanaAtiva')}
        />
        <fieldset className="grid gap-2">
          <legend className="mb-2 text-sm font-medium">Equipe de recepção</legend>
          <p className="text-sm text-ink-muted">
            Escolha pessoas com permissão para conversas. O acesso é conferido ao salvar e a cada
            atendimento.
          </p>
          {equipe.isPending && pode('Equipe') ? <p role="status">Carregando a equipe…</p> : null}
          {equipe.error ? (
            <EstadoErro
              titulo="Equipe indisponível"
              mensagem="Tente carregar a equipe novamente."
              aoTentarNovamente={() => void equipe.refetch()}
            />
          ) : null}
          {!pode('Equipe') ? (
            <p className="text-sm text-ink-muted">
              Para alterar a equipe, peça acesso à gestão de pessoas do consultório.
            </p>
          ) : (
            equipe.data
              ?.filter(
                (p) => p.status === 'Ativo' && p.perfil !== 'Psicologo' && p.perfil !== 'Paciente',
              )
              .map((p) => (
                <OpcaoMarcavel
                  key={p.id}
                  rotulo={p.nomeCompleto}
                  value={p.id}
                  {...register('equipeRecepcaoIds')}
                />
              ))
          )}
          {errors.equipeRecepcaoIds ? (
            <p role="alert" className="text-sm text-danger-ink">
              {errors.equipeRecepcaoIds.message}
            </p>
          ) : null}
        </fieldset>
        <Campo
          rotulo="Horários de resposta humana e orientação fora do expediente"
          dica="Informe quando a equipe costuma responder, sem prometer retorno imediato."
          erro={errors.horariosRespostaHumana?.message}
        >
          <AreaTexto rows={3} maxLength={300} {...register('horariosRespostaHumana')} />
        </Campo>
        <fieldset className="grid gap-2">
          <legend className="mb-2 text-sm font-medium">Tipos de atendimento oferecidos</legend>
          <p className="text-sm text-ink-muted">
            Sem seleção, o assistente usa os tipos ativos da agenda.
          </p>
          {tipos.error ? (
            <EstadoErro
              titulo="Tipos indisponíveis"
              mensagem="Tente carregar os tipos novamente."
              aoTentarNovamente={() => void tipos.refetch()}
            />
          ) : null}
          {tipos.data
            ?.filter((t) => t.ativo)
            .map((t) => (
              <OpcaoMarcavel
                key={t.id}
                rotulo={t.nome}
                value={t.id}
                {...register('tiposAtendimentoIds')}
              />
            ))}
        </fieldset>
        <fieldset className="grid gap-2">
          <legend className="mb-2 text-sm font-medium">Modalidades oferecidas</legend>
          <p className="text-sm text-ink-muted">Sem seleção, valem as modalidades da agenda.</p>
          {(['Presencial', 'Online', 'Hibrido'] as const).map((m) => (
            <OpcaoMarcavel
              key={m}
              rotulo={rotulosModalidade[m]}
              value={m}
              {...register('modalidades')}
            />
          ))}
        </fieldset>
        <Campo
          rotulo="Complemento de boas-vindas (opcional)"
          dica="Até 500 caracteres. Os avisos de privacidade e limites do canal permanecem na apresentação."
          erro={errors.complementoBoasVindas?.message}
        >
          <AreaTexto rows={3} maxLength={500} {...register('complementoBoasVindas')} />
        </Campo>
        <fieldset className="grid gap-3">
          <legend className="mb-2 text-sm font-medium">Interpretação opcional por IA</legend>
          <p className="text-sm text-ink-muted">
            {dados.iaDisponivel
              ? 'IA disponível no servidor. A disponibilidade não confirma a conexão com o provedor.'
              : 'IA indisponível. O assistente continua funcionando com opções e comandos administrativos.'}
          </p>
          <OpcaoMarcavel
            tipo="interruptor"
            rotulo="Permitir interpretação de mensagens por IA"
            disabled={!dados.iaDisponivel}
            descricao="Quando necessário, a mensagem atual e a etapa administrativa são enviadas ao provedor externo. Mensagens livres permanecem reservadas ao psicólogo. A IA não realiza atendimento psicológico."
            {...register('iaInterpretacaoAtiva')}
          />
          <Campo
            rotulo="Limite de chamadas de IA por dia"
            dica="Entre 1 e 10.000 por conta. Ao atingir o limite, o fluxo administrativo local continua disponível."
            erro={errors.limiteRequisicoesIa?.message}
          >
            <Entrada
              type="number"
              min={1}
              max={10000}
              {...register('limiteRequisicoesIa', { valueAsNumber: true })}
            />
          </Campo>
        </fieldset>
        <section
          className="grid gap-2 rounded-lg border border-line bg-surface p-4"
          aria-label="Prévia salva"
        >
          <h3 className="font-semibold">Apresentação salva</h3>
          <p className="whitespace-pre-wrap break-words text-sm">{dados.previaMensagemInicial}</p>
          <p className="text-sm text-ink-muted">
            Caminhos: {dados.autoatendimentoAtivo ? 'agenda; ' : ''}
            {dados.recepcaoHumanaAtiva ? 'recepção quando disponível; ' : ''}contato reservado com o
            psicólogo. Salve para atualizar a prévia.
          </p>
        </section>
        {salvar.error || restaurar.error ? (
          <Aviso tom="perigo">
            {mensagemDeErro(
              salvar.error ?? restaurar.error,
              'Não foi possível salvar. Confira os campos e tente novamente.',
            )}
          </Aviso>
        ) : null}
        <div className="flex flex-wrap gap-2">
          <Botao
            type="submit"
            disabled={!isDirty || restaurar.isPending}
            carregando={salvar.isPending}
          >
            Salvar assistente
          </Botao>
          <Botao
            variante="secundario"
            disabled={salvar.isPending}
            onClick={() => setConfirmar(true)}
          >
            Restaurar padrão
          </Botao>
        </div>
      </form>
      <Confirmacao
        aberto={confirmar}
        aoMudar={setConfirmar}
        titulo="Restaurar preferências padrão?"
        descricao="As opções do assistente voltam ao padrão. Conversas, mensagens e pendências são preservadas."
        rotuloConfirmar="Restaurar padrão"
        carregando={restaurar.isPending}
        aoConfirmar={() => restaurar.mutate()}
      />
    </Secao>
  );
}

import { zodResolver } from '@hookform/resolvers/zod';
import { useEffect, useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router';
import { z } from 'zod';

import { Aviso } from '../../components/feedback/aviso';
import { Botao, BotaoLink } from '../../components/ui/botao';
import { Campo, Entrada, OpcaoMarcavel } from '../../components/ui/campo';
import { ErroApi } from '../../core/api/resposta-api';
import { configurarPrimeiroAcesso, recuperarAcessoLocal } from '../../core/autenticacao/autenticacao.service';
import { mensagemDeErro } from '../../core/erros/mensagem-de-erro';

declare global {
  interface Window {
    psiqueDesktop?: { obterTokenInstalacao: () => Promise<string> };
  }
}

const email = z.string().trim().email('Informe um e-mail válido.').max(180, 'Use até 180 caracteres no e-mail.');
const senha = z.string().min(8, 'Use pelo menos 8 caracteres.').max(200, 'Use até 200 caracteres na senha.');
const codigo = /^(?:[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{20}|(?:[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{4}-){4}[ABCDEFGHJKMNPQRSTUVWXYZ2-9]{4})$/i;

function criarSchema(configuracao: boolean) {
  return z.object({
    email,
    senha,
    confirmacao: z.string(),
    aceitouTermos: z.boolean(),
    codigoRecuperacao: z.string().trim(),
  }).superRefine((dados, contexto) => {
    if (dados.senha !== dados.confirmacao)
      contexto.addIssue({ code: 'custom', path: ['confirmacao'], message: 'As senhas não coincidem.' });
    if (configuracao && !dados.aceitouTermos)
      contexto.addIssue({ code: 'custom', path: ['aceitouTermos'], message: 'Aceite os termos para continuar.' });
    if (!configuracao && !codigo.test(dados.codigoRecuperacao))
      contexto.addIssue({ code: 'custom', path: ['codigoRecuperacao'], message: 'Informe o código de recuperação de 20 caracteres.' });
  });
}

type Formulario = z.infer<ReturnType<typeof criarSchema>>;

function ExibirCodigo({ valor, configuracao }: { valor: string; configuracao: boolean }) {
  const titulo = useRef<HTMLHeadingElement>(null);
  useEffect(() => titulo.current?.focus(), []);
  return (
    <div className="grid gap-5">
      <h1 ref={titulo} tabIndex={-1} className="text-2xl font-semibold">Guarde seu código de recuperação</h1>
      <p className="text-ink-muted">
        Guarde este código em um local seguro. Ele será exibido apenas agora e permite redefinir a senha do consultório.
      </p>
      <p className="break-words rounded-md border border-line p-3 font-mono font-semibold">{valor}</p>
      <BotaoLink to={configuracao ? '/painel' : '/login'} replace variante="primario">
        {configuracao ? 'Abrir consultório' : 'Voltar para entrar'}
      </BotaoLink>
    </div>
  );
}

export default function AcessoLocalPage({ etapa }: { etapa: 'configuracao' | 'recuperacao' }) {
  const configuracao = etapa === 'configuracao';
  const [erroApi, setErroApi] = useState('');
  const [jaConfigurado, setJaConfigurado] = useState(false);
  const [novoCodigo, setNovoCodigo] = useState('');
  const { register, handleSubmit, reset, formState: { errors, isSubmitting } } = useForm<Formulario>({
    resolver: zodResolver(criarSchema(configuracao)),
    defaultValues: { email: '', senha: '', confirmacao: '', aceitouTermos: false, codigoRecuperacao: '' },
  });

  async function enviar(dados: Formulario) {
    setErroApi('');
    try {
      if (configuracao) {
        const tokenInstalacao = await window.psiqueDesktop?.obterTokenInstalacao();
        if (!tokenInstalacao) throw new Error('Feche esta janela e abra a Psique pelo aplicativo instalado no Windows.');
        setNovoCodigo(await configurarPrimeiroAcesso({
          email: dados.email, senha: dados.senha, aceitouTermos: dados.aceitouTermos, tokenInstalacao,
        }));
      } else {
        setNovoCodigo(await recuperarAcessoLocal({
          email: dados.email, novaSenha: dados.senha, codigoRecuperacao: dados.codigoRecuperacao,
        }));
      }
      reset();
    } catch (erro) {
      if (configuracao && erro instanceof ErroApi && erro.status === 409) setJaConfigurado(true);
      setErroApi(mensagemDeErro(erro, 'Não foi possível concluir. Tente novamente.'));
    }
  }

  if (novoCodigo) return <ExibirCodigo valor={novoCodigo} configuracao={configuracao} />;
  return (
    <div className="acesso-formulario grid gap-6">
      <header className="grid gap-2">
        <h1 className="text-2xl font-semibold">{configuracao ? 'Configurar consultório' : 'Recuperar acesso'}</h1>
        <p className="text-ink-muted">
          {configuracao
            ? 'Crie a conta principal deste consultório. Os dados ficam neste computador.'
            : 'Use o código que você guardou ao configurar o consultório ou redefinir a senha.'}
        </p>
      </header>
      <form className="grid gap-4" noValidate onSubmit={(evento) => void handleSubmit(enviar)(evento)}>
        <Campo rotulo="E-mail" erro={errors.email?.message}>
          <Entrada type="email" autoComplete="email" {...register('email')} />
        </Campo>
        {!configuracao && (
          <Campo rotulo="Código de recuperação" erro={errors.codigoRecuperacao?.message}>
            <Entrada autoComplete="off" spellCheck={false} maxLength={24} {...register('codigoRecuperacao')} />
          </Campo>
        )}
        <Campo rotulo={configuracao ? 'Senha' : 'Nova senha'} dica="Pelo menos 8 caracteres." erro={errors.senha?.message}>
          <Entrada type="password" autoComplete="new-password" {...register('senha')} />
        </Campo>
        <Campo rotulo="Confirmar senha" erro={errors.confirmacao?.message}>
          <Entrada type="password" autoComplete="new-password" {...register('confirmacao')} />
        </Campo>
        {configuracao && (
          <div className="grid gap-2">
            <OpcaoMarcavel
              rotulo={<span>Aceito os <Link to="/termos">termos de uso</Link> e li a <Link to="/privacidade">política de privacidade</Link>.</span>}
              {...register('aceitouTermos')}
              aria-invalid={Boolean(errors.aceitouTermos)}
            />
            {errors.aceitouTermos?.message && <Aviso tom="perigo">{errors.aceitouTermos.message}</Aviso>}
          </div>
        )}
        {erroApi && <Aviso tom="perigo">{erroApi}</Aviso>}
        {!jaConfigurado && (
          <Botao type="submit" variante="primario" tamanho="grande" carregando={isSubmitting}>
            {configuracao ? 'Configurar consultório' : 'Redefinir senha'}
          </Botao>
        )}
      </form>
      {(!configuracao || jaConfigurado) && <Link to="/login">Voltar para entrar</Link>}
    </div>
  );
}

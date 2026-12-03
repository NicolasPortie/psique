import { useLoaderData } from 'react-router';

import type { Implantacao } from '../../core/autenticacao/autenticacao.service';
import AcessoLocalPage from './acesso-local-page';
import LoginPage from './login-page';
import RecuperarSenhaPage from './recuperar-senha-page';

export default function EntradaPublica({ recuperacao = false }: { recuperacao?: boolean }) {
  const { modo } = useLoaderData<Implantacao>();
  const local = modo === 'Local';
  if (!recuperacao) return <LoginPage local={local} />;
  return local ? <AcessoLocalPage etapa="recuperacao" /> : <RecuperarSenhaPage />;
}

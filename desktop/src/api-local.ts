import { spawn, type ChildProcessWithoutNullStreams } from 'node:child_process';
import { dirname } from 'node:path';
import { createInterface } from 'node:readline';
import { setTimeout as aguardar } from 'node:timers/promises';

import type { Segredos } from './segredos';

const INSTRUCOES_BANCO = 'Verifique se o SQL Server Express LocalDB está instalado para esta conta do Windows. Instale o componente LocalDB pelo instalador oficial da Microsoft e abra a Psique novamente.';

export function iniciarApi(executavel: string, pastaFrontend: string, pastaDados: string, segredos: Segredos, token: string) {
  const processo = spawn(executavel, [], {
    cwd: dirname(executavel),
    windowsHide: true,
    stdio: 'pipe',
    env: {
      ...process.env,
      DOTNET_ENVIRONMENT: 'Production',
      ASPNETCORE_ENVIRONMENT: 'Production',
      Implantacao__Modo: 'Local',
      Implantacao__PastaFrontend: pastaFrontend,
      Implantacao__PastaDados: pastaDados,
      Implantacao__TokenInstalacao: token,
      ConnectionStrings__DefaultConnection: 'Server=(localdb)\\MSSQLLocalDB;Database=PsiqueDesktop;Integrated Security=true;TrustServerCertificate=true',
      ConnectionStrings__Redis: '',
      Jwt__Chave: segredos.jwt,
      Seguranca__ChaveHashDados: segredos.hash,
    },
  });
  processo.stderr.resume();
  processo.stdin.on('error', () => { /* O processo pode fechar o pipe durante o encerramento. */ });
  const encerrou = new Promise<void>((resolver) => {
    processo.once('close', () => resolver());
  });
  const origem = aguardarOrigem(processo, encerrou);
  return { processo, origem, encerrou };
}

async function aguardarOrigem(processo: ChildProcessWithoutNullStreams, encerrou: Promise<void>) {
  const prazo = AbortSignal.timeout(120_000);
  const linhas = createInterface({ input: processo.stdout });
  const origem = new Promise<string>((resolver, rejeitar) => {
    linhas.on('line', (linha) => {
      const resultado = /^PSIQUE_LOCAL_URL=(http:\/\/127\.0\.0\.1:[1-9][0-9]{0,4})$/.exec(linha);
      if (resultado) resolver(resultado[1]);
    });
    processo.once('error', () => rejeitar(new Error('A API da Psique não pôde ser executada. Reinstale o aplicativo e tente novamente.')));
    void encerrou.then(() => rejeitar(new Error(INSTRUCOES_BANCO)));
    prazo.addEventListener('abort', () => rejeitar(new Error(`O serviço demorou para iniciar. ${INSTRUCOES_BANCO}`)), { once: true });
  });

  try {
    const endereco = await origem;
    while (!prazo.aborted && processo.exitCode === null && processo.signalCode === null) {
      const resposta = await fetch(`${endereco}/api/v1/saude`, {
        redirect: 'error',
        signal: AbortSignal.any([prazo, AbortSignal.timeout(2_000)]),
      }).catch(() => null);
      if (resposta?.ok && (await resposta.json().catch(() => null))?.status === 'Disponivel') return endereco;
      await aguardar(500);
    }
    throw new Error(`A Psique não conseguiu acessar o banco. ${INSTRUCOES_BANCO}`);
  } finally {
    linhas.close();
    processo.stdout.resume();
  }
}

export async function encerrarApi(api: ReturnType<typeof iniciarApi>) {
  const { processo, encerrou } = api;
  processo.stdin.end();
  const saiu = await Promise.race([encerrou.then(() => true), aguardar(5_000, false, { ref: false })]);
  if (!saiu) {
    processo.kill();
    await encerrou;
  }
}

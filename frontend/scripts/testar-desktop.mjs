import assert from 'node:assert/strict';
import { execFileSync, spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFile, readdir } from 'node:fs/promises';
import { once } from 'node:events';
import { dirname, join } from 'node:path';
import { _electron as electron } from 'playwright';

const executavel = process.env.PSIQUE_DESKTOP_EXE;
const instalador = process.env.PSIQUE_DESKTOP_INSTALADOR;
assert.ok(process.platform === 'win32' && executavel && instalador,
  'Use um Windows descartável com LocalDB e informe PSIQUE_DESKTOP_EXE e PSIQUE_DESKTOP_INSTALADOR.');

const instalar = () => execFileSync(instalador, ['/S', `/D=${dirname(executavel)}`], { timeout: 120_000 });
const dados = join(process.env.APPDATA, 'Psique', 'consultorio');
const email = 'desktop@psique.test';
const senha = 'senha-inicial-de-teste';
const novaSenha = 'senha-recuperada-de-teste';

async function abrir(titulo, executar) {
  const app = await electron.launch({ executablePath: executavel, timeout: 140_000 });
  let origem;
  try {
    const janela = await app.firstWindow({ timeout: 140_000 });
    await janela.getByRole('heading', { name: titulo, exact: true }).waitFor();
    origem = new URL(janela.url()).origin;
    assert.match(origem, /^http:\/\/127\.0\.0\.1:\d+$/);
    await executar(janela, origem, app);
  } finally {
    await app.close();
    if (origem) {
      await assert.rejects(fetch(`${origem}/api/v1/saude`, { signal: AbortSignal.timeout(3_000) }));
    }
  }
}

async function obterAssinaturasDosSegredos() {
  const pastaChaves = join(dados, 'chaves-protecao');
  const chaves = (await readdir(pastaChaves)).filter(nome => nome.endsWith('.xml')).sort();
  assert.ok(chaves.length > 0);
  const arquivos = [join(dados, 'segredos.dpapi'), ...chaves.map(nome => join(pastaChaves, nome))];
  return await Promise.all(arquivos.map(async arquivo =>
    createHash('sha256').update(await readFile(arquivo)).digest('hex')));
}

async function postar(origem, rota, dados) {
  return await fetch(`${origem}/api/v1/autenticacao/${rota}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(dados),
  });
}

instalar();
let codigo;
await abrir('Configurar consultório', async (janela, origem, app) => {
  const segunda = spawn(executavel, [], { windowsHide: true });
  const [saida] = await Promise.race([
    once(segunda, 'exit'),
    new Promise((_, rejeitar) => setTimeout(() => rejeitar(new Error('A segunda instância não encerrou.')), 15_000).unref()),
  ]);
  assert.equal(saida, 0);
  assert.equal(app.windows().length, 1);
  const porta = new URL(origem).port;
  const conexoes = execFileSync('netstat.exe', ['-ano', '-p', 'tcp'], { encoding: 'utf8' });
  const ouvintes = conexoes.split(/\r?\n/).filter(linha =>
    new RegExp(`:${porta}\\s+\\S+\\s+LISTENING\\s`).test(linha));
  assert.equal(ouvintes.length, 1);
  assert.match(ouvintes[0], /\s127\.0\.0\.1:/);
  assert.equal((await fetch(`${origem}/api/v1/saude`, { headers: { Origin: 'http://origem-invalida.test' } })).status, 403);
  assert.equal((await fetch(`${origem}/api/v1/desconhecida`)).status, 404);
  assert.equal((await fetch(`${origem}/api`)).status, 404);

  await janela.getByLabel('E-mail').fill(email);
  await janela.getByLabel('Senha', { exact: true }).fill(senha);
  await janela.getByLabel('Confirmar senha').fill(senha);
  assert.equal(await janela.getByRole('checkbox').count(), 0);
  await janela.getByRole('button', { name: 'Configurar consultório' }).click();
  await janela.getByRole('heading', { name: 'Guarde seu código de recuperação' }).waitFor();
  codigo = await janela.getByText(/^(?:[A-Z2-9]{4}-){4}[A-Z2-9]{4}$/).textContent();
  assert.ok(codigo);
});

const originais = await obterAssinaturasDosSegredos();
instalar();
await abrir('Acessar meu consultório', async (janela, origem) => {
  assert.deepEqual(await obterAssinaturasDosSegredos(), originais, 'A reinstalação alterou os segredos ou o chaveiro.');
  const login = await postar(origem, 'login', { email, senha });
  assert.equal(login.status, 200);
  const { dados: sessao } = await login.json();
  const refresh = login.headers.getSetCookie().find(cookie => cookie.startsWith('psique.refresh_token='));
  assert.ok(refresh);
  await janela.getByRole('link', { name: 'Esqueci minha senha' }).click();
  await janela.getByLabel('E-mail').fill(email);
  await janela.getByLabel('Código de recuperação').fill(codigo);
  await janela.getByLabel('Nova senha').fill(novaSenha);
  await janela.getByLabel('Confirmar senha').fill(novaSenha);
  await janela.getByRole('button', { name: 'Redefinir senha' }).click();
  await janela.getByRole('heading', { name: 'Guarde seu código de recuperação' }).waitFor();
  const repetido = await postar(origem, 'recuperacao-local', { email, codigoRecuperacao: codigo, novaSenha });
  assert.equal(repetido.status, 400);
  assert.equal((await postar(origem, 'login', { email, senha })).status, 401);
  assert.equal((await postar(origem, 'login', { email, senha: novaSenha })).status, 200);
  const renovacao = await fetch(`${origem}/api/v1/autenticacao/token/renovar`, {
    method: 'POST',
    headers: { Cookie: refresh.split(';')[0] },
  });
  assert.equal(renovacao.status, 401);
  const acessoAntigo = await fetch(`${origem}/api/v1/pacientes`, {
    headers: { Authorization: `Bearer ${sessao.accessToken}` },
  });
  assert.equal(acessoAntigo.status, 401);
});
console.log('Instalação, segunda instância, loopback, recuperação, revogação, reinstalação e encerramento verificados.');

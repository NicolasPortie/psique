import { app, BrowserWindow, dialog, ipcMain } from 'electron';
import { randomBytes } from 'node:crypto';
import { join } from 'node:path';

import { encerrarApi, iniciarApi } from './api-local';
import { carregarSegredos } from './segredos';

app.setName('Psique');
app.setAppUserModelId('br.com.psique.desktop');

let janela: BrowserWindow | undefined;
let api: ReturnType<typeof iniciarApi> | undefined;
let encerrando = false;

async function abrirPsique() {
  if (process.platform !== 'win32') {
    throw new Error('O modo Local requer Windows e SQL Server Express LocalDB.');
  }

  const pastaDados = join(app.getPath('userData'), 'consultorio');
  const segredos = carregarSegredos(pastaDados);
  const token = randomBytes(32).toString('hex');
  const pastaApi = app.isPackaged ? join(process.resourcesPath, 'api') : join(__dirname, '..', 'publish', 'api');
  const pastaFrontend = app.isPackaged ? join(process.resourcesPath, 'frontend') : join(__dirname, '..', '..', 'frontend', 'dist');

  const processo = iniciarApi(join(pastaApi, 'Psique.Api.exe'), pastaFrontend, pastaDados, segredos, token);
  api = processo;
  const origem = await processo.origem;
  if (encerrando) return;

  const pertenceAoApp = (endereco: string) => URL.canParse(endereco) && new URL(endereco).origin === origem;
  janela = new BrowserWindow({
    width: 1280,
    height: 900,
    minWidth: 360,
    minHeight: 600,
    show: false,
    autoHideMenuBar: true,
    webPreferences: {
      preload: join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
      devTools: !app.isPackaged,
      partition: 'psique-local',
    },
  });

  const conteudo = janela.webContents;
  conteudo.session.setPermissionRequestHandler((_conteudo, _permissao, responder) => responder(false));
  conteudo.session.setPermissionCheckHandler(() => false);
  conteudo.session.webRequest.onBeforeRequest((detalhes, responder) => {
    responder({ cancel: !pertenceAoApp(detalhes.url) && !detalhes.url.startsWith('data:') });
  });
  conteudo.setWindowOpenHandler(() => ({ action: 'deny' }));
  conteudo.on('will-frame-navigate', (evento) => {
    if (!pertenceAoApp(evento.url)) evento.preventDefault();
  });
  conteudo.on('will-redirect', (evento) => {
    if (!pertenceAoApp(evento.url)) evento.preventDefault();
  });

  ipcMain.handle('psique:token-instalacao', (evento) => {
    const frame = evento.senderFrame;
    if (evento.sender !== conteudo || !frame || frame !== conteudo.mainFrame || !pertenceAoApp(frame.url) ||
      new URL(frame.url).pathname !== '/primeiro-acesso') {
      throw new Error('Solicitação indisponível fora da tela de primeiro acesso.');
    }
    return token;
  });

  janela.on('closed', () => {
    ipcMain.removeHandler('psique:token-instalacao');
    janela = undefined;
  });
  void processo.encerrou.then(() => {
    if (encerrando) return;
    dialog.showErrorBox('A Psique foi interrompida', 'O serviço local encerrou. Abra a Psique novamente. Se o problema continuar, verifique o SQL Server Express LocalDB.');
    app.quit();
  });
  await janela.loadURL(origem);
  janela?.show();
}

if (!app.requestSingleInstanceLock()) {
  app.quit();
} else {
  app.on('second-instance', () => {
    if (janela?.isMinimized()) janela.restore();
    janela?.focus();
  });
  app.on('window-all-closed', () => app.quit());
  app.on('before-quit', (evento) => {
    if (!api) return;
    evento.preventDefault();
    if (encerrando) return;
    encerrando = true;
    void encerrarApi(api).finally(() => {
      api = undefined;
      app.quit();
    });
  });
  void app.whenReady().then(abrirPsique).catch((erro: unknown) => {
    if (encerrando) return;
    dialog.showErrorBox('Não foi possível abrir a Psique',
      erro instanceof Error ? erro.message : 'Feche a Psique e tente abrir novamente.');
    app.quit();
  });
}

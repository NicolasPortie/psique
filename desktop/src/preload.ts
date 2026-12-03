import { contextBridge, ipcRenderer } from 'electron';

if (process.isMainFrame) {
  contextBridge.exposeInMainWorld('psiqueDesktop', {
    obterTokenInstalacao: () => ipcRenderer.invoke('psique:token-instalacao') as Promise<string>,
  });
}

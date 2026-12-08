import { toast } from 'sonner';

/**
 * Confirmações passageiras. Sucesso e erro de ações pontuais usam toast;
 * erros de formulário e de carregamento ficam em linha, junto do conteúdo.
 */
export const notificar = {
  sucesso: (mensagem: string) => toast.success(mensagem),
  /** Sucesso com uma saída: a ação inversa fica no próprio aviso, por alguns segundos. */
  sucessoComAcao: (mensagem: string, rotulo: string, aoClicar: () => void) =>
    toast.success(mensagem, { duration: 10_000, action: { label: rotulo, onClick: aoClicar } }),
  erro: (mensagem: string) => toast.error(mensagem),
  info: (mensagem: string) => toast(mensagem),
};

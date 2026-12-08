import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import type { PainelConsulta } from '../painel.types';
import { SessoesSemDesfecho } from './sessoes-sem-desfecho';

const notificar = vi.hoisted(() => ({ sucesso: vi.fn(), erro: vi.fn(), info: vi.fn(), sucessoComAcao: vi.fn<(mensagem: string, rotulo: string, aoClicar: () => void) => void>() }));
vi.mock('../../../components/feedback/notificar', () => ({ notificar }));

const consulta: PainelConsulta = {
  id: 'c1', pacienteId: 'p1', paciente: 'Ana Silva', inicioEm: '2026-10-30T12:00:00Z', fimEm: '2026-10-30T12:50:00Z',
  tipoAtendimento: 'Sessão', modalidade: 'Presencial', status: 'Confirmada', linkOnline: null,
};

function renderizar() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(<QueryClientProvider client={client}><MemoryRouter><SessoesSemDesfecho consultas={[consulta]} /></MemoryRouter></QueryClientProvider>);
}

describe('sessões para fechar: Desfazer', () => {
  afterEach(() => { vi.unstubAllGlobals(); vi.clearAllMocks(); });

  it('marcar como realizada oferece Desfazer, e desfazer pede à API para reabrir', async () => {
    const chamadas: { url: string; metodo: string }[] = [];
    vi.stubGlobal('fetch', vi.fn((url: string, init?: RequestInit) => {
      chamadas.push({ url, metodo: init?.method ?? 'GET' });
      return Promise.resolve(Response.json({ sucesso: true, dados: { ...consulta, status: 'Realizada' } }));
    }));
    renderizar();

    await userEvent.click(screen.getByRole('button', { name: 'Marcar sessão de Ana Silva como realizada' }));

    await waitFor(() => expect(notificar.sucessoComAcao).toHaveBeenCalledWith('Sessão marcada como realizada.', 'Desfazer', expect.any(Function)));
    expect(chamadas.find((c) => c.url.endsWith('/consultas/c1/status'))?.metodo).toBe('PATCH');

    notificar.sucessoComAcao.mock.calls[0]?.[2]();

    await waitFor(() => expect(notificar.sucesso).toHaveBeenCalledWith('Pronto: a sessão voltou a aguardar o registro.'));
    expect(chamadas.find((c) => c.url.endsWith('/consultas/c1/desfazer-realizada'))?.metodo).toBe('POST');
  });

  it('se a API recusar o desfazer, mostra o motivo e não finge que reabriu', async () => {
    vi.stubGlobal('fetch', vi.fn((url: string) => Promise.resolve(url.endsWith('/desfazer-realizada')
      ? Response.json({ sucesso: false, mensagem: 'O prazo para desfazer já passou. A sessão continua como realizada.' }, { status: 422 })
      : Response.json({ sucesso: true, dados: { ...consulta, status: 'Realizada' } }))));
    renderizar();
    await userEvent.click(screen.getByRole('button', { name: 'Marcar sessão de Ana Silva como realizada' }));
    await waitFor(() => expect(notificar.sucessoComAcao).toHaveBeenCalled());

    notificar.sucessoComAcao.mock.calls[0]?.[2]();

    await waitFor(() => expect(notificar.erro).toHaveBeenCalledWith('O prazo para desfazer já passou. A sessão continua como realizada.'));
    expect(notificar.sucesso).not.toHaveBeenCalledWith('Pronto: a sessão voltou a aguardar o registro.');
  });
});

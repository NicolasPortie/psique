import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, Link, RouterProvider } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import FormularioPacientePage from './formulario-paciente-page';

function renderNovo() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } });
  const router = createMemoryRouter(
    [
      {
        path: '/pacientes/novo',
        element: (
          <>
            <Link to="/pacientes">Ir para pacientes</Link>
            <FormularioPacientePage />
          </>
        ),
      },
      { path: '/pacientes/:id', element: <p>Ficha aberta</p> },
      { path: '/pacientes', element: <p>Lista de pacientes</p> },
    ],
    { initialEntries: ['/pacientes/novo'] },
  );
  return render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
}

describe('FormularioPacientePage', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('bloqueia o envio com nome inválido e orienta o preenchimento', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);
    renderNovo();

    await userEvent.click(screen.getByRole('button', { name: 'Salvar paciente' }));

    expect(await screen.findByText('Informe o nome completo do paciente.')).toBeVisible();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('aplica máscara de telefone e CPF enquanto a pessoa digita', async () => {
    renderNovo();

    await userEvent.type(screen.getByLabelText(/WhatsApp/), '11987654321');
    await userEvent.type(screen.getByLabelText(/CPF/), '12345678900');

    expect(screen.getByLabelText(/WhatsApp/)).toHaveValue('(11) 98765-4321');
    expect(screen.getByLabelText(/CPF/)).toHaveValue('123.456.789-00');
  });

  it('permite adicionar e remover contatos adicionais', async () => {
    renderNovo();

    await userEvent.click(screen.getByRole('button', { name: 'Adicionar contato' }));
    expect(screen.getByLabelText('Telefone ou e-mail do contato 1')).toBeVisible();

    await userEvent.click(screen.getByRole('button', { name: 'Remover contato 1' }));
    expect(screen.queryByLabelText('Telefone ou e-mail do contato 1')).not.toBeInTheDocument();
  });

  it('salva e abre a ficha do paciente criado', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: () => Promise.resolve({ sucesso: true, dados: { id: 'novo-id', nomeCompleto: 'Beatriz Souza', contatosAdicionais: [] } }),
      }),
    );
    renderNovo();

    await userEvent.type(screen.getByLabelText('Nome completo'), 'Beatriz Souza');
    await userEvent.click(screen.getByRole('button', { name: 'Salvar paciente' }));

    expect(await screen.findByText('Ficha aberta')).toBeVisible();
  });
  it('pergunta antes de sair com alterações não salvas e permite continuar editando', async () => {
    const user = userEvent.setup();
    renderNovo();

    await user.type(await screen.findByLabelText('Nome completo'), 'Paciente Rascunho');
    await user.click(screen.getByRole('link', { name: 'Ir para pacientes' }));

    expect(await screen.findByRole('alertdialog', { name: 'Sair sem salvar?' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Continuar editando' }));
    expect(screen.getByLabelText('Nome completo')).toHaveValue('Paciente Rascunho');

    await user.click(screen.getByRole('link', { name: 'Ir para pacientes' }));
    await user.click(await screen.findByRole('button', { name: 'Sair sem salvar' }));
    expect(await screen.findByText('Lista de pacientes')).toBeInTheDocument();
  });
});

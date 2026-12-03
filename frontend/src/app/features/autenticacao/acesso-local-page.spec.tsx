import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';

import AcessoLocalPage from './acesso-local-page';
import { configurarPrimeiroAcesso, recuperarAcessoLocal } from '../../core/autenticacao/autenticacao.service';

vi.mock('../../core/autenticacao/autenticacao.service', () => ({
  configurarPrimeiroAcesso: vi.fn(),
  recuperarAcessoLocal: vi.fn(),
}));

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe('acesso local', () => {
  it('valida os campos e só solicita o token do aplicativo ao enviar', async () => {
    const usuario = userEvent.setup();
    const token = 'a'.repeat(64);
    const obterTokenInstalacao = vi.fn().mockResolvedValue(token);
    vi.stubGlobal('psiqueDesktop', { obterTokenInstalacao });
    vi.mocked(configurarPrimeiroAcesso).mockResolvedValue('ABCD-EFGH-JKMN-PQRS-TUVW');
    render(<MemoryRouter><AcessoLocalPage etapa="configuracao" /></MemoryRouter>);

    await usuario.click(screen.getByRole('button', { name: 'Configurar consultório' }));
    expect(obterTokenInstalacao).not.toHaveBeenCalled();
    await usuario.type(screen.getByLabelText('E-mail'), 'psicologa@exemplo.test');
    await usuario.type(screen.getByLabelText('Senha', { exact: true }), 'senha-local');
    await usuario.type(screen.getByLabelText('Confirmar senha'), 'senha-local');
    await usuario.click(screen.getByRole('checkbox'));
    await usuario.tab();
    await usuario.tab();
    await usuario.tab();
    expect(screen.getByRole('button', { name: 'Configurar consultório' })).toHaveFocus();
    await usuario.keyboard('{Enter}');

    const titulo = await screen.findByRole('heading', { name: 'Guarde seu código de recuperação' });
    expect(titulo).toHaveFocus();
    expect(configurarPrimeiroAcesso).toHaveBeenCalledWith({
      email: 'psicologa@exemplo.test', senha: 'senha-local', aceitouTermos: true, tokenInstalacao: token,
    });
    expect(screen.getByText('ABCD-EFGH-JKMN-PQRS-TUVW')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir consultório' })).toHaveAttribute('href', '/painel');
  });

  it('exibe erros de recuperação e permite repetir o envio', async () => {
    const usuario = userEvent.setup();
    vi.mocked(recuperarAcessoLocal).mockRejectedValueOnce(new Error('E-mail ou código de recuperação inválidos.'));
    vi.mocked(recuperarAcessoLocal).mockResolvedValueOnce('WXYZ-ABCD-EFGH-JKMN-PQRS');
    render(<MemoryRouter><AcessoLocalPage etapa="recuperacao" /></MemoryRouter>);
    await usuario.type(screen.getByLabelText('E-mail'), 'psicologa@exemplo.test');
    await usuario.type(screen.getByLabelText('Código de recuperação'), 'ABCD-EFGH-JKMN-PQRS-TUVW');
    await usuario.type(screen.getByLabelText('Nova senha'), 'senha-local');
    await usuario.type(screen.getByLabelText('Confirmar senha'), 'senha-local');
    await usuario.click(screen.getByRole('button', { name: 'Redefinir senha' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('E-mail ou código de recuperação inválidos.');
    await usuario.click(screen.getByRole('button', { name: 'Redefinir senha' }));
    expect(await screen.findByText('WXYZ-ABCD-EFGH-JKMN-PQRS')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Voltar para entrar' })).toHaveAttribute('href', '/login');
  });
});

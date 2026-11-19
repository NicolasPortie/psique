import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ConfiguracaoAssistente } from './configuracao-assistente';
import WhatsAppConversasPage from './whatsapp-conversas-page';
import * as api from './whatsapp.api';
import { notificar } from '../../components/feedback/notificar';

const perfil = vi.hoisted(() => ({ clinico: true }));
vi.mock('../../core/autenticacao/permissoes', () => ({
  usePermissoes: () => ({
    acessoClinico: perfil.clinico,
    pode: () => true,
    usuario: { id: 'ator' },
  }),
}));
vi.mock('../../components/feedback/notificar', () => ({
  notificar: { sucesso: vi.fn(), erro: vi.fn() },
}));
vi.mock('../usuarios/usuarios.api', () => ({
  listarUsuarios: () => Promise.resolve([]),
  usuariosKeys: { lista: () => ['usuarios'] },
}));
vi.mock('../agenda/agenda.api', () => ({ listarTiposAtendimento: () => Promise.resolve([]) }));
vi.mock('./whatsapp.api', async (importar) => ({
  ...(await importar<typeof api>()),
  obterConfiguracaoAssistente: vi.fn(),
  salvarConfiguracaoAssistente: vi.fn(),
  restaurarConfiguracaoAssistente: vi.fn(),
  obterConversaReservada: vi.fn(),
  obterConversaWhatsApp: vi.fn(),
  listarSolicitacoes: vi.fn(),
  listarConversasWhatsApp: vi.fn(),
  listarConversasReservadas: vi.fn(),
}));
const config: api.ConfiguracaoAssistente = {
  autoatendimentoAtivo: true,
  recepcaoHumanaAtiva: false,
  equipeRecepcaoIds: [],
  complementoBoasVindas: '',
  horariosRespostaHumana: '',
  tiposAtendimentoIds: [],
  modalidades: [],
  iaInterpretacaoAtiva: false,
  iaDisponivel: false,
  limiteRequisicoesIa: 100,
  previaMensagemInicial: 'Apresentação obrigatória salva.',
  versaoFluxo: 2,
};
function montar(elemento: React.ReactNode, rota = '/conversas') {
  const cliente = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });
  render(
    <QueryClientProvider client={cliente}>
      <MemoryRouter initialEntries={[rota]}>{elemento}</MemoryRouter>
    </QueryClientProvider>,
  );
  return cliente;
}
beforeEach(() => {
  vi.clearAllMocks();
  perfil.clinico = true;
  vi.mocked(api.obterConfiguracaoAssistente).mockResolvedValue(config);
  vi.mocked(api.listarSolicitacoes).mockResolvedValue([]);
  vi.mocked(api.listarConversasWhatsApp).mockResolvedValue({
    itens: [],
    pagina: 1,
    tamanhoPagina: 100,
    total: 0,
  });
});
it('mantém a caixa reservada independente do destino e encerramento administrativos', async () => {
  vi.mocked(api.listarConversasReservadas).mockResolvedValue({
    itens: [{ id: 'reservada', telefone: '5511999999999', destino: 'Recepcao', status: 'Finalizada', pendenciaReservadaEm: '2026-11-03T00:00:00Z' } as api.ConversaLista],
    pagina: 1, tamanhoPagina: 20, total: 1,
  });
  montar(<WhatsAppConversasPage reservada />, '/conversas/reservadas');
  expect(await screen.findByText('Aguardando psicólogo')).toBeVisible();
  expect(api.listarConversasReservadas).toHaveBeenCalled();
  expect(api.listarSolicitacoes).not.toHaveBeenCalled();
  expect(api.listarConversasWhatsApp).not.toHaveBeenCalled();
});
describe('Configuração do assistente', () => {
  it('mantém modo local, indisponibilidade honesta de IA e prévia do servidor', async () => {
    montar(<ConfiguracaoAssistente />);
    expect(await screen.findByText(/IA indisponível/)).toBeVisible();
    expect(screen.getByRole('switch', { name: /Permitir interpretação/ })).toBeDisabled();
    expect(screen.getByText(config.previaMensagemInicial)).toBeVisible();
    expect(screen.queryByLabelText(/chave|modelo/i)).not.toBeInTheDocument();
  });
  it('preserva campos e informa falha sem anunciar sucesso', async () => {
    vi.mocked(api.salvarConfiguracaoAssistente).mockRejectedValue(
      new Error('Não foi possível salvar. Tente novamente.'),
    );
    const user = userEvent.setup();
    montar(<ConfiguracaoAssistente />);
    const campo = await screen.findByLabelText('Complemento de boas-vindas (opcional)');
    await user.type(campo, 'Resposta humana conforme disponibilidade.');
    await user.click(screen.getByRole('button', { name: 'Salvar assistente' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Não foi possível salvar');
    expect(campo).toHaveValue('Resposta humana conforme disponibilidade.');
    expect(notificar.sucesso).not.toHaveBeenCalled();
  });
  it('restaura preferências somente depois da confirmação da consequência', async () => {
    vi.mocked(api.restaurarConfiguracaoAssistente).mockResolvedValue(config);
    const user = userEvent.setup();
    montar(<ConfiguracaoAssistente />);
    await user.click(await screen.findByRole('button', { name: 'Restaurar padrão' }));
    expect(api.restaurarConfiguracaoAssistente).not.toHaveBeenCalled();
    const dialogo = screen.getByRole('alertdialog');
    expect(dialogo).toHaveTextContent('Conversas, mensagens e pendências são preservadas.');
    await user.click(screen.getAllByRole('button', { name: 'Restaurar padrão' }).at(-1)!);
    await waitFor(() => expect(api.restaurarConfiguracaoAssistente).toHaveBeenCalledOnce());
  });
});
it('recusa a rota reservada para recepção antes de consultar ou guardar mensagens', () => {
  perfil.clinico = false;
  const cliente = montar(
    <WhatsAppConversasPage reservada />,
    '/conversas/reservadas?conversa=privada',
  );
  expect(screen.getByText(/Mensagens reservadas são abertas somente/)).toBeVisible();
  expect(api.obterConversaReservada).not.toHaveBeenCalled();
  expect(cliente.getQueryCache().getAll()).toHaveLength(0);
});
it('a fila administrativa solicita somente projeção e oferece resposta fechada, sem formulário livre ou vínculo', async () => {
  perfil.clinico = false;
  vi.mocked(api.obterConversaWhatsApp).mockResolvedValue({
    id: 'administrativa',
    telefone: '5511999999999',
    destino: 'Recepcao',
    responsavelUsuarioId: 'ator',
    status: 'AtendimentoHumano',
    mensagens: [],
    identidadeValida: false,
  } as unknown as api.ConversaAdministrativa);
  montar(<WhatsAppConversasPage />, '/conversas?conversa=administrativa');
  await waitFor(() => expect(screen.getByLabelText('Resposta administrativa')).toBeVisible());
  expect(api.obterConversaReservada).not.toHaveBeenCalled();
  expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  expect(screen.queryByText('Validar identidade e vincular paciente')).not.toBeInTheDocument();
});

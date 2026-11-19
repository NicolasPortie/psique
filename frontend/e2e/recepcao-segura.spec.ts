import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import {
  API,
  chamarApi,
  entrar,
  garantirConta,
  loginApi,
  observarConsole,
  semRuido,
  senhaPadrao,
} from './apoio';

test.use({ contextOptions: { reducedMotion: 'reduce' } });

async function conferirTela(page: Page, nome: string) {
  const tamanhoOriginal = page.viewportSize();
  await page.waitForLoadState('networkidle');
  await page.evaluate(
    () => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve))),
  );
  const axe = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
    .analyze();
  expect(
    axe.violations.map((v) => ({ regra: v.id, nos: v.nodes.map((n) => n.target) })),
    nome,
  ).toEqual([]);
  for (const largura of [390, 320]) {
    await page.setViewportSize({ width: largura, height: 844 });
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
      `${nome} ${largura}px`,
    ).toBe(true);
  }
  if (tamanhoOriginal) await page.setViewportSize(tamanhoOriginal);
}

test('recepção segura: configuração local, original reservado, fila e identidade verificável', async ({
  page,
  request,
  browser,
}, info) => {
  test.setTimeout(120000);
  const sufixo = `${Date.now()}-${info.project.name}`;
  const conta = {
    nomeCompleto: 'Psicólogo Sigilo QA',
    email: `sigilo.${sufixo}@psique.local`,
    crp: '06/654321',
    senha: senhaPadrao,
  };
  await garantirConta(request, conta);
  const token = await loginApi(request, conta.email, conta.senha);
  const recepcaoEmail = `recepcao.${sufixo}@psique.local`;
  const pessoa = await chamarApi(request, 'POST', '/usuarios', token, {
    nomeCompleto: 'Recepção Sigilo QA',
    email: recepcaoEmail,
    senha: senhaPadrao,
    perfil: 'Recepcionista',
  });
  expect(pessoa.ok()).toBeTruthy();
  const pessoaId = (await pessoa.json()).dados.id as string;
  const segredoBridge = `bridge-sigilo-${sufixo}`;
  expect(
    (
      await chamarApi(request, 'PUT', '/whatsapp/integracao', token, {
        nome: 'Conexão QA sigilo',
        provedor: 'Bridge',
        urlBaseBridge: 'https://bridge-sigilo.invalid',
        token: segredoBridge,
        numeroWhatsApp: '5511999998888',
        ativo: true,
      })
    ).ok(),
  ).toBe(true);
  const telefone = `55119${String(Date.now()).slice(-8)}`;
  const original = `Relato íntimo reservado de teste ${sufixo}`;
  const webhook = await request.post(`${API}/whatsapp/bridge/eventos`, {
    headers: { 'X-Psique-Bridge-Token': segredoBridge },
    data: {
      eventoExternoId: `evento-${sufixo}`,
      tipoEvento: 'mensagem.recebida',
      telefone,
      conteudo: original,
      mensagemExternaId: `mensagem-${sufixo}`,
    },
  });
  expect(webhook.ok()).toBe(true);
  const conversaId = (await webhook.json()).dados.conversaId as string;
  const erros: string[] = [];
  observarConsole(page, erros);
  await entrar(page, conta.email, conta.senha);
  await page.goto('/configuracoes/whatsapp');
  await expect(page.getByText(/IA indisponível/)).toBeVisible();
  await expect(page.getByRole('switch', { name: /Permitir interpretação/ })).toBeDisabled();
  await page.getByRole('switch', { name: 'Oferecer recepção humana' }).check();
  await page.getByLabel('Recepção Sigilo QA', { exact: true }).check();
  await page
    .getByLabel('Horários de resposta humana e orientação fora do expediente')
    .fill('Dias úteis, das 9h às 17h. Fora desse horário, aguarde a disponibilidade da equipe.');
  await page.getByRole('button', { name: 'Salvar assistente', exact: true }).click();
  await expect(page.getByText('Preferências do assistente salvas.')).toBeVisible();
  await conferirTela(page, 'Assistente claro');
  await page.emulateMedia({ colorScheme: 'dark', reducedMotion: 'reduce' });
  await conferirTela(page, 'Assistente escuro');
  await page.screenshot({
    path: `../output/playwright/assistente-${info.project.name}.png`,
    fullPage: true,
  });

  await page.goto(`/conversas/reservadas?conversa=${conversaId}`);
  await expect(page.getByText(original, { exact: true })).toBeVisible();
  await page.getByText('Validar identidade e vincular paciente', { exact: true }).click();
  const paciente = await chamarApi(request, 'POST', '/pacientes', token, {
    nomeCompleto: `Paciente Verificado ${sufixo}`,
    telefone,
  });
  expect(paciente.ok()).toBe(true);
  await page
    .getByRole('combobox', { name: 'Paciente', exact: true })
    .fill(`Paciente Verificado ${sufixo}`);
  await page.getByRole('option', { name: new RegExp(`Paciente Verificado ${sufixo}`) }).click();
  await page.getByLabel('Método de verificação').fill('Presencial');
  await page.getByLabel('Referência da evidência').fill('Conferência presencial QA fictícia');
  await page
    .getByLabel('Conferi presencialmente ou por um canal independente deste WhatsApp')
    .check();
  await page.getByRole('button', { name: 'Validar identidade', exact: true }).click();
  await expect(page.getByText(/Identidade validada até/)).toBeVisible();
  await conferirTela(page, 'Caixa reservada escuro');
  await page.screenshot({
    path: `../output/playwright/reservada-${info.project.name}.png`,
    fullPage: true,
  });
  expect(
    (
      await chamarApi(request, 'POST', `/whatsapp/conversas/${conversaId}/encaminhar`, token, {
        destino: 'Recepcao',
      })
    ).ok(),
  ).toBe(true);

  const tokenRecepcao = await loginApi(request, recepcaoEmail, senhaPadrao);
  const proibida = await chamarApi(
    request,
    'GET',
    `/whatsapp/conversas/${conversaId}/reservada`,
    tokenRecepcao,
  );
  expect(proibida.status()).toBe(403);
  const administrativa = await chamarApi(
    request,
    'GET',
    `/whatsapp/conversas/${conversaId}`,
    tokenRecepcao,
  );
  expect(administrativa.ok()).toBe(true);
  expect(await administrativa.text()).not.toContain(original);
  const contexto = await browser.newContext({
    baseURL: (info.config.projects[0]?.use.baseURL as string) ?? 'http://localhost:4200',
    viewport: { width: 390, height: 844 },
    reducedMotion: 'reduce',
  });
  const recepcao = await contexto.newPage();
  const errosRecepcao: string[] = [];
  observarConsole(recepcao, errosRecepcao);
  const respostas: string[] = [];
  recepcao.on('response', async (resposta) => {
    if (resposta.url().includes('/api/v1/whatsapp/') && resposta.ok())
      respostas.push(await resposta.text());
  });
  await entrar(recepcao, recepcaoEmail, senhaPadrao);
  await recepcao.goto(`/conversas?conversa=${conversaId}`);
  await expect(recepcao.getByLabel('Resposta administrativa')).toBeVisible();
  await expect(
    recepcao.getByRole('button', { name: 'Enviar resposta administrativa' }),
  ).toBeDisabled();
  await expect(recepcao.getByText(original)).toHaveCount(0);
  await expect(recepcao.getByLabel('Resposta reservada')).toHaveCount(0);
  await expect(recepcao.getByText('Validar identidade e vincular paciente')).toHaveCount(0);
  await expect(recepcao.getByRole('link', { name: 'Caixa reservada', exact: true })).toHaveCount(0);
  await recepcao.getByRole('button', { name: 'Assumir a conversa' }).click();
  await expect(
    recepcao.getByRole('button', { name: 'Enviar resposta administrativa' }),
  ).toBeEnabled();
  await recepcao.getByRole('button', { name: 'Enviar resposta administrativa' }).click();
  await expect(
    recepcao.getByText('Sua solicitação administrativa foi recebida pela recepção.', {
      exact: false,
    }),
  ).toBeVisible();
  const segundoOriginal = `Relato livre durante recepção assumida ${sufixo}`;
  const segundaEntrada = await request.post(`${API}/whatsapp/bridge/eventos`, {
    headers: { 'X-Psique-Bridge-Token': segredoBridge },
    data: { eventoExternoId: `segundo-${sufixo}`, tipoEvento: 'mensagem.recebida', telefone, conteudo: segundoOriginal, mensagemExternaId: `segundo-msg-${sufixo}` },
  });
  expect(segundaEntrada.ok()).toBe(true);
  // O relato continua encontrável pelo psicólogo após encaminhar à recepção,
  // sem retirar o pedido administrativo da pessoa que o assumiu.
  await page.goto('/conversas/reservadas');
  await page.getByRole('button', { name: new RegExp(`Paciente Verificado ${sufixo}`) }).click();
  await expect(page.getByText(original, { exact: true })).toBeVisible();
  await expect(page.getByText(segundoOriginal, { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Concluir pendência reservada' }).click();
  await expect(page.getByText('Pendência reservada concluída. O histórico foi preservado.')).toBeVisible();
  await page.goto('/conversas/reservadas');
  await page.getByRole('button', { name: new RegExp(`Paciente Verificado ${sufixo}`) }).click();
  await expect(page.getByText(segundoOriginal, { exact: true })).toBeVisible();
  const depoisDaLeitura = await chamarApi(request, 'GET', `/whatsapp/conversas/${conversaId}`, tokenRecepcao);
  const projecao = (await depoisDaLeitura.json()).dados as { destino: string; responsavelUsuarioId: string; mensagens: unknown[] };
  expect(projecao.destino).toBe('Recepcao');
  expect(projecao.responsavelUsuarioId).toBe(pessoaId);
  expect(JSON.stringify(projecao)).not.toContain(segundoOriginal);
  expect((await chamarApi(request, 'GET', '/whatsapp/conversas/reservadas', tokenRecepcao)).status()).toBe(403);
  await recepcao.reload();
  await expect(recepcao.getByLabel('Resposta administrativa')).toBeVisible();
  await expect(recepcao.getByText(segundoOriginal)).toHaveCount(0);
  await conferirTela(recepcao, 'Fila administrativa');
  await recepcao.screenshot({
    path: `../output/playwright/recepcao-${info.project.name}.png`,
    fullPage: true,
  });
  await recepcao.goto(`/conversas/reservadas?conversa=${conversaId}`);
  await expect(
    recepcao.getByText('Mensagens reservadas são abertas somente pelo psicólogo responsável.'),
  ).toBeVisible();
  await expect(recepcao.getByText(original)).toHaveCount(0);
  expect(respostas.join('\n')).not.toContain(original);
  expect(respostas.join('\n')).not.toContain(segundoOriginal);
  expect(semRuido(errosRecepcao)).toEqual([]);
  expect(semRuido(erros)).toEqual([]);
  await contexto.close();
});

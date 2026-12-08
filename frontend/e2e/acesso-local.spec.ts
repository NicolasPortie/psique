import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

import { observarConsole, semRuido } from './apoio';

for (const tema of ['light', 'dark'] as const) {
  test.describe(`Rotas de acesso no modo Local · ${tema}`, () => {
    test.use({ colorScheme: tema, contextOptions: { reducedMotion: 'reduce' } });

    test('oferece configuração, login e recuperação nas larguras suportadas', async ({ page }, info) => {
      let primeiroAcesso = true;
      await page.route('**/api/v1/autenticacao/implantacao', (rota) =>
        rota.fulfill({ json: { sucesso: true, dados: { modo: 'Local', primeiroAcesso } } }));
      await page.route('**/api/v1/autenticacao/token/renovar', (rota) =>
        rota.fulfill({ status: 401, json: { sucesso: false } }));
      const erros: string[] = [];
      observarConsole(page, erros);

      const larguras = info.project.name === 'mobile' ? [390, 320] : [1440];
      for (const width of larguras) {
        await page.setViewportSize({ width, height: 844 });
        for (const [url, destino, titulo] of [
          ['/cadastro', '/primeiro-acesso', 'Configurar consultório'],
          ['/cadastro', '/login', 'Acessar meu consultório'],
          ['/redefinir-senha?token=ficticio', '/recuperar-senha', 'Recuperar acesso'],
        ]) {
          primeiroAcesso = destino === '/primeiro-acesso';
          await page.goto(url);
          await expect(page.getByRole('heading', { name: titulo, exact: true })).toBeVisible();
          expect(new URL(page.url()).pathname).toBe(destino);
          await expect(page.getByRole('link', { name: 'Licença MIT' })).toHaveAttribute('href', '/licenca');
          await expect(page.getByRole('link', { name: /Termos de uso|Privacidade/ })).toHaveCount(0);
          if (destino !== '/login') {
            const senha = page.getByLabel(destino === '/primeiro-acesso' ? 'Senha' : 'Nova senha', { exact: true });
            const dica = page.getByText('Pelo menos 8 caracteres.', { exact: true });
            await expect(senha).toHaveAccessibleDescription('Pelo menos 8 caracteres.');
            await expect(dica).toBeVisible();
            const campo = (await senha.boundingBox())!;
            expect((await dica.boundingBox())!.y).toBeGreaterThanOrEqual(campo.y + campo.height);
          }
          await page.waitForLoadState('networkidle');
          const excedente = await page.evaluate(() =>
            document.documentElement.scrollWidth - document.documentElement.clientWidth);
          expect(excedente).toBeLessThanOrEqual(0);
          const axe = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
          expect(axe.violations.map(violacao => violacao.id), `${width}px · ${destino}`).toEqual([]);
        }
        await page.goto('/termos');
        await expect(page).toHaveURL(/\/licenca$/);
        await expect(page.getByRole('heading', { name: 'Licença MIT' })).toBeVisible();
        await expect(page.getByText(/Permission is hereby granted/)).toBeVisible();
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
        const axeLicenca = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
        expect(axeLicenca.violations.map(violacao => violacao.id)).toEqual([]);
      }
      expect(semRuido(erros)).toEqual([]);
    });
  });
}

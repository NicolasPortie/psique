import { describe, expect, it } from 'vitest';

import { destinoSeguro, rotaDeLogin } from './destino-login';

describe('destino do login', () => {
  it('lembra a página interna em que a pessoa estava', () => {
    expect(rotaDeLogin('/conversas?id=1')).toBe('/login?voltar=%2Fconversas%3Fid%3D1');
    expect(destinoSeguro('/conversas?id=1')).toBe('/conversas?id=1');
  });

  it('não lembra o painel, que já é o destino padrão', () => {
    expect(rotaDeLogin('/painel')).toBe('/login');
  });

  it.each([
    null,
    '',
    'https://exemplo.com',
    '//exemplo.com',
    '/\\exemplo.com',
    'javascript:alert(1)',
    '/login?voltar=/x',
  ])('recusa destino externo ou circular: %s', (valor) => {
    expect(destinoSeguro(valor)).toBe('/painel');
  });
});

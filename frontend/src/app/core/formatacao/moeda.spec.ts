import { describe, expect, it } from 'vitest';

import { mascararMoeda, paraCampoMoeda, valorDeMoeda } from './moeda';

describe('máscara de moeda', () => {
  it.each([
    ['', ''],
    ['180', '180'],
    ['1800', '1.800'],
    ['1234,5', '1.234,5'],
    ['1234,567', '1.234,56'],
    ['180,', '180,'],
    [',5', '0,5'],
    ['180.50', '180,50'],
    ['1.800', '1.800'],
    ['R$ 1.234,56', '1.234,56'],
    ['00180', '180'],
    ['abc', ''],
  ])('"%s" vira "%s"', (entrada, esperado) => {
    expect(mascararMoeda(entrada)).toBe(esperado);
  });

  it('converte o texto mascarado em número', () => {
    expect(valorDeMoeda('1.234,56')).toBe(1234.56);
    expect(valorDeMoeda('180')).toBe(180);
    expect(valorDeMoeda('180.5')).toBe(180.5);
    expect(valorDeMoeda('')).toBeNull();
    expect(valorDeMoeda(null)).toBeNull();
  });

  it('formata o valor da API para o campo', () => {
    expect(paraCampoMoeda(180)).toBe('180,00');
    expect(paraCampoMoeda(1234.5)).toBe('1.234,50');
    expect(paraCampoMoeda(null)).toBe('');
  });
});

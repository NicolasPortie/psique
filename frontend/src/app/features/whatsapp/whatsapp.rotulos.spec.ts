import { describe, expect, it } from 'vitest';

import { rotuloContato } from './whatsapp.rotulos';

describe('rotuloContato', () => {
  it('prefere o paciente vinculado e depois o nome do contato', () => {
    expect(
      rotuloContato({ paciente: 'Ana Luiza', nomeContato: 'Ana', telefone: '5511987650012' }),
    ).toBe('Ana Luiza');
    expect(rotuloContato({ nomeContato: 'Ana', telefone: '5511987650012' })).toBe('Ana');
  });

  it('mostra o número completo sem o código do país', () => {
    expect(rotuloContato({ telefone: '5511987650012' })).toBe('(11) 98765-0012');
  });

  it('descreve o número mascarado pelo final, sem parecer um nome', () => {
    expect(rotuloContato({ telefone: '*********0012' })).toBe('Número com final 0012');
  });

  it('não deixa o contato sem rótulo', () => {
    expect(rotuloContato({ telefone: null })).toBe('Contato sem número');
  });
});

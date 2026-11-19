const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const inteiro = new Intl.NumberFormat('pt-BR');
const decimal = new Intl.NumberFormat('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export function formatarMoeda(valor: number): string {
  return moeda.format(valor);
}

export function formatarNumero(valor: number): string {
  return inteiro.format(valor);
}

/**
 * Máscara de valor em reais enquanto a pessoa digita: "1234,5" vira "1.234,5".
 * Aceita vírgula ou ponto como separador decimal (ponto só quando seguido de até 2 dígitos,
 * porque os pontos de milhar são os que a própria máscara insere) e corta em 2 casas.
 */
export function mascararMoeda(texto: string): string {
  const limpo = texto.replace(/[^\d.,]/g, '');
  if (!limpo) return '';
  let separador = limpo.lastIndexOf(',');
  if (separador < 0 && /\.\d{0,2}$/.test(limpo)) separador = limpo.lastIndexOf('.');
  const parteInteira = (separador < 0 ? limpo : limpo.slice(0, separador)).replace(/\D/g, '').slice(0, 9);
  const centavos = separador < 0 ? null : limpo.slice(separador + 1).replace(/\D/g, '').slice(0, 2);
  const semZeros = parteInteira.replace(/^0+(?=\d)/, '');
  const comMilhar = (semZeros || (centavos !== null ? '0' : '')).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return centavos === null ? comMilhar : `${comMilhar},${centavos}`;
}

/** Converte o texto mascarado ("1.234,50") em número; vazio ou inválido vira null. */
export function valorDeMoeda(texto: string | null | undefined): number | null {
  const limpo = (texto ?? '').trim();
  if (!limpo) return null;
  const numero = Number(mascararMoeda(limpo).replace(/\./g, '').replace(',', '.'));
  return Number.isFinite(numero) ? numero : null;
}

/** Valor da API para o campo: 180 vira "180,00". */
export function paraCampoMoeda(valor: number | null | undefined): string {
  return valor == null ? '' : decimal.format(valor);
}

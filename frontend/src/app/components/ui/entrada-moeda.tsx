import type { ChangeEvent, FocusEvent, InputHTMLAttributes, Ref } from 'react';

import { mascararMoeda, paraCampoMoeda, valorDeMoeda } from '../../core/formatacao/moeda';
import { Entrada } from './campo';

interface EntradaMoedaProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type' | 'inputMode'> {
  ref?: Ref<HTMLInputElement>;
}

/**
 * Campo de valor em reais: "R$" fixo à esquerda, milhar e vírgula enquanto digita e duas casas ao sair.
 * Funciona com `register` do React Hook Form: o valor do formulário é o texto mascarado ("1.234,50");
 * converta com `valorDeMoeda` no envio.
 */
export function EntradaMoeda({ onChange, onBlur, placeholder = '0,00', ...props }: EntradaMoedaProps) {
  function mudar(evento: ChangeEvent<HTMLInputElement>) {
    evento.target.value = mascararMoeda(evento.target.value);
    onChange?.(evento);
  }

  function sair(evento: FocusEvent<HTMLInputElement>) {
    const valor = valorDeMoeda(evento.target.value);
    if (valor !== null) {
      evento.target.value = paraCampoMoeda(valor);
      onChange?.(evento);
    }
    onBlur?.(evento);
  }

  return (
    <Entrada
      {...props}
      type="text"
      inputMode="decimal"
      autoComplete="off"
      placeholder={placeholder}
      icone={<span className="text-sm font-medium">R$</span>}
      onChange={mudar}
      onBlur={sair}
    />
  );
}

import roteiro from "../roteiro.json";
import voz from "./voz.json";
import { FPS } from "./tema";

/** Silêncio antes da fala e depois dela, em segundos, para a cena respirar. */
const ANTES = 0.25;
const DEPOIS = 0.45;

/** Sobreposição entre cenas (fade), em quadros. */
export const SOBREPOSICAO = 8;

export type Palavra = { texto: string; inicio: number; fim: number };
export type Cena = {
  id: string;
  titulo: string;
  fala: string;
  duracao: number;
  palavras: Palavra[];
  /** Quadros de silêncio antes da narração. */
  atraso: number;
  /** Duração da cena em quadros. */
  quadros: number;
};

const dadosVoz = voz as Record<string, { duracao: number; palavras: Palavra[] }>;

export const cenas: Cena[] = roteiro.cenas.map((c) => {
  const v = dadosVoz[c.id];
  return {
    ...c,
    duracao: v.duracao,
    palavras: v.palavras,
    atraso: Math.round(ANTES * FPS),
    quadros: Math.round((ANTES + v.duracao + DEPOIS) * FPS),
  };
});

export const cena = (id: string): Cena => {
  const encontrada = cenas.find((c) => c.id === id);
  if (!encontrada) throw new Error(`Cena desconhecida: ${id}`);
  return encontrada;
};

export const duracaoTotal =
  cenas.reduce((soma, c) => soma + c.quadros, 0) - SOBREPOSICAO * (cenas.length - 1);

/** Quadro (dentro da cena) em que a palavra `indice` começa a ser falada. */
export const quando = (id: string, indice: number, deslocamento = 0): number => {
  const c = cena(id);
  return Math.round(c.atraso + c.palavras[indice].inicio * FPS) + deslocamento;
};

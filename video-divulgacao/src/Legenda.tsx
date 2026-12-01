import React from "react";
import { useCurrentFrame } from "remotion";
import { cena } from "./cenas";
import { claro, escuro, fonte, FPS } from "./tema";
import { prog } from "./ui";

type Trecho = { palavras: { texto: string; inicio: number }[]; inicio: number; fim: number };

/**
 * Agrupa as palavras em trechos de leitura: primeiro por oração (pontuação), depois divide as
 * orações longas em partes equilibradas de até 4 palavras.
 */
const montarTrechos = (id: string): Trecho[] => {
  const { fala, palavras, atraso, duracao } = cena(id);
  const marcadas = fala.split(/\s+/);
  const textos = marcadas.length === palavras.length ? marcadas : palavras.map((p) => p.texto);
  const todas = palavras.map((p, i) => ({ texto: textos[i], inicio: Math.round(atraso + p.inicio * FPS) }));

  const oracoes: (typeof todas)[] = [];
  let atual: typeof todas = [];
  todas.forEach((w) => {
    atual.push(w);
    if (/[.?!:,]$/.test(w.texto)) {
      oracoes.push(atual);
      atual = [];
    }
  });
  if (atual.length) oracoes.push(atual);

  // Oração de uma palavra só gruda na seguinte quando o conjunto continua curto.
  const unidas: (typeof todas)[] = [];
  oracoes.forEach((o) => {
    const anterior = unidas[unidas.length - 1];
    if (anterior && anterior.length === 1 && anterior.length + o.length <= 4) anterior.push(...o);
    else unidas.push([...o]);
  });

  const trechos: Trecho[] = [];
  unidas.forEach((o) => {
    const caracteres = o.reduce((soma, w) => soma + w.texto.length + 1, 0);
    const partes = Math.max(Math.ceil(o.length / 4), Math.ceil(caracteres / 30));
    let posicao = 0;
    for (let k = 0; k < partes; k++) {
      const tamanho = Math.round(((k + 1) * o.length) / partes) - posicao;
      const fatia = o.slice(posicao, posicao + tamanho);
      posicao += tamanho;
      if (fatia.length) trechos.push({ palavras: fatia, inicio: fatia[0].inicio, fim: 0 });
    }
  });

  const fimFala = Math.round(atraso + duracao * FPS);
  trechos.forEach((t, i) => {
    t.fim = i < trechos.length - 1 ? trechos[i + 1].inicio : fimFala + 6;
  });
  return trechos;
};

export const Legenda: React.FC<{ id: string; escura?: boolean }> = ({ id, escura }) => {
  const frame = useCurrentFrame();
  const trecho = montarTrechos(id).find((t) => frame >= t.inicio - 3 && frame < t.fim);
  if (!trecho) return null;

  const texto = escura ? escuro.ink : claro.ink;
  const destaqueFundo = escura ? escuro.accentWash : claro.accentWash;
  const destaqueTexto = escura ? escuro.accentInk : claro.accentInk;
  const p = prog(frame, trecho.inicio - 3, 8);

  return (
    <div
      style={{
        position: "absolute",
        left: 90,
        right: 90,
        top: 1440,
        minHeight: 150,
        display: "flex",
        flexWrap: "wrap",
        justifyContent: "center",
        alignContent: "flex-start",
        gap: "6px 14px",
        opacity: p,
        translate: `0px ${(1 - p) * 10}px`,
        fontFamily: fonte.corpo,
        fontWeight: 700,
        fontSize: 58,
        lineHeight: 1.2,
        textAlign: "center",
        color: texto,
      }}
    >
      {trecho.palavras.map((w, i) => {
        const ativa = frame >= w.inicio && (i === trecho.palavras.length - 1 || frame < trecho.palavras[i + 1].inicio);
        return (
          <span
            key={i}
            style={{
              padding: "0 12px",
              borderRadius: 16,
              background: ativa ? destaqueFundo : "transparent",
              color: ativa ? destaqueTexto : texto,
            }}
          >
            {w.texto}
          </span>
        );
      })}
    </div>
  );
};

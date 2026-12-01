import { Audio } from "@remotion/media";
import React from "react";
import { AbsoluteFill, staticFile, useCurrentFrame } from "remotion";
import { cena } from "./cenas";
import { Legenda } from "./Legenda";
import { claro, escuro, fonte } from "./tema";
import { prog } from "./ui";

/** Área do "app": 360 px lógicos de largura ampliados 2,5x (900 px), centralizados. */
export const ESCALA = 2.5;
export const TELA = { largura: 360, altura: 380 };

const Manchete: React.FC<{ texto: string; escura?: boolean }> = ({ texto, escura }) => {
  const frame = useCurrentFrame();
  const palavras = texto.split(" ");
  return (
    <div
      style={{
        position: "absolute",
        left: 80,
        right: 80,
        top: 190,
        display: "flex",
        flexWrap: "wrap",
        columnGap: 24,
        fontFamily: fonte.titulo,
        fontWeight: 600,
        fontSize: 92,
        lineHeight: 1.06,
        letterSpacing: "-0.02em",
        color: escura ? escuro.ink : claro.ink,
      }}
    >
      {palavras.map((p, i) => {
        const t = prog(frame, 2 + i * 3, 16);
        return (
          <span key={i} style={{ opacity: t, translate: `0px ${(1 - t) * 26}px`, display: "inline-block" }}>
            {p}
          </span>
        );
      })}
    </div>
  );
};

/** Moldura comum das cenas: fundo, manchete, área do app, narração e legenda. */
export const CenaBase: React.FC<{
  id: string;
  escura?: boolean;
  semManchete?: boolean;
  children: React.ReactNode;
}> = ({ id, escura, semManchete, children }) => {
  const dados = cena(id);
  return (
    <AbsoluteFill style={{ background: escura ? escuro.paper : claro.paper, overflow: "hidden" }}>
      <Audio src={staticFile(`voz/${id}.mp3`)} from={dados.atraso} volume={1} />
      {semManchete ? null : <Manchete texto={dados.titulo} escura={escura} />}
      {children}
      <Legenda id={id} escura={escura} />
    </AbsoluteFill>
  );
};

/** Posiciona o conteúdo do app (em px lógicos) na área central da tela vertical. */
export const AreaApp: React.FC<{ children: React.ReactNode }> = ({ children }) => (
  <div style={{ position: "absolute", left: 90, top: 440, width: TELA.largura * ESCALA, height: TELA.altura * ESCALA }}>
    <div
      style={{
        position: "relative",
        width: TELA.largura,
        height: TELA.altura,
        transformOrigin: "top left",
        scale: String(ESCALA),
      }}
    >
      {children}
    </div>
  </div>
);

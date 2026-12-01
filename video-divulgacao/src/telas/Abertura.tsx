import React from "react";
import { interpolate, useCurrentFrame } from "remotion";
import { CenaBase } from "../CenaBase";
import { escuro, fonte } from "../tema";
import { prog, SimboloMarca, SomSucesso } from "../ui";

export const Abertura: React.FC = () => {
  const frame = useCurrentFrame();
  const junta = prog(frame, 8, 30);
  const escala = interpolate(junta, [0, 1], [0.86, 1]);
  const nome = prog(frame, 36, 18);
  const lema = prog(frame, 52, 18);

  return (
    <CenaBase id="abertura" escura>
      <SomSucesso em={36} />
      <div
        style={{
          position: "absolute",
          left: 0,
          right: 0,
          top: 640,
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
        }}
      >
        <div style={{ scale: String(escala), opacity: Math.min(1, junta * 3) }}>
          <SimboloMarca tamanho={380} junta={junta} azulejo={escuro.accent} metadeA={escuro.paper} metadeB={escuro.ocre} />
        </div>
        <div
          style={{
            marginTop: 40,
            fontFamily: fonte.titulo,
            fontWeight: 600,
            fontSize: 150,
            letterSpacing: "-0.02em",
            color: escuro.ink,
            opacity: nome,
            translate: `0px ${(1 - nome) * 24}px`,
          }}
        >
          psique
        </div>
        <div
          style={{
            marginTop: 8,
            width: 780,
            textAlign: "center",
            fontFamily: fonte.corpo,
            fontSize: 42,
            lineHeight: 1.35,
            color: escuro.inkMuted,
            opacity: lema,
            translate: `0px ${(1 - lema) * 16}px`,
          }}
        >
          Gestão de consultório para quem cuida de pessoas.
        </div>
      </div>
    </CenaBase>
  );
};

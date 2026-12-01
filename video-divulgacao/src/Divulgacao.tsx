import { Audio } from "@remotion/media";
import { linearTiming, TransitionSeries } from "@remotion/transitions";
import { fade } from "@remotion/transitions/fade";
import React from "react";
import { AbsoluteFill, interpolate, staticFile } from "remotion";
import { cena, duracaoTotal, SOBREPOSICAO } from "./cenas";
import { Abertura } from "./telas/Abertura";
import { Agendar } from "./telas/Agendar";
import { Controle } from "./telas/Controle";
import { Fechar } from "./telas/Fechar";
import { Final } from "./telas/Final";
import { Financeiro } from "./telas/Financeiro";
import { Hoje } from "./telas/Hoje";
import { Lembretes } from "./telas/Lembretes";
import { Paciente } from "./telas/Paciente";
import { escuro } from "./tema";

export const sequencia: { id: string; Componente: React.FC }[] = [
  { id: "abertura", Componente: Abertura },
  { id: "hoje", Componente: Hoje },
  { id: "agendar", Componente: Agendar },
  { id: "fechar", Componente: Fechar },
  { id: "paciente", Componente: Paciente },
  { id: "financeiro", Componente: Financeiro },
  { id: "lembretes", Componente: Lembretes },
  { id: "controle", Componente: Controle },
  { id: "final", Componente: Final },
];

export const Divulgacao: React.FC = () => (
  <AbsoluteFill style={{ background: escuro.paper }}>
    <Audio
      src={staticFile("audio/trilha.mp3")}
      volume={(f) =>
        interpolate(f, [0, 30, duracaoTotal - 60, duracaoTotal], [0, 0.45, 0.45, 0], {
          extrapolateLeft: "clamp",
          extrapolateRight: "clamp",
        })
      }
    />
    <TransitionSeries>
      {sequencia.flatMap(({ id, Componente }, i) => {
        const itens = [
          <TransitionSeries.Sequence key={id} name={cena(id).titulo} durationInFrames={cena(id).quadros}>
            <Componente />
          </TransitionSeries.Sequence>,
        ];
        if (i < sequencia.length - 1) {
          itens.push(
            <TransitionSeries.Transition
              key={`${id}-t`}
              presentation={fade()}
              timing={linearTiming({ durationInFrames: SOBREPOSICAO })}
            />,
          );
        }
        return itens;
      })}
    </TransitionSeries>
  </AbsoluteFill>
);

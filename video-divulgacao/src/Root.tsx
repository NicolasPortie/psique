import { loadFont } from "@remotion/fonts";
import React from "react";
import { Composition, Folder, staticFile } from "remotion";
import { cena, duracaoTotal } from "./cenas";
import { Divulgacao, sequencia } from "./Divulgacao";
import { ALTURA, FPS, LARGURA } from "./tema";

void loadFont({
  family: "Jost",
  url: staticFile("fontes/jost-latin-wght-normal.woff2"),
  weight: "100 900",
});
void loadFont({
  family: "Atkinson Hyperlegible Next",
  url: staticFile("fontes/atkinson-hyperlegible-next-latin-wght-normal.woff2"),
  weight: "200 800",
});

// A Atkinson tem o zero cortado; o app empresta os algarismos da Jost (ver index.css do front-end).
void loadFont({
  family: "Jost Algarismos",
  url: staticFile("fontes/jost-latin-wght-normal.woff2"),
  weight: "100 900",
  unicodeRange: "U+0030-0039",
});

export const RemotionRoot: React.FC = () => (
  <>
    <Composition
      id="Divulgacao"
      component={Divulgacao}
      durationInFrames={duracaoTotal}
      fps={FPS}
      width={LARGURA}
      height={ALTURA}
    />
    <Folder name="Cenas">
      {sequencia.map(({ id, Componente }) => (
        <Composition
          key={id}
          id={`Cena-${id}`}
          component={Componente}
          durationInFrames={cena(id).quadros}
          fps={FPS}
          width={LARGURA}
          height={ALTURA}
        />
      ))}
    </Folder>
  </>
);

import { Bell, CalendarDays, FileText, Users, Wallet } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { CenaBase } from "../CenaBase";
import { escuro, fonte } from "../tema";
import { prog, SimboloMarca, SomSucesso } from "../ui";

const ID = "final";

const recursos = [
  { nome: "Agenda", Icone: CalendarDays },
  { nome: "Pacientes", Icone: Users },
  { nome: "Financeiro", Icone: Wallet },
  { nome: "Lembretes", Icone: Bell },
  { nome: "Prontuário", Icone: FileText },
];

export const Final: React.FC = () => {
  const frame = useCurrentFrame();
  const marca = prog(frame, 4, 22);
  const linha1 = prog(frame, quando(ID, 2, -4), 16);
  const linha2 = prog(frame, quando(ID, 5, -4), 16);
  const cta = prog(frame, quando(ID, 8, 6), 16);

  return (
    <CenaBase id={ID} escura semManchete>
      <SomSucesso em={4} />
      <div
        style={{
          position: "absolute",
          left: 80,
          right: 80,
          top: 210,
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          opacity: marca,
          translate: `0px ${(1 - marca) * 30}px`,
        }}
      >
        <SimboloMarca tamanho={220} azulejo={escuro.accent} metadeA={escuro.paper} metadeB={escuro.ocre} />
        <div style={{ marginTop: 28, fontFamily: fonte.titulo, fontWeight: 600, fontSize: 150, letterSpacing: "-0.02em", color: escuro.ink, lineHeight: 1 }}>
          psique
        </div>
      </div>

      <div
        style={{
          position: "absolute",
          left: 80,
          right: 80,
          top: 730,
          textAlign: "center",
          fontFamily: fonte.titulo,
          fontWeight: 600,
          fontSize: 78,
          lineHeight: 1.14,
          letterSpacing: "-0.015em",
        }}
      >
        <div style={{ color: escuro.ink, opacity: linha1, translate: `0px ${(1 - linha1) * 24}px` }}>O consultório em ordem.</div>
        <div style={{ color: escuro.accent, opacity: linha2, translate: `0px ${(1 - linha2) * 24}px` }}>
          O cuidado em
          <br />
          primeiro lugar.
        </div>
      </div>

      <div
        style={{
          position: "absolute",
          left: 70,
          right: 70,
          top: 1040,
          display: "flex",
          flexWrap: "wrap",
          justifyContent: "center",
          gap: 16,
        }}
      >
        {recursos.map(({ nome, Icone }, i) => {
          const p = prog(frame, quando(ID, 6, 4 + i * 4), 14);
          return (
            <div
              key={nome}
              style={{
                display: "flex",
                alignItems: "center",
                gap: 12,
                padding: "16px 28px 16px 22px",
                borderRadius: 9999,
                background: escuro.surface,
                border: `2px solid ${escuro.line}`,
                fontFamily: fonte.corpo,
                fontWeight: 500,
                fontSize: 42,
                color: escuro.ink,
                opacity: p,
                translate: `0px ${(1 - p) * 20}px`,
              }}
            >
              <Icone size={40} color={escuro.accent} strokeWidth={1.8} />
              {nome}
            </div>
          );
        })}
      </div>

      <div
        style={{
          position: "absolute",
          left: 0,
          right: 0,
          top: 1290,
          display: "flex",
          justifyContent: "center",
          opacity: cta,
          scale: String(0.94 + 0.06 * cta),
        }}
      >
        <div
          style={{
            padding: "22px 56px",
            borderRadius: 9999,
            background: escuro.accent,
            color: escuro.onAccent,
            fontFamily: fonte.corpo,
            fontWeight: 700,
            fontSize: 52,
          }}
        >
          Conheça a Psique
        </div>
      </div>
    </CenaBase>
  );
};

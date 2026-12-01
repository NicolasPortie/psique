import { EyeOff, Lock, ShieldCheck, UserRound } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c } from "../tema";
import { Botao, CabecalhoApp, Entra, Painel, prog, SimboloMarca, Texto, Titulo } from "../ui";

const ID = "controle";

const Item: React.FC<{ icone: React.ReactNode; titulo: string; texto: string }> = ({ icone, titulo, texto }) => (
  <Painel style={{ padding: "12px 14px", display: "flex", alignItems: "center", gap: 13, height: 74, boxSizing: "border-box" }}>
    <div
      style={{
        width: 42,
        height: 42,
        flexShrink: 0,
        borderRadius: 11,
        background: c.accentWash,
        color: c.accent,
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
      }}
    >
      {icone}
    </div>
    <div>
      <Titulo tamanho={17.5}>{titulo}</Titulo>
      <Texto tamanho={14}>{texto}</Texto>
    </div>
  </Painel>
);

export const Controle: React.FC = () => {
  const frame = useCurrentFrame();
  const toqueOlho = quando(ID, 16, -2);
  const cortina = prog(frame, toqueOlho + 3, 12);

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={6}>
          <CabecalhoApp toqueOlho={toqueOlho} />
        </Entra>

        <div style={{ display: "flex", flexDirection: "column", gap: 10, marginTop: 14 }}>
          <Entra em={quando(ID, 6, -6)}>
            <Item icone={<ShieldCheck size={23} />} titulo="Dados protegidos" texto="Tudo cifrado no banco de dados" />
          </Entra>
          <Entra em={quando(ID, 8, -6)}>
            <Item icone={<UserRound size={23} />} titulo="Acesso por perfil" texto="A recepção nunca vê o prontuário" />
          </Entra>
          <Entra em={quando(ID, 13, -4)}>
            <Item icone={<EyeOff size={23} />} titulo="Tela de privacidade" texto="Cubra tudo com um toque" />
          </Entra>
        </div>

        {cortina > 0.01 ? (
          <div
            style={{
              position: "absolute",
              left: -6,
              right: -6,
              top: -6,
              height: 352,
              borderRadius: 16,
              background: c.paper,
              border: `1px solid ${c.line}`,
              opacity: cortina,
              scale: String(0.985 + 0.015 * cortina),
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              justifyContent: "center",
              gap: 14,
              zIndex: 10,
            }}
          >
            <SimboloMarca tamanho={34} />
            <div
              style={{
                width: 76,
                height: 76,
                borderRadius: 9999,
                background: c.accentWash,
                border: `1px solid ${c.accentLine}`,
                color: c.accent,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <Lock size={34} />
            </div>
            <Titulo tamanho={22}>Tela protegida</Titulo>
            <Botao rotulo="Voltar ao consultório" variante="primario" />
          </div>
        ) : null}
      </AreaApp>
    </CenaBase>
  );
};

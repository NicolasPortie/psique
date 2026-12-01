import { Bell, MessageCircle } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c, fonte } from "../tema";
import { Entra, Painel, Pilula, SomSucesso, Texto, Titulo } from "../ui";

const ID = "lembretes";

const Balao: React.FC<{ lado: "enviada" | "recebida"; children: React.ReactNode }> = ({ lado, children }) => (
  <div
    style={{
      alignSelf: lado === "enviada" ? "flex-end" : "flex-start",
      maxWidth: 255,
      padding: "9px 12px",
      borderRadius: lado === "enviada" ? "16px 16px 4px 16px" : "16px 16px 16px 4px",
      background: lado === "enviada" ? c.accentWash : c.field,
      border: `1px solid ${lado === "enviada" ? c.accentLine : c.line}`,
      fontFamily: fonte.corpo,
      fontSize: 14.5,
      lineHeight: 1.4,
      color: c.ink,
    }}
  >
    {children}
  </div>
);

export const Lembretes: React.FC = () => {
  const frame = useCurrentFrame();
  const enviado = quando(ID, 3, 0);
  const mensagem = enviado + 4;
  const resposta = quando(ID, 7, -6);
  const confirmou = resposta + 18;

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={8}>
          <Titulo tamanho={23}>Lembretes</Titulo>
        </Entra>

        <Entra em={14} style={{ marginTop: 8 }}>
          <Painel style={{ padding: "11px 14px", display: "flex", alignItems: "center", gap: 12 }}>
            <div
              style={{
                width: 38,
                height: 38,
                borderRadius: 10,
                background: c.accentWash,
                color: c.accent,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <Bell size={19} />
            </div>
            <div style={{ flex: 1 }}>
              <Titulo tamanho={16.5}>Lembrete · 24 h antes</Titulo>
              <Texto tamanho={13.5}>Mariana Teixeira · Qui, 16:30</Texto>
            </div>
            {frame >= enviado ? (
              <Entra em={enviado} dy={4} duracao={8}>
                <Pilula forma="realizada" tom="concluido" rotulo="Enviado" />
              </Entra>
            ) : (
              <Pilula forma="agendada" tom="neutro" rotulo="Agendado" />
            )}
          </Painel>
        </Entra>

        <Entra em={mensagem - 6} style={{ marginTop: 10 }}>
          <Painel style={{ overflow: "hidden", background: c.rail }}>
            <div
              style={{
                display: "flex",
                alignItems: "center",
                gap: 7,
                padding: "8px 14px",
                borderBottom: `1px solid ${c.line}`,
                background: c.surface,
                fontFamily: fonte.corpo,
                fontSize: 14,
                fontWeight: 600,
                color: c.ink,
              }}
            >
              <MessageCircle size={17} color={c.accent} />
              WhatsApp · Mariana Teixeira
            </div>
            <div style={{ display: "flex", flexDirection: "column", gap: 8, padding: 12, height: 138, boxSizing: "border-box" }}>
              <Entra em={mensagem} dy={10} style={{ alignSelf: "flex-end" }}>
                <Balao lado="enviada">Olá, Mariana! Lembrando da sua consulta amanhã, às 16:30. Você confirma?</Balao>
              </Entra>
              <Entra em={resposta} dy={10} style={{ alignSelf: "flex-start" }}>
                <Balao lado="recebida">Confirmo!</Balao>
              </Entra>
            </div>
          </Painel>
        </Entra>

        <Entra em={resposta + 8} style={{ marginTop: 10 }}>
          <Painel style={{ padding: "11px 14px", display: "flex", alignItems: "center", justifyContent: "space-between" }}>
            <div>
              <Titulo tamanho={16.5}>Mariana Teixeira</Titulo>
              <Texto tamanho={13.5}>Quinta · 16:30 · Presencial</Texto>
            </div>
            {frame >= confirmou ? (
              <Entra em={confirmou} dy={4} duracao={8}>
                <Pilula forma="confirmada" tom="confirmado" rotulo="Confirmada" />
              </Entra>
            ) : (
              <Pilula forma="aguardando" tom="atencao" rotulo="Aguardando" />
            )}
          </Painel>
        </Entra>
        <SomSucesso em={confirmou} />
      </AreaApp>
    </CenaBase>
  );
};

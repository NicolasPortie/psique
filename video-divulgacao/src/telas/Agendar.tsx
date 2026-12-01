import { Check, Search } from "lucide-react";
import React from "react";
import { interpolate, useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c, fonte } from "../tema";
import { Botao, digita, Entra, Painel, prog, SomSucesso, Texto, Titulo, Toque, usePress } from "../ui";

const ID = "agendar";

const Rotulo: React.FC<{ children: string }> = ({ children }) => (
  <Texto cor={c.ink} peso={500} tamanho={14} style={{ marginBottom: 5 }}>
    {children}
  </Texto>
);

const Horario: React.FC<{ hora: string; marcado?: number; toque?: number }> = ({ hora, marcado, toque }) => {
  const frame = useCurrentFrame();
  const escala = usePress(toque);
  const ativo = marcado !== undefined && frame >= marcado;
  return (
    <div
      style={{
        position: "relative",
        height: 32,
        padding: "0 14px",
        display: "inline-flex",
        alignItems: "center",
        borderRadius: 9999,
        border: `1px solid ${ativo ? c.accent : c.lineStrong}`,
        background: ativo ? c.accent : c.field,
        color: ativo ? c.onAccent : c.ink,
        fontFamily: fonte.corpo,
        fontSize: 14.5,
        fontWeight: 500,
        fontVariantNumeric: "tabular-nums",
        scale: String(escala),
      }}
    >
      {hora}
      {toque === undefined ? null : <Toque em={toque} />}
    </div>
  );
};

export const Agendar: React.FC = () => {
  const frame = useCurrentFrame();

  const digitar = quando(ID, 6);
  const abreLista = digitar + 14;
  const escolhe = quando(ID, 9, -4);
  const horarios = escolhe + 4;
  const tocaHorario = quando(ID, 12, 2);
  const repetir = quando(ID, 15);
  const tocaSemana = quando(ID, 17, 2);
  const botao = repetir + 8;
  const agendar = 228;

  const nomeEscolhido = frame >= escolhe;
  const lista = frame >= abreLista && frame < escolhe + 4;
  const texto = nomeEscolhido ? "Mariana Teixeira" : digita("Mar", frame, digitar, 4);
  const semana = prog(frame, tocaSemana, 12);
  const toast = prog(frame, agendar + 9, 14);

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={8}>
          <Titulo tamanho={23}>Nova consulta</Titulo>
        </Entra>

        <Entra em={14} style={{ marginTop: 10, position: "relative", zIndex: 5 }}>
          <Rotulo>Paciente</Rotulo>
          <div
            style={{
              height: 38,
              borderRadius: 10,
              border: `1px solid ${frame >= digitar && !nomeEscolhido ? c.accent : c.lineStrong}`,
              background: c.field,
              display: "flex",
              alignItems: "center",
              gap: 8,
              padding: "0 12px",
              fontFamily: fonte.corpo,
              fontSize: 15,
              color: texto ? c.ink : c.inkFaint,
            }}
          >
            <Search size={16} color={c.inkMuted} />
            {texto || "Buscar paciente"}
            {nomeEscolhido ? <Check size={16} color={c.accent} style={{ marginLeft: "auto" }} /> : null}
          </div>
          {lista ? (
            <Entra
              em={abreLista}
              dy={6}
              duracao={8}
              style={{
                position: "absolute",
                left: 0,
                right: 0,
                top: 62,
                background: c.field,
                borderRadius: 12,
                boxShadow: "0 0 0 1px rgba(27,33,28,0.08), 0 8px 24px -6px rgba(27,33,28,0.22)",
                padding: 4,
              }}
            >
              <div
                style={{
                  position: "relative",
                  padding: "9px 10px",
                  borderRadius: 8,
                  background: frame >= escolhe - 4 ? c.accentWash : "transparent",
                  fontFamily: fonte.corpo,
                  fontSize: 15,
                  fontWeight: 500,
                  color: c.ink,
                }}
              >
                Mariana Teixeira
                <Toque em={escolhe} />
              </div>
              <div style={{ padding: "9px 10px", fontFamily: fonte.corpo, fontSize: 15, color: c.inkMuted }}>Marcos Lima</div>
            </Entra>
          ) : null}
        </Entra>

        <Entra em={horarios} style={{ marginTop: 12 }}>
          <Rotulo>Horários livres</Rotulo>
          <div style={{ display: "flex", flexWrap: "wrap", gap: 8 }}>
            <Horario hora="09:00" />
            <Horario hora="10:00" />
            <Horario hora="11:00" />
            <Horario hora="14:00" marcado={tocaHorario} toque={tocaHorario} />
            <Horario hora="15:30" />
            <Horario hora="16:00" />
          </div>
        </Entra>

        <Entra em={repetir} style={{ marginTop: 12 }}>
          <Rotulo>Repetir</Rotulo>
          <div style={{ position: "relative", display: "flex", padding: 3, borderRadius: 9999, background: "#eef2ed" }}>
            <div
              style={{
                position: "absolute",
                top: 3,
                bottom: 3,
                left: 3,
                width: "calc((100% - 6px) / 3)",
                borderRadius: 9999,
                background: c.field,
                boxShadow: "0 0 0 1px rgba(27,33,28,0.10), 0 1px 2px rgba(27,33,28,0.08)",
                translate: `${interpolate(semana, [0, 1], [0, 100])}% 0px`,
              }}
            />
            {["Não repetir", "Toda semana", "A cada 15 dias"].map((r, i) => (
              <div
                key={r}
                style={{
                  position: "relative",
                  flex: 1,
                  textAlign: "center",
                  padding: "7px 0",
                  fontFamily: fonte.corpo,
                  fontSize: 13.5,
                  fontWeight: 500,
                  color: i === 1 && semana > 0.5 ? c.ink : i === 0 && semana <= 0.5 ? c.ink : c.inkMuted,
                }}
              >
                {r}
                {i === 1 ? <Toque em={tocaSemana} /> : null}
              </div>
            ))}
          </div>
          <Entra em={tocaSemana + 6} dy={6} style={{ marginTop: 6 }}>
            <Texto tamanho={13.5} cor={c.accentInk} peso={500}>
              8 consultas · todas as quartas, 14:00
            </Texto>
          </Entra>
        </Entra>

        <Entra em={botao} ate={agendar + 1} style={{ marginTop: 10 }}>
          <Botao rotulo="Agendar" variante="primario" largura="100%" toque={agendar} style={{ height: 40 }} />
        </Entra>

        <SomSucesso em={agendar + 9} />
        <div
          style={{
            position: "absolute",
            left: 0,
            right: 0,
            bottom: -6,
            opacity: toast,
            translate: `0px ${(1 - toast) * 24}px`,
          }}
        >
          <Painel
            style={{
              background: c.field,
              padding: "11px 14px",
              display: "flex",
              alignItems: "center",
              gap: 10,
              boxShadow: "0 0 0 1px rgba(27,33,28,0.08), 0 8px 24px -6px rgba(27,33,28,0.25)",
            }}
          >
            <span
              style={{
                width: 24,
                height: 24,
                borderRadius: 9999,
                background: c.success,
                display: "inline-flex",
                alignItems: "center",
                justifyContent: "center",
              }}
            >
              <Check size={15} color="#fff" strokeWidth={3} />
            </span>
            <div>
              <Texto cor={c.ink} peso={600} tamanho={15}>
                Consulta agendada
              </Texto>
              <Texto tamanho={13}>Mariana Teixeira · 8 sessões</Texto>
            </div>
          </Painel>
        </div>
      </AreaApp>
    </CenaBase>
  );
};

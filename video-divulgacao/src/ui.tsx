import { Audio } from "@remotion/media";
import { Bell, EyeOff, Search } from "lucide-react";
import React from "react";
import { Easing, interpolate, staticFile, useCurrentFrame } from "remotion";
import { claro as c, fonte } from "./tema";

export const suave = Easing.bezier(0.16, 1, 0.3, 1);

/** Progresso 0..1 de um movimento que começa em `inicio`. */
export const prog = (frame: number, inicio: number, duracao = 16): number =>
  interpolate(frame, [inicio, inicio + duracao], [0, 1], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
    easing: suave,
  });

/** Entrada: sobe e aparece. Com `ate`, some de novo a partir desse quadro. */
export const Entra: React.FC<{
  em: number;
  dy?: number;
  duracao?: number;
  ate?: number;
  style?: React.CSSProperties;
  children: React.ReactNode;
}> = ({ em, dy = 14, duracao = 16, ate, style, children }) => {
  const frame = useCurrentFrame();
  const p = prog(frame, em, duracao);
  const saida = ate === undefined ? 1 : 1 - prog(frame, ate, 10);
  return (
    <div style={{ opacity: p * saida, translate: `0px ${(1 - p) * dy}px`, ...style }}>{children}</div>
  );
};

/** Escala de "afundar" ao toque: 1 → 0,95 → 1. */
export const usePress = (toque?: number): number => {
  const frame = useCurrentFrame();
  if (toque === undefined) return 1;
  return interpolate(frame, [toque - 3, toque, toque + 6], [1, 0.95, 1], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
};

/** Onda de toque no centro do elemento pai (que precisa ser `position: relative`) e som. */
export const Toque: React.FC<{ em: number; silencioso?: boolean; x?: string; y?: string }> = ({
  em,
  silencioso,
  x = "50%",
  y = "50%",
}) => {
  const frame = useCurrentFrame();
  const p = interpolate(frame, [em, em + 18], [0, 1], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
    easing: Easing.out(Easing.cubic),
  });
  const visivel = frame >= em && frame <= em + 18;
  return (
    <>
      {silencioso ? null : <Audio src={staticFile("audio/toque.mp3")} from={em} volume={0.45} />}
      {visivel ? (
        <span
          style={{
            position: "absolute",
            left: x,
            top: y,
            width: 40,
            height: 40,
            marginLeft: -20,
            marginTop: -20,
            borderRadius: 9999,
            background: "rgba(27,33,28,0.18)",
            boxShadow: "0 0 0 1px rgba(27,33,28,0.18)",
            opacity: 1 - p,
            scale: String(0.4 + p * 1.1),
            pointerEvents: "none",
            zIndex: 20,
          }}
        />
      ) : null}
    </>
  );
};

/** Som de "feito". */
export const SomSucesso: React.FC<{ em: number }> = ({ em }) => (
  <Audio src={staticFile("audio/sucesso.mp3")} from={em} volume={0.5} />
);

/* ---------- Marca ---------- */

export const SimboloMarca: React.FC<{
  tamanho: number;
  junta?: number;
  azulejo?: string;
  metadeA?: string;
  metadeB?: string;
}> = ({ tamanho, junta = 1, azulejo = c.accent, metadeA = "#fdfdfb", metadeB = c.ocre }) => {
  const abertura = (1 - junta) * 30;
  return (
    <svg width={tamanho} height={tamanho} viewBox="0 0 64 64" role="img" aria-label="Psique">
      <rect width="64" height="64" rx="7" fill={azulejo} />
      <path d="M10 43A22 22 0 0 1 32 21V43z" fill={metadeA} transform={`translate(${-abertura} 0)`} opacity={0.2 + 0.8 * junta} />
      <path d="M54 43A22 22 0 0 0 32 21V43z" fill={metadeB} transform={`translate(${abertura} 0)`} opacity={0.2 + 0.8 * junta} />
    </svg>
  );
};

/* ---------- Marcas de estado ---------- */

export type Forma = "agendada" | "aguardando" | "confirmada" | "realizada" | "naoCompareceu" | "vencida";

export const MarcaEstado: React.FC<{ forma: Forma; cor: string; fundo?: string; tamanho?: number }> = ({
  forma,
  cor,
  fundo = "#fff",
  tamanho = 16,
}) => (
  <svg width={tamanho} height={tamanho} viewBox="0 0 16 16" aria-hidden>
    {forma === "agendada" ? (
      <>
        <circle cx="8" cy="8" r="6.25" fill="none" stroke={cor} strokeWidth="1.5" />
        <circle cx="8" cy="8" r="1.6" fill={cor} />
      </>
    ) : null}
    {forma === "aguardando" || forma === "vencida" ? (
      <>
        <circle cx="8" cy="8" r="6.25" fill="none" stroke={cor} strokeWidth="1.5" />
        <path d="M8 1.75A6.25 6.25 0 0 0 8 14.25z" fill={cor} />
      </>
    ) : null}
    {forma === "confirmada" ? <circle cx="8" cy="8" r="7" fill={cor} /> : null}
    {forma === "realizada" ? (
      <>
        <circle cx="8" cy="8" r="7" fill={cor} />
        <path d="M4.9 8.2l2.1 2.1 4.1-4.4" fill="none" stroke={fundo} strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" />
      </>
    ) : null}
    {forma === "naoCompareceu" ? (
      <>
        <circle cx="8" cy="8" r="7" fill={cor} />
        <path d="M5.4 5.4l5.2 5.2M10.6 5.4l-5.2 5.2" stroke={fundo} strokeWidth="1.6" strokeLinecap="round" />
      </>
    ) : null}
  </svg>
);

export type Tom = "neutro" | "atencao" | "confirmado" | "concluido" | "erro";

const tons: Record<Tom, { fundo: string; texto: string; marca: string }> = {
  neutro: { fundo: "#eef2ed", texto: c.inkMuted, marca: c.inkMuted },
  atencao: { fundo: c.warningWash, texto: c.warningInk, marca: c.warning },
  confirmado: { fundo: c.accentWash, texto: c.accentInk, marca: c.accent },
  concluido: { fundo: c.successWash, texto: c.successInk, marca: c.success },
  erro: { fundo: c.dangerWash, texto: c.dangerInk, marca: c.danger },
};

/** Estado como marca desenhada + texto, em pílula (nunca só cor). */
export const Pilula: React.FC<{ forma: Forma; tom: Tom; rotulo: string }> = ({ forma, tom, rotulo }) => {
  const t = tons[tom];
  return (
    <span
      style={{
        display: "inline-flex",
        alignItems: "center",
        gap: 5,
        padding: "3px 10px 3px 7px",
        borderRadius: 9999,
        background: t.fundo,
        color: t.texto,
        fontFamily: fonte.corpo,
        fontSize: 13,
        fontWeight: 500,
        lineHeight: "18px",
        whiteSpace: "nowrap",
      }}
    >
      <MarcaEstado forma={forma} cor={t.marca} fundo={t.fundo} tamanho={14} />
      {rotulo}
    </span>
  );
};

/* ---------- Superfícies e controles ---------- */

export const Painel: React.FC<{ destaque?: boolean; style?: React.CSSProperties; children: React.ReactNode }> = ({
  destaque,
  style,
  children,
}) => (
  <div
    style={{
      background: destaque ? c.accentWash : c.surface,
      border: `1px solid ${destaque ? c.accentLine : c.line}`,
      borderRadius: 14,
      ...style,
    }}
  >
    {children}
  </div>
);

export const Titulo: React.FC<{ tamanho?: number; style?: React.CSSProperties; children: React.ReactNode }> = ({
  tamanho = 22,
  style,
  children,
}) => (
  <div
    style={{
      fontFamily: fonte.titulo,
      fontWeight: 600,
      fontSize: tamanho,
      lineHeight: 1.25,
      letterSpacing: "-0.015em",
      color: c.ink,
      ...style,
    }}
  >
    {children}
  </div>
);

export const Texto: React.FC<{ tamanho?: number; cor?: string; peso?: number; style?: React.CSSProperties; children: React.ReactNode }> = ({
  tamanho = 15,
  cor = c.inkMuted,
  peso = 400,
  style,
  children,
}) => (
  <div style={{ fontFamily: fonte.corpo, fontSize: tamanho, fontWeight: peso, color: cor, lineHeight: 1.4, ...style }}>
    {children}
  </div>
);

export const Botao: React.FC<{
  rotulo: string;
  variante?: "primario" | "secundario" | "discreto";
  icone?: React.ReactNode;
  toque?: number;
  largura?: number | string;
  style?: React.CSSProperties;
}> = ({ rotulo, variante = "secundario", icone, toque, largura, style }) => {
  const escala = usePress(toque);
  const primario = variante === "primario";
  return (
    <div
      style={{
        position: "relative",
        display: "inline-flex",
        alignItems: "center",
        justifyContent: "center",
        gap: 6,
        height: 36,
        padding: "0 14px",
        width: largura,
        borderRadius: 10,
        fontFamily: fonte.corpo,
        fontSize: 15,
        fontWeight: 500,
        whiteSpace: "nowrap",
        background: primario ? c.accent : variante === "secundario" ? c.field : "transparent",
        color: primario ? c.onAccent : c.ink,
        border: variante === "secundario" ? `1px solid ${c.lineStrong}` : "1px solid transparent",
        scale: String(escala),
        ...style,
      }}
    >
      {icone}
      {rotulo}
      {toque === undefined ? null : <Toque em={toque} />}
    </div>
  );
};

/** Cabeçalho do app no celular: marca à esquerda e ícones à direita. */
export const CabecalhoApp: React.FC<{ toqueOlho?: number }> = ({ toqueOlho }) => (
  <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", height: 40 }}>
    <div style={{ display: "flex", alignItems: "center", gap: 8 }}>
      <SimboloMarca tamanho={26} />
      <span style={{ fontFamily: fonte.titulo, fontWeight: 600, fontSize: 22, color: c.ink, letterSpacing: "-0.01em" }}>psique</span>
    </div>
    <div style={{ display: "flex", gap: 14, color: c.ink }}>
      <Icone nome="busca" />
      <span style={{ position: "relative", display: "inline-flex" }}>
        <Icone nome="olho" />
        {toqueOlho === undefined ? null : <Toque em={toqueOlho} />}
      </span>
      <Icone nome="sino" />
    </div>
  </div>
);

const Icone: React.FC<{ nome: "busca" | "olho" | "sino" }> = ({ nome }) => {
  const props = { size: 21, strokeWidth: 1.8 };
  if (nome === "busca") return <Search {...props} />;
  if (nome === "olho") return <EyeOff {...props} />;
  return <Bell {...props} />;
};

/** Linha de lista com régua entre itens. */
export const Linha: React.FC<{ ultima?: boolean; style?: React.CSSProperties; children: React.ReactNode }> = ({
  ultima,
  style,
  children,
}) => (
  <div style={{ borderBottom: ultima ? "none" : `1px solid ${c.line}`, padding: "10px 14px", ...style }}>{children}</div>
);

/** Digita `texto` caractere por caractere a partir de `inicio`. */
export const digita = (texto: string, frame: number, inicio: number, quadrosPorLetra = 3): string => {
  const n = Math.max(0, Math.min(texto.length, Math.floor((frame - inicio) / quadrosPorLetra) + 1));
  return frame < inicio ? "" : texto.slice(0, n);
};

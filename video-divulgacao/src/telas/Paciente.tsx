import { ChevronRight, Lock } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c, fonte } from "../tema";
import { Entra, Linha, Painel, Pilula, prog, Texto, Titulo } from "../ui";

const ID = "paciente";
const LARGURA_ABA = 86;
const abas = ["Resumo", "Consultas", "Financeiro", "Documentos"];

const Par: React.FC<{ rotulo: string; direita: React.ReactNode; ultima?: boolean }> = ({ rotulo, direita, ultima }) => (
  <Linha ultima={ultima} style={{ height: 44, boxSizing: "border-box", display: "flex", alignItems: "center", justifyContent: "space-between" }}>
    <Texto tamanho={15} cor={c.ink}>
      {rotulo}
    </Texto>
    {direita}
  </Linha>
);

const Valor: React.FC<{ children: string }> = ({ children }) => (
  <span style={{ fontFamily: fonte.corpo, fontWeight: 600, fontSize: 15, color: c.ink, fontVariantNumeric: "tabular-nums" }}>{children}</span>
);

const conteudos: React.ReactNode[] = [
  <>
    <Par rotulo="Próxima consulta" direita={<Valor>Qui, 22 out · 16:30</Valor>} />
    <Par rotulo="Sessões no último ano" direita={<Valor>38</Valor>} />
    <Par rotulo="Faltas" direita={<Valor>1</Valor>} />
    <Par rotulo="Em aberto" direita={<Valor>1 cobrança</Valor>} ultima />
  </>,
  <>
    <Par rotulo="21/10 · Psicoterapia" direita={<Pilula forma="realizada" tom="concluido" rotulo="Realizada" />} />
    <Par rotulo="14/10 · Psicoterapia" direita={<Pilula forma="realizada" tom="concluido" rotulo="Realizada" />} />
    <Par rotulo="07/10 · Psicoterapia" direita={<Pilula forma="naoCompareceu" tom="erro" rotulo="Não compareceu" />} />
    <Par rotulo="30/09 · Psicoterapia" direita={<Pilula forma="realizada" tom="concluido" rotulo="Realizada" />} ultima />
  </>,
  <>
    <Par rotulo="Sessão de 21/10" direita={<Pilula forma="aguardando" tom="atencao" rotulo="Pendente" />} />
    <Par rotulo="Sessão de 14/10" direita={<Pilula forma="realizada" tom="concluido" rotulo="Recebido" />} />
    <Par rotulo="Sessão de 07/10" direita={<Pilula forma="realizada" tom="concluido" rotulo="Recebido" />} />
    <Par rotulo="Recibo do mês" direita={<Pilula forma="confirmada" tom="confirmado" rotulo="Disponível" />} ultima />
  </>,
  <>
    <Par rotulo="Declaração de comparecimento" direita={<Pilula forma="agendada" tom="neutro" rotulo="Rascunho" />} />
    <Par rotulo="Termo de consentimento" direita={<Pilula forma="realizada" tom="concluido" rotulo="Assinado" />} />
    <Par rotulo="Recibo de outubro" direita={<Pilula forma="confirmada" tom="confirmado" rotulo="Emitido" />} />
    <Par rotulo="Encaminhamento" direita={<Pilula forma="agendada" tom="neutro" rotulo="Rascunho" />} ultima />
  </>,
];

export const Paciente: React.FC = () => {
  const frame = useCurrentFrame();
  const t1 = quando(ID, 6, -4);
  const t2 = quando(ID, 7, -4);
  const t3 = quando(ID, 8, -4);
  const pos = prog(frame, t1, 12) + prog(frame, t2, 12) + prog(frame, t3, 12);
  const ativa = Math.round(pos);

  const opacidade = (i: number): number => {
    const entra = i === 0 ? 1 : prog(frame, [t1, t2, t3][i - 1], 8);
    const sai = i === 3 ? 0 : prog(frame, [t1, t2, t3][i], 8);
    return entra * (1 - sai);
  };

  const prontuario = quando(ID, 11, -6);
  const restrito = quando(ID, 13, -4);

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={8} style={{ display: "flex", alignItems: "center", gap: 12 }}>
          <div
            style={{
              width: 50,
              height: 50,
              borderRadius: 9999,
              background: c.accentWash,
              border: `1px solid ${c.accentLine}`,
              color: c.accentInk,
              fontFamily: fonte.titulo,
              fontWeight: 600,
              fontSize: 19,
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
            }}
          >
            MT
          </div>
          <div>
            <Titulo tamanho={22}>Mariana Teixeira</Titulo>
            <Texto tamanho={14}>Psicoterapia individual · Presencial</Texto>
          </div>
        </Entra>

        <Entra em={16} style={{ marginTop: 10 }}>
          <div style={{ position: "relative", display: "flex", borderBottom: `1px solid ${c.line}` }}>
            {abas.map((a, i) => (
              <div
                key={a}
                style={{
                  width: LARGURA_ABA,
                  height: 36,
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontFamily: fonte.corpo,
                  fontSize: 14,
                  fontWeight: 500,
                  color: i === ativa ? c.accentInk : c.inkMuted,
                }}
              >
                {a}
              </div>
            ))}
            <div
              style={{
                position: "absolute",
                left: 0,
                bottom: -1,
                width: LARGURA_ABA,
                height: 3,
                borderRadius: 3,
                background: c.accent,
                translate: `${pos * LARGURA_ABA}px 0px`,
              }}
            />
          </div>
        </Entra>

        <Entra em={22} style={{ marginTop: 10 }}>
          <Painel style={{ position: "relative", height: 178, overflow: "hidden" }}>
            {conteudos.map((nodo, i) => (
              <div key={i} style={{ position: i === 0 ? "relative" : "absolute", inset: i === 0 ? undefined : 0, opacity: opacidade(i) }}>
                {nodo}
              </div>
            ))}
          </Painel>
        </Entra>

        <Entra em={prontuario} style={{ marginTop: 12 }}>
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
              <Lock size={19} />
            </div>
            <div style={{ flex: 1 }}>
              <Titulo tamanho={17}>Prontuário</Titulo>
              <Texto tamanho={13.5} style={{ opacity: 1 }}>
                {frame >= restrito ? "Só o psicólogo acessa" : "Sessões e evolução"}
              </Texto>
            </div>
            <ChevronRight size={20} color={c.inkMuted} />
          </Painel>
        </Entra>
      </AreaApp>
    </CenaBase>
  );
};

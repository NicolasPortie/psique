import { FileText } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c, fonte } from "../tema";
import { Botao, Entra, Linha, MarcaEstado, Painel, Pilula, prog, SomSucesso, Texto, Titulo } from "../ui";

const ID = "financeiro";

const real = (v: number): string =>
  "R$ " + Math.round(v).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

const Total: React.FC<{
  forma: "realizada" | "aguardando" | "vencida";
  cor: string;
  rotulo: string;
  valor: number;
  ultima?: boolean;
}> = ({ forma, cor, rotulo, valor, ultima }) => (
  <Linha ultima={ultima} style={{ height: 33, boxSizing: "border-box", padding: "0 14px", display: "flex", alignItems: "center", justifyContent: "space-between" }}>
    <span style={{ display: "flex", alignItems: "center", gap: 7, fontFamily: fonte.corpo, fontSize: 14.5, color: c.inkMuted }}>
      <MarcaEstado forma={forma} cor={cor} />
      {rotulo}
    </span>
    <span style={{ fontFamily: fonte.corpo, fontWeight: 600, fontSize: 16, color: c.ink, fontVariantNumeric: "tabular-nums" }}>
      {real(valor)}
    </span>
  </Linha>
);

const Cobranca: React.FC<{
  nome: string;
  data: string;
  valor: string;
  inicial: "pendente" | "vencido";
  recebeEm: number;
  emiteEm?: number;
  ultima?: boolean;
}> = ({ nome, data, valor, inicial, recebeEm, emiteEm, ultima }) => {
  const frame = useCurrentFrame();
  const recebido = frame >= recebeEm + 9;
  return (
    <Linha ultima={ultima} style={{ height: 74, boxSizing: "border-box", display: "flex", alignItems: "center", gap: 8 }}>
      <div style={{ flex: 1, minWidth: 0 }}>
        <Titulo tamanho={16.5}>{nome}</Titulo>
        <Texto tamanho={13}>Sessão de {data}</Texto>
        <Texto tamanho={14.5} cor={c.ink} peso={600} style={{ fontVariantNumeric: "tabular-nums" }}>
          {valor}
        </Texto>
      </div>
      <div style={{ display: "flex", flexDirection: "column", alignItems: "flex-end", gap: 6 }}>
        {recebido ? (
          <Pilula forma="realizada" tom="concluido" rotulo="Recebido" />
        ) : inicial === "pendente" ? (
          <Pilula forma="aguardando" tom="atencao" rotulo="Pendente" />
        ) : (
          <Pilula forma="vencida" tom="erro" rotulo="Vencido" />
        )}
        {recebido ? (
          <Botao rotulo="Emitir recibo" variante="discreto" icone={<FileText size={15} />} toque={emiteEm} style={{ height: 28, padding: "0 6px", fontSize: 14 }} />
        ) : (
          <Botao rotulo="Receber" toque={recebeEm} style={{ height: 28, padding: "0 12px", fontSize: 14 }} />
        )}
      </div>
    </Linha>
  );
};

export const Financeiro: React.FC = () => {
  const frame = useCurrentFrame();
  const r1 = quando(ID, 3, 3);
  const emite = quando(ID, 7);
  const sai = quando(ID, 10, -2);
  const r2 = quando(ID, 11, 6);
  const r3 = quando(ID, 13, -2);

  const recebido = 580 + 180 * prog(frame, r1 + 2, 14) + 180 * prog(frame, r2 + 2, 14) + 220 * prog(frame, r3 + 2, 14);
  const aReceber = 360 - 180 * prog(frame, r1 + 2, 14) - 180 * prog(frame, r2 + 2, 14);
  const vencido = 220 - 220 * prog(frame, r3 + 2, 14);

  const entrada = prog(frame, emite + 3, 16);
  const saida = prog(frame, sai, 8);
  const sheet = entrada * (1 - saida);

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={8}>
          <Titulo tamanho={23}>Financeiro</Titulo>
        </Entra>

        <Entra em={14} style={{ marginTop: 8 }}>
          <Painel style={{ overflow: "hidden" }}>
            <Total forma="realizada" cor={c.success} rotulo="Recebido" valor={recebido} />
            <Total forma="aguardando" cor={c.warning} rotulo="A receber" valor={aReceber} />
            <Total forma="vencida" cor={c.danger} rotulo="Vencido" valor={vencido} ultima />
          </Painel>
        </Entra>

        <Entra em={20} style={{ marginTop: 10 }}>
          <Painel style={{ overflow: "hidden" }}>
            <Cobranca nome="Mariana Teixeira" data="21/10/2026" valor="R$ 180,00" inicial="pendente" recebeEm={r1} emiteEm={emite} />
            <Cobranca nome="Lucas Andrade" data="21/10/2026" valor="R$ 180,00" inicial="pendente" recebeEm={r2} />
            <Cobranca nome="Juliana Rocha" data="20/10/2026" valor="R$ 220,00" inicial="vencido" recebeEm={r3} ultima />
          </Painel>
        </Entra>

        <SomSucesso em={r1 + 4} />
        <SomSucesso em={r2 + 4} />
        <SomSucesso em={r3 + 4} />

        {sheet > 0.01 ? (
          <div
            style={{
              position: "absolute",
              left: -4,
              right: -4,
              top: 52,
              height: 232,
              opacity: Math.min(1, entrada * 2.5) * (1 - saida),
              translate: `0px ${(1 - entrada) * 110 + saida * 30}px`,
              background: c.field,
              borderRadius: 20,
              padding: "18px 20px",
              boxSizing: "border-box",
              boxShadow: "0 0 0 1px rgba(27,33,28,0.08), 0 -4px 30px -6px rgba(27,33,28,0.3)",
              zIndex: 30,
            }}
          >
            <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
              <Titulo tamanho={22}>Recibo</Titulo>
              <Pilula forma="realizada" tom="concluido" rotulo="Emitido" />
            </div>
            <div style={{ height: 1, background: c.line, margin: "12px 0" }} />
            <Texto tamanho={15} cor={c.ink} style={{ lineHeight: 1.5 }}>
              Recebi de <b>Mariana Teixeira</b> a quantia de <b>R$ 180,00</b>, referente à sessão de psicoterapia realizada em 21/10/2026.
            </Texto>
            <div style={{ marginTop: 24 }}>
              <div style={{ width: 180, height: 1, background: c.ink }} />
              <Texto tamanho={13.5} style={{ marginTop: 4 }}>
                Helena Duarte · Psicóloga
              </Texto>
            </div>
          </div>
        ) : null}
      </AreaApp>
    </CenaBase>
  );
};

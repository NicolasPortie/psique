import { Check, X } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c } from "../tema";
import { Botao, Entra, Linha, Painel, Pilula, SomSucesso, Texto, Titulo } from "../ui";

const ID = "fechar";

const Sessao: React.FC<{
  nome: string;
  meta: string;
  acao: "realizada" | "faltou";
  toque: number;
  em: number;
  ultima?: boolean;
}> = ({ nome, meta, acao, toque, em, ultima }) => {
  const frame = useCurrentFrame();
  const feita = frame >= toque + 9;
  return (
    <Entra em={em} dy={10}>
      <Linha ultima={ultima} style={{ padding: "11px 14px", height: 99, boxSizing: "border-box" }}>
        <Titulo tamanho={17}>{nome}</Titulo>
        <Texto tamanho={13.5} style={{ marginBottom: 9 }}>
          {meta}
        </Texto>
        {feita ? (
          <Entra em={toque + 9} dy={4} duracao={10}>
            {acao === "realizada" ? (
              <Pilula forma="realizada" tom="concluido" rotulo="Realizada" />
            ) : (
              <Pilula forma="naoCompareceu" tom="erro" rotulo="Não compareceu" />
            )}
          </Entra>
        ) : (
          <div style={{ display: "flex", gap: 8 }}>
            <Botao
              rotulo="Realizada"
              icone={<Check size={16} />}
              toque={acao === "realizada" ? toque : undefined}
              style={{ height: 34 }}
            />
            <Botao
              rotulo="Faltou"
              icone={<X size={16} />}
              toque={acao === "faltou" ? toque : undefined}
              style={{ height: 34 }}
            />
          </div>
        )}
      </Linha>
    </Entra>
  );
};

export const Fechar: React.FC = () => {
  const frame = useCurrentFrame();
  const t1 = quando(ID, 5);
  const t2 = quando(ID, 7);
  const t3 = quando(ID, 10);
  const emDia = frame >= t3 + 10;

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <Entra em={8}>
          <Titulo tamanho={20}>Sessões para fechar</Titulo>
          <div style={{ height: 22, marginTop: 1 }}>
            {emDia ? (
              <Entra em={t3 + 10} dy={4} duracao={10}>
                <Texto cor={c.successInk} peso={500} tamanho={14.5} style={{ display: "flex", alignItems: "center", gap: 5 }}>
                  <Check size={15} strokeWidth={3} /> Tudo em dia
                </Texto>
              </Entra>
            ) : (
              <Texto tamanho={14.5}>3 consultas já terminaram sem desfecho</Texto>
            )}
          </div>
        </Entra>

        <div style={{ marginTop: 12 }}>
          <Painel style={{ overflow: "hidden" }}>
            <Sessao nome="Lucas Andrade" meta="09:00 · Psicoterapia individual" acao="realizada" toque={t1} em={14} />
            <Sessao nome="Mariana Teixeira" meta="10:30 · Psicoterapia individual" acao="faltou" toque={t2} em={20} />
            <Sessao nome="Juliana Rocha" meta="11:30 · Retorno · Online" acao="realizada" toque={t3} em={26} ultima />
          </Painel>
        </div>
        <SomSucesso em={t1 + 3} />
        <SomSucesso em={t3 + 3} />
      </AreaApp>
    </CenaBase>
  );
};

import { Video } from "lucide-react";
import React from "react";
import { useCurrentFrame } from "remotion";
import { quando } from "../cenas";
import { AreaApp, CenaBase } from "../CenaBase";
import { claro as c, fonte } from "../tema";
import { Botao, Entra, Linha, Painel, Pilula, prog, Texto, Titulo } from "../ui";

const ID = "hoje";

const Item: React.FC<{ hora: string; nome: string; meta: string; estado: React.ReactNode; ultima?: boolean }> = ({
  hora,
  nome,
  meta,
  estado,
  ultima,
}) => (
  <Linha ultima={ultima} style={{ display: "flex", alignItems: "center", gap: 12, padding: "9px 14px" }}>
    <div style={{ width: 46, fontFamily: fonte.corpo, fontWeight: 600, fontSize: 16, color: c.ink, fontVariantNumeric: "tabular-nums" }}>
      {hora}
    </div>
    <div style={{ flex: 1, minWidth: 0 }}>
      <Texto cor={c.ink} peso={500} tamanho={15}>
        {nome}
      </Texto>
      <Texto tamanho={12.5} style={{ marginBottom: 3 }}>
        {meta}
      </Texto>
      {estado}
    </div>
  </Linha>
);

export const Hoje: React.FC = () => {
  const frame = useCurrentFrame();
  const agenda = quando(ID, 13, -8);
  const rolagem = prog(frame, agenda, 24) * -84;

  return (
    <CenaBase id={ID}>
      <AreaApp>
        <div style={{ translate: `0px ${rolagem}px` }}>
          <Entra em={8} ate={agenda - 2}>
            <Titulo tamanho={26}>Bom dia, Helena</Titulo>
            <Texto style={{ marginTop: 2 }}>Quarta-feira, 21 de outubro</Texto>
          </Entra>

          <Entra em={quando(ID, 3, -4)} style={{ marginTop: 14 }}>
            <Painel destaque style={{ padding: 14 }}>
              <Texto tamanho={13} cor={c.accentInk} peso={500}>
                Próxima sessão · Hoje às 14:00
              </Texto>
              <Titulo tamanho={21} style={{ marginTop: 3 }}>
                Mariana Teixeira
              </Titulo>
              <Texto tamanho={14} style={{ marginTop: 1 }}>
                14:00–14:50 · Psicoterapia individual · Online
              </Texto>
              <div style={{ marginTop: 8 }}>
                <Pilula forma="confirmada" tom="confirmado" rotulo="Confirmada" />
              </div>
              <div style={{ marginTop: 10, display: "flex", alignItems: "center", gap: 12 }}>
                <Botao rotulo="Entrar na sessão" variante="primario" icone={<Video size={17} />} toque={quando(ID, 17)} />
                <Texto cor={c.inkMuted} peso={500} tamanho={14}>
                  Ficha do paciente
                </Texto>
              </div>
            </Painel>
          </Entra>

          <Entra em={agenda} style={{ marginTop: 16 }}>
            <Titulo tamanho={17} style={{ marginBottom: 8 }}>
              Agenda de hoje
            </Titulo>
            <Painel style={{ overflow: "hidden" }}>
              <Item
                hora="14:00"
                nome="Mariana Teixeira"
                meta="Psicoterapia individual · Online"
                estado={<Pilula forma="confirmada" tom="confirmado" rotulo="Confirmada" />}
              />
              <Item
                hora="16:30"
                nome="Lucas Andrade"
                meta="Retorno · Presencial"
                estado={<Pilula forma="agendada" tom="neutro" rotulo="Agendada" />}
                ultima
              />
            </Painel>
          </Entra>
        </div>
      </AreaApp>
    </CenaBase>
  );
};

import { useCallback, useEffect, useRef } from 'react';
import { useBlocker } from 'react-router';

import { Confirmacao } from '../ui/dialogo';

/**
 * Prevenção de erro: quem sai de um formulário com alterações não salvas é perguntado antes
 * (navegação interna, com o diálogo do sistema; fechar ou recarregar a aba, com o aviso do navegador).
 * Depois de salvar, chame `liberar()` antes de navegar para não perguntar à toa.
 */
export function useConfirmarSaida(ativo: boolean) {
  const liberado = useRef(false);
  const deveBloquear = useCallback(
    ({ currentLocation, nextLocation }: { currentLocation: { pathname: string }; nextLocation: { pathname: string } }) =>
      ativo && !liberado.current && currentLocation.pathname !== nextLocation.pathname,
    [ativo],
  );
  const bloqueio = useBlocker(deveBloquear);

  useEffect(() => {
    if (!ativo) return;
    const avisar = (evento: BeforeUnloadEvent) => {
      if (liberado.current) return;
      evento.preventDefault();
    };
    window.addEventListener('beforeunload', avisar);
    return () => window.removeEventListener('beforeunload', avisar);
  }, [ativo]);

  const liberar = useCallback(() => {
    liberado.current = true;
  }, []);

  const dialogo = (
    <Confirmacao
      aberto={bloqueio.state === 'blocked'}
      aoMudar={(aberto) => {
        if (!aberto && bloqueio.state === 'blocked') bloqueio.reset();
      }}
      titulo="Sair sem salvar?"
      descricao="As alterações deste formulário ainda não foram salvas e serão perdidas."
      rotuloCancelar="Continuar editando"
      rotuloConfirmar="Sair sem salvar"
      perigoso
      aoConfirmar={() => {
        if (bloqueio.state === 'blocked') bloqueio.proceed();
      }}
    />
  );

  return { dialogo, liberar };
}

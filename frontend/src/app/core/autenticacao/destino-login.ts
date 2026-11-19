const PADRAO = '/painel';

/**
 * Leva ao login lembrando onde a pessoa estava, para voltar lá depois de entrar
 * (sessão expirada, link aberto sem estar logado). O próprio painel não precisa ser lembrado.
 */
export function rotaDeLogin(destino: string) {
  const seguro = destinoSeguro(destino);
  return seguro === PADRAO ? '/login' : `/login?voltar=${encodeURIComponent(seguro)}`;
}

/** Só aceita caminhos internos do app; qualquer outra coisa (outro site, `//host`, `\`) volta ao painel. */
export function destinoSeguro(valor: string | null | undefined) {
  if (!valor || !valor.startsWith('/') || valor.startsWith('//') || valor.includes('\\'))
    return PADRAO;
  if (valor === '/login' || valor.startsWith('/login?') || valor.startsWith('/login/'))
    return PADRAO;
  return valor;
}

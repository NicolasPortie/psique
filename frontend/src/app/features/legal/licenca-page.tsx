import { Link } from 'react-router';

import licenca from '../../../../../LICENSE?raw';

export default function LicencaPage() {
  return (
    <article className="grid gap-4">
      <h1 className="text-2xl font-semibold">Licença MIT</h1>
      <pre lang="en" className="whitespace-pre-wrap break-words font-sans text-sm text-ink-muted">{licenca.trim()}</pre>
      <Link to="/login" className="justify-self-start inline-flex min-h-11 items-center">Voltar ao consultório</Link>
    </article>
  );
}

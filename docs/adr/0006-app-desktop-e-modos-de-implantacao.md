# 0006. App desktop (Electron) e dois modos de implantação

Em 2 de dezembro de 2026, o responsável pelo projeto decidiu que a Psique deve
rodar de duas formas, a partir do mesmo código, escolhidas por configuração
(`Implantacao:Modo`):

- **Hospedado** (padrão): servidor próprio ou VPS, com Docker Compose, SQL
  Server, Redis, Caddy (HTTPS) e e-mail. É o modo descrito até aqui; a instalação
  passa a ser um único script (`infra/instalar.sh`).
- **Local**: aplicativo desktop para Windows, instalado no computador do
  consultório, sem Docker, sem domínio e sem e-mail.

Um PWA foi descartado pelo responsável. Entre Electron e Tauri, ficou o
Electron: a casca é escrita em TypeScript, como o front, não exige Rust para
compilar e o Playwright já usado no projeto consegue dirigi-la. O custo é um
instalador maior e mais memória em uso, irrelevantes num único computador.

## O que o modo Local muda

| Parte | Hospedado | Local |
| --- | --- | --- |
| Janela | Navegador | Electron, carregando a SPA servida pela própria API |
| API | Contêiner, atrás do nginx/Caddy | Processo filho do Electron, ouvindo só em `127.0.0.1` |
| Banco | SQL Server em contêiner | SQL Server LocalDB, com o mesmo provedor do EF Core |
| Migrações | Contêiner `migracoes` | Aplicadas pela API ao subir |
| Estado temporário | Redis | Memória do processo (há uma única instância) |
| Chaves da Data Protection | Redis, cifradas por certificado PFX | Pasta de dados do usuário, cifradas pela DPAPI do Windows |
| Segredos (JWT, hash) | `.env` gerado no servidor | Gerados no primeiro uso e guardados com `safeStorage` (DPAPI) |
| Primeira conta | Cadastro com código por e-mail | Tela de primeiro acesso, sem e-mail |
| Senha esquecida | Link por e-mail | Código de recuperação entregue no primeiro acesso |

As regras de negócio, a autorização, o isolamento por `ContaPsicologoId`, a cifra
de colunas e a auditoria são os mesmos nos dois modos. O modo Local nunca roda
como `Development`: o código fixo de cadastro e os demais atalhos de
desenvolvimento não valem nele.

### Exceção à regra do Redis

O `AGENTS.md` exige Redis para tentativas de login, bloqueios, tokens
descartáveis e revogação de sessão, aceitando memória só em Development. No modo
Local há exatamente um processo da API, iniciado pelo Electron com trava de
instância única. A memória do processo cumpre o mesmo papel, sem coordenação
entre instâncias. O efeito colateral aceito é que bloqueios e sessões em memória
somem quando o app fecha. No modo Local sem Redis a pessoa entra novamente
quando reabre o aplicativo.

### Primeiro acesso

O app desktop é open source, distribuído sob a licença MIT. O primeiro acesso
pede e-mail e senha e não exige nem registra aceite de termos de serviço.
A licença fica disponível no aplicativo e acompanha a distribuição.

Sem e-mail, a primeira conta é criada pela tela de primeiro acesso. A API só
aceita o pedido quando todas as condições abaixo valem. A rota retorna 404 no
modo Hospedado ou com um token incorreto. Com token correto e consultório já
configurado, retorna 409. A proteção de loopback, host e origem responde 403.

1. modo Local;
2. conexão vinda de endereço de loopback;
3. nenhuma pessoa cadastrada no banco, conferido sob trava (`sp_getapplock`);
4. token de instalação correto. O Electron gera um token aleatório a cada
   abertura, passa-o à API por variável de ambiente e à página pelo preload.
   Outro programa do computador não o conhece.

Contas da equipe continuam sendo criadas pela psicóloga em Configurações >
Equipe, com senha definida por ela. O cadastro público fica desligado no modo
Local.

### Recuperação de acesso

Uma psicóloga sem acesso ao próprio consultório perde os prontuários, então o
modo Local não pode depender de e-mail para recuperar a senha. O primeiro acesso
entrega um código de recuperação, mostrado uma única vez, cujo hash fica no
banco. Com e-mail e código, a pessoa define uma nova senha; as sessões abertas
são revogadas e um novo código é entregue. As tentativas são limitadas como as
de login.

### Segurança em repouso

O LocalDB não tem TDE. Os dados pessoais e clínicos já chegam cifrados ao banco
pela API, e as chaves ficam protegidas pela DPAPI, ligadas à conta do Windows.
Recomenda-se BitLocker no computador do consultório. O LocalDB é por usuário do
Windows: quem usar outro usuário do Windows não vê o mesmo banco.

## Fora da primeira versão

- **Acesso de outros computadores da rede.** O cookie de sessão é `Secure`
  fora do loopback, e o navegador só oferece contexto seguro (Web Locks, cookie)
  em HTTPS. Na rede local não há certificado confiável. O caminho previsto é
  instalar o app nos outros computadores em modo cliente, pareado ao computador
  principal por um código, com o certificado deste fixado pelo Electron. A API já
  recebe endereço e TLS por configuração para isso.
- Backup automático no modo Local.
- Atualização automática do app.
- Instalação automática do LocalDB: se faltar, o app explica como instalar.

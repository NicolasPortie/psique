# Psique no Windows

## Instalar e abrir

Use a Psique em uma conta do Windows com o SQL Server Express LocalDB instalado.
Escolha o componente LocalDB do SQL Server Express e instale-o antes de abrir
a Psique. Depois, execute o instalador `Psique Setup 0.3.0.exe` e abra o app
pelo menu Iniciar. A configuração do consultório é feita na janela da Psique.

No primeiro acesso, informe o e-mail e crie uma senha. Guarde o código de
recuperação em um lugar seguro. Para redefinir a senha, use **Esqueci minha
senha** e informe o e-mail e o código. A recuperação encerra as sessões
anteriores e entrega um código que substitui o anterior.

A Psique é distribuída sob a [licença MIT](../../LICENSE). Ela pode ser
consultada no rodapé da tela de acesso, sem exigir aceite.

O banco `PsiqueDesktop` pertence à instância `MSSQLLocalDB` do usuário do Windows.
Os segredos e o chaveiro ficam em `%APPDATA%\Psique\consultorio`, protegidos pela
conta do Windows. Instale versões novas sobre a mesma conta e mantenha essa
pasta e o banco. Para preservar acesso aos dados, conserve o banco, o chaveiro
e os segredos juntos. A primeira versão atende somente neste computador.
O backup automático local e o acesso por outros computadores estão fora
desta versão.

## Gerar o instalador

Na raiz do repositório, em Windows x64 com Node.js 24, npm e .NET SDK 10:

```powershell
npm ci --prefix frontend
npm ci --prefix desktop
npm --prefix desktop run package:win
```

O instalador NSIS fica em `desktop/release/` e inclui a casca Electron, a
publicação autossuficiente da API e a SPA. O workflow `desktop-windows` repete
o empacotamento e exercita a instalação com LocalDB em um runner Windows.
Sem um certificado de assinatura configurado para o build, o instalador
resultante é distribuído sem assinatura.

## Ensaiar antes de distribuir

Use um Windows descartável com LocalDB e dados fictícios. O roteiro do workflow
instala o NSIS, verifica saúde e loopback, tenta abrir uma segunda instância,
configura a primeira conta, fecha o aplicativo e reinstala. Depois confirma a
persistência do chaveiro e da conta, a rotação do código de recuperação e a
revogação de sessões. Também verifique em uma máquina sem LocalDB se a mensagem
de inicialização orienta como instalar a dependência. De outro computador,
confirme que a porta escolhida pela API não aceita conexões.

Consulte os registros de execução nos [tickets de desktop e validação](../../.scratch/implantacao-desktop/spec.md).

## Evidências desta revisão

O TypeScript da casca, a publicação autossuficiente da API para Windows x64
e a montagem dos arquivos do pacote passaram no Linux. O Chromium verificou
o roteamento e a acessibilidade da SPA com respostas simuladas do modo Local.
A homologação ainda depende do teste do instalador em Windows com LocalDB e
DPAPI, inclusive persistência após reinstalação e diagnóstico sem LocalDB.

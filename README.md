# Brisa

**Um feed realmente seu. Focado nos conteúdos que você se inscreveu pra assistir.**

Um jeito calmo de assistir YouTube no **Mac** e no **Windows**.

![O Brisa aberto nas Inscrições: grade com os vídeos mais novos dos canais assinados](docs/inscricoes.png)

O Brisa abre o YouTube numa janela limpa: a página inicial é o feed das suas inscrições, os Shorts não aparecem e o vídeo ganha espaço.

| | Mac | Windows |
|---|---|---|
| Sistema | macOS 13 (Ventura) ou mais novo, chip Apple e Intel | Windows 10 e 11 |
| Feito com | Swift, AppKit e WebKit. No macOS 26, a barra usa o Liquid Glass | C#, WPF e WebView2 (o Edge que já vem no Windows) |
| Autor | [pinhoco](https://github.com/pinhoco/Brisa), o projeto original | [MarcosPereira97](https://github.com/MarcosPereira97/Brisa/tree/windows), um fork |

As duas versões usam os mesmos `web/estilo.css` e `web/tela.js`. Quase tudo o que muda a cara do YouTube vale para os dois sistemas.

> O Brisa não é afiliado ao YouTube nem ao Google. YouTube é marca do Google LLC. O app mostra o site do YouTube, com a sua conta, dentro de uma janela própria.

## O que ele faz

Nos dois sistemas:

- **Seu feed primeiro.** O app já abre nos vídeos dos canais que você assina, em ordem de data, do mais novo pro mais antigo, sem a seção "Mais relevantes" no meio.
- **Sem Shorts.** Eles somem das listas, das buscas e dos canais. Link de Short abre como vídeo normal.
- **Abas na barra de cima:** Inscrições, Assistir mais tarde, Indicações (a página inicial do YouTube), Histórico, Playlists, Canais e Música. Dá pra esconder as que você não usa.
- **YouTube Music numa aba.** A aba Música abre o YouTube Music com a mesma conta, já logado. A música continua tocando enquanto você navega pelas outras abas, e a busca da barra procura no Music quando ele está aberto.
- **Página do vídeo arejada:** player de borda a borda, no formato do vídeo, com descrição e comentários embaixo e as recomendações ao lado. As recomendações podem ser desligadas, pra ficar só o player e os comentários.
- **Modo cinema:** só o vídeo na janela, com controles que somem sozinhos.
- **Grade que se adapta à janela:** de 1 a 6 colunas, conforme a largura.
- **Tema claro e escuro** e **zoom da interface**.
- **Português, inglês e espanhol.** O app segue o idioma do sistema. Nos ajustes dá pra escolher outro, e aí os botões do YouTube e do YouTube Music mudam junto.
- **Sua conta fica no seu computador.** O login é feito com a sua conta do Google, dentro do app, e fica salvo só na sua máquina. O Brisa não coleta nem envia dado nenhum.

Só no Mac:

- **Pré-carregamento das abas** (opcional): as abas carregam por trás e a troca fica instantânea. Cada aba carregada usa uns 400 a 650 MB de memória, por isso vem desligado.
- **Foto da sua conta** no botão do canto da barra.

Pra montar uma fila, use a do próprio YouTube: passe o mouse na capa de um vídeo (ou abra o menu ⋮ dele) e escolha **Adicionar à fila**. A fila aparece ao lado do vídeo, no lugar do "A seguir".

## Instalar no Mac

Precisa de macOS 13 (Ventura) ou mais novo. Funciona em Mac com chip Apple e com Intel.

### Pelo Homebrew

```bash
brew tap pinhoco/brisa
brew trust --cask pinhoco/brisa/brisa
brew install --cask brisa
```

O segundo comando diz ao Homebrew que você confia na receita do Brisa (o Homebrew pede isso pra receita que não é da lista oficial dele). Pra atualizar depois: `brew upgrade --cask brisa`. Na primeira abertura vale o mesmo aviso do macOS explicado abaixo.

### Baixar o app pronto

1. Baixe o `Brisa-<versão>.zip` na página de [versões do projeto original](https://github.com/pinhoco/Brisa/releases).
2. Abra o zip e arraste o **Brisa** pra pasta **Aplicativos**.
3. Na primeira vez, o macOS avisa que o app é de um desenvolvedor não identificado (o app não tem a assinatura paga da Apple). Pra liberar: tente abrir o app uma vez, depois vá em **Ajustes do Sistema > Privacidade e Segurança** e clique em **Abrir Mesmo Assim**.

Se preferir pelo Terminal:

```bash
xattr -dr com.apple.quarantine /Applications/Brisa.app
```

### Montar a partir do código

Precisa das ferramentas de linha de comando do Xcode (`xcode-select --install`).

```bash
git clone https://github.com/pinhoco/Brisa.git
cd Brisa
./montar.sh
```

O app é montado, instalado em `/Applications` e aberto. App montado no próprio Mac não passa pelo aviso do macOS.

## Instalar no Windows

Precisa de Windows 10 ou 11 e do [.NET 10 SDK](https://dotnet.microsoft.com/download):

```powershell
winget install Microsoft.DotNet.SDK.10
```

Depois, no PowerShell:

```powershell
git clone -b windows https://github.com/MarcosPereira97/Brisa.git
cd Brisa
.\windows\montar.ps1
```

O app é montado em `windows\dist\Brisa\Brisa.exe` e aberto. Pra criar um atalho, clique com o botão direito no `Brisa.exe` e escolha **Fixar na barra de tarefas** ou **Fixar em Iniciar**. Os ajustes e o login ficam em `%LOCALAPPDATA%\Brisa`.

Se o PowerShell recusar o script, rode uma vez `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

## Atalhos

| Mac | Windows | O que faz |
|---|---|---|
| ⌘1 a ⌘7 | Ctrl+1 a Ctrl+7 | Abre as abas, na ordem da barra |
| ⌘F ou ⌘L | Ctrl+F ou Ctrl+L | Busca |
| ⌘[ e ⌘] | Alt+← e Alt+→ | Voltar e avançar |
| ⌘R | F5 ou Ctrl+R | Recarregar |
| ⌘⇧C | Ctrl+Shift+C | Modo cinema |
| ⌘+ ⌘− ⌘0 | Ctrl+= Ctrl+- Ctrl+0 | Aumentar, diminuir e voltar o tamanho da interface |
| ⌃⌘F | F11 | Tela cheia |

No modo cinema: espaço pausa, ← e → pulam 10 segundos, Esc sai e clique duplo põe em tela cheia.

## Ajustes

No botão do canto direito da barra (a sua foto, no Mac) ficam os **Ajustes do app**: abas na barra, tema, idioma, recomendações ao lado dos comentários e tamanho da interface. No Mac, também o pré-carregamento das abas.

## Como é feito (pra quem quer mexer)

Compartilhado:

- `web/estilo.css`: o visual que vai por cima do YouTube.
- `web/tela.js`: as regras dentro da página (sem Shorts, modo teatro, modo cinema, troca de tema). Conversa com o app pelo WebKit no Mac e pelo WebView2 no Windows.

Mac:

- `fonte/main.swift`: a janela, a barra de cima, os menus, uma página por aba e o pré-carregamento.
- `fonte/Textos.swift`: os textos do app em português, inglês e espanhol. Pra traduzir pra outro idioma, é só acrescentar uma coluna.
- `montar.sh`: compila pra Intel e Apple Silicon e instala. Com `--pacote`, gera o `.zip` em `dist/`.
- `homebrew.sh`: depois de publicar uma versão, atualiza a receita do Homebrew (repositório `homebrew-brisa`).

Windows (`windows/`):

- `Brisa/MainWindow.xaml` e `MainWindow.xaml.cs`: a janela, a barra de cima, o menu de ajustes e uma página por aba.
- `Brisa/Textos.cs`: os textos do app em português, inglês e espanhol.
- `Brisa/Ajustes.cs`: os ajustes, salvos em `%LOCALAPPDATA%\Brisa\ajustes.json`. Valores inválidos no arquivo voltam ao padrão.
- `Brisa/Registro.cs`: erros vão pra `%LOCALAPPDATA%\Brisa\erros.log` (só o tipo e a mensagem do erro, nada da conta).
- `icone-windows.svg`: o ícone do Windows, um play levado por linhas de brisa. O `.ico` fica em `Brisa/icone.ico`.
- `montar.ps1`: monta o `Brisa.exe` em `windows\dist\Brisa`.
- `testar.ps1`: teste de fumaça. Abre o app com uma pasta de dados vazia (sem tocar no seu login) e confere que o estilo e as regras carregam sem erro, que a página não abre `file:` nem protocolos de outros apps, que pedidos de permissão são negados e que um `ajustes.json` inválido não impede o app de abrir.

Garantias no GitHub Actions (`.github/workflows/garantias.yml`), a cada push, pull request e toda segunda-feira:

- **Sem segredos no histórico** (gitleaks, em todos os commits)
- **JS da página válido** (`web/*.js`, compartilhado entre Mac e Windows)
- **Windows:** build sem avisos, nenhum pacote com vulnerabilidade conhecida, `testar.ps1` contra o YouTube de verdade e a versão final sem o modo de depuração
- **Mac:** `./montar.sh --pacote` continua montando o app original
- **Dependabot** (`.github/dependabot.yml`): atualizações semanais do WebView2 e das Actions

No Windows, a página só navega por `https` dentro do YouTube e do login do Google. Qualquer outro site abre no navegador padrão, protocolos de outros apps (`ms-settings:`, `zoommtg:`...) são barrados, câmera, microfone, localização e notificações são negados, e o app só aceita mensagens vindas do `youtube.com`.

O YouTube muda o site de tempos em tempos. Quando algo quebrar, quase sempre o conserto é no `estilo.css` ou no `tela.js`, e vale para os dois sistemas.

Pra testar sem mexer na tela:

- Mac: `open --env YT_DEPURAR=<pasta> /Applications/Brisa.app`
- Windows: só na montagem Debug (`dotnet build windows\Brisa -c Debug`), com `$env:BRISA_DEPURAR="<pasta>"`. Na versão final esse modo não existe, porque ele roda qualquer JS na sua sessão logada. `$env:BRISA_PASTA="<pasta>"` usa outra pasta de dados, sem tocar no seu login.

Nessa pasta, um `comando.js` roda na página e a resposta vai pra `resultado.txt`, um arquivo vazio `foto` vira `foto.png` da página, e `ir.txt` abre o endereço escrito nele. No Windows, `aba.txt` troca de aba.

## Licença

[MIT](LICENSE). Use, copie e modifique à vontade. A versão de Mac é de [pinhoco](https://github.com/pinhoco/Brisa); a de Windows é um fork dela.

---

### In English

Brisa (Portuguese for "breeze") is a calm, minimal app for watching YouTube on **Mac** and **Windows**, with a YouTube Music tab. A feed that's truly yours, focused on the channels you subscribed to: it opens on your Subscriptions feed, hides Shorts and gives videos a clean edge-to-edge player. Available in English, Portuguese and Spanish. Your Google login stays on your computer; the app collects nothing. Not affiliated with YouTube or Google. MIT license.

- **Mac** (original project by [pinhoco](https://github.com/pinhoco/Brisa)): native Swift app for macOS 13 or later (Apple Silicon and Intel), with the system's Liquid Glass toolbar on macOS 26. Install it with Homebrew (`brew tap pinhoco/brisa`, `brew trust --cask pinhoco/brisa/brisa`, `brew install --cask brisa`), download the zip from [Releases](https://github.com/pinhoco/Brisa/releases), or build it with `./montar.sh`.
- **Windows** (this fork): WPF + WebView2 app for Windows 10 and 11, sharing the same page style and rules. YouTube's own "Add to queue" works inside the app. Build it with the .NET 10 SDK: `git clone -b windows https://github.com/MarcosPereira97/Brisa.git`, then `.\windows\montar.ps1`.

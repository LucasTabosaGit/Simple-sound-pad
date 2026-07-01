# Simple Soundpad

Soundpad para Windows feito em **C# / WinForms / NAudio**. Ele **mistura o seu
microfone real com efeitos `.mp3`** e entrega tudo a um **microfone virtual** —
assim, em qualquer app de voz ou jogo, as pessoas ouvem **sua voz + os efeitos**.

```
Microfone físico ─┐
                  ├─►  Simple Soundpad (mistura)  ─►  "CABLE Input"
Efeitos .mp3 ─────┘                                       │  (o cabo virtual espelha)
                                                          ▼
                                                    "CABLE Output"  ─►  app de voz / jogo
```

> Este app **não cria** o microfone virtual. Ele usa um **cabo de áudio virtual**
> (o gratuito [VB-CABLE](https://vb-audio.com/Cable/)), que tem driver assinado
> pela Microsoft e funciona em Windows com Secure Boot sem mexer em nada.

## Recursos

- 🎛️ Mistura microfone + efeitos com volumes independentes (ao vivo)
- ⌨️ **Atalhos globais editáveis** por som (F1..F12 por padrão; pode trocar por qualquer tecla/combinação) — funcionam **fora da janela**, em jogo
- 🪟 **Roda em segundo plano** (minimiza para a bandeja; os atalhos continuam ativos)
- ▶️ **Barra de reprodução** com tempo, clique para avançar/voltar, pausar e parar
- 🔎 Busca, arrastar-e-soltar `.mp3`, "sempre no topo", lembra suas preferências
- 🔈 Anti-corte automático e oculto (mantém a transmissão contínua durante os efeitos)

## Requisitos

- Windows 10/11 **64 bits**
- [VB-CABLE](https://vb-audio.com/Cable/) instalado (o app avisa e abre o download se faltar)
- Para **usar**: basta o **`Executar-Soundpad.bat`** — na primeira execução ele
  instala sozinho o **.NET 8** (via `winget`) se você ainda não tiver
- Para **compilar manualmente**: [.NET 8 SDK](https://dotnet.microsoft.com/download)

## 📖 Tutorial simples (para qualquer pessoa)

Siga os passos **na ordem**. Leva uns 5 minutos e você só faz isso **uma vez**.

### Passo 1 — Instalar o VB-CABLE (o "microfone virtual")

Sem isso o Soundpad **não funciona**. É de graça.

1. Abra este site: **https://vb-audio.com/Cable/**
2. Clique no botão **"Download"** e salve o arquivo `.zip`.
3. Abra o `.zip` baixado e **extraia** (clique com o botão direito → *Extrair tudo*).
4. Dentro da pasta, clique com o **botão direito** em **`VBCABLE_Setup_x64.exe`** →
   **"Executar como administrador"**.
5. Clique em **"Install Driver"** e aguarde a mensagem de sucesso.
6. **Reinicie o computador** (importante!).

### Passo 2 — Baixar o Soundpad

1. Nesta página do GitHub, clique no botão verde **"Code"** e depois em
   **"Download ZIP"**.
2. Abra o `.zip` baixado e **extraia** (botão direito → *Extrair tudo*).
3. Guarde a pasta extraída num lugar fixo (ex.: Área de Trabalho). Pronto.

### Passo 3 — Abrir o Soundpad (é só um clique)

1. Entre na pasta que você extraiu e dê **dois cliques** em
   **`Executar-Soundpad.bat`**.
2. Na **primeira vez**, ele instala sozinho um componente do Windows (o .NET) e
   monta o programa — pode demorar alguns minutos. Deixe a janela preta aberta.
   > Se aparecer uma tela azul ("O Windows protegeu o computador"), clique em
   > **"Mais informações" → "Executar assim mesmo"**.
3. Quando terminar, a janela do **Simple Soundpad** abre. Nas próximas vezes é
   rápido — sempre abra pelo mesmo `Executar-Soundpad.bat`.

### Passo 4 — Configurar o Soundpad (dentro do app)

1. No campo **"Saída"**, escolha **`CABLE Input`**.
2. No campo **"Microfone"**, escolha **o seu microfone de verdade** (fone/headset).

Pronto — o Soundpad já está misturando sua voz com os efeitos.

### Passo 5 — Usar no Discord / jogo / chamada

No programa onde você fala (Discord, jogo, Zoom, etc.), entre nas
**configurações de voz** e escolha como **microfone de entrada**:

> **`CABLE Output (VB-Audio Virtual Cable)`**

Agora, quando você tocar um som no Soundpad, as outras pessoas ouvem
**a sua voz + o efeito** ao mesmo tempo. 🎉

### Como colocar e tocar os sons

- **Adicione seus sons**: **arraste arquivos `.mp3`** para dentro da janela, ou
  clique em **➕ Adicionar**. (Os sons não vêm junto no download por questão de
  direitos autorais — use os seus.)
- Para **tocar**: clique no botão do som **ou** aperte a tecla de atalho dele
  (F1, F2, F3... por padrão) — funciona **até dentro do jogo**, sem precisar
  abrir a janela.

### Deu algum problema?

- **"Não escuto os efeitos na chamada"** → confira o Passo 5: o microfone no
  Discord/jogo tem que ser o **`CABLE Output`**, não o seu microfone comum.
- **"A tecla de atalho não funciona dentro do jogo"** → feche o app e abra-o
  **como administrador** (botão direito no **`Executar-Soundpad.bat`** →
  *Executar como administrador*). Isso acontece quando o jogo também roda como
  administrador.
- **"Não aparece `CABLE Input`/`CABLE Output`"** → o VB-CABLE não foi instalado
  ou o PC não foi reiniciado. Refaça o Passo 1.

## Compilar do código

```sh
# rodar em desenvolvimento
dotnet run

# gerar o .exe único (self-contained, sem precisar de .NET na máquina alvo)
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true

# gerar o instalador (precisa do Inno Setup 6 -> ISCC.exe)
ISCC installer.iss
```

## Estrutura

| Arquivo | Responsabilidade |
|---|---|
| `Program.cs` | Ponto de entrada (inicia a janela, loga erros de startup) |
| `MainForm.cs` | Interface, dispositivos, atalhos, bandeja, reprodução |
| `SoundpadEngine.cs` | Captura do microfone + mixagem + saída WASAPI + anti-corte |
| `CachedSound.cs` | Carrega/cacheia os `.mp3` no formato do mixer (posição/seek/pausa) |
| `GlobalKeyboardHook.cs` | Hook global de teclado (atalhos fora da janela) |
| `Hotkey.cs` / `HotkeyCaptureForm.cs` | Modelo e captura de atalhos personalizados |
| `SoundRow.cs` / `SeekBar.cs` | Controles de UI (linha de som, barra de progresso) |
| `AppSettings.cs` | Persistência em `%AppData%\SimpleSoundpad\settings.json` |
| `installer.iss` | Script do instalador (Inno Setup) |

## Notas

- **VB-CABLE é de terceiros** (VB-Audio) e **não é redistribuído** aqui — o app aponta
  para o download oficial. Veja a licença do VB-CABLE no site deles.
- Se um jogo rodar **como administrador**, rode o Soundpad como administrador também,
  senão os atalhos podem não disparar enquanto o jogo estiver em foco.

## Lançar uma atualização

A versão fica num lugar só: `<Version>` no `SimpleSoundpad.csproj`
(o app mostra no título e o instalador lê do `.exe`).

```sh
# 1. Bump a versão no .csproj (ex.: 1.0.0 -> 1.1.0) e anote no CHANGELOG.md
# 2. Gerar o executável novo
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true
copy bin\Release\net8.0-windows\win-x64\publish\SimpleSoundpad.exe SimpleSoundpad-dist\

# 3. Gerar o instalador
ISCC installer.iss

# 4. Versionar e marcar a versão
git add -A
git commit -m "v1.1.0"
git tag v1.1.0
git push && git push --tags

# 5. No GitHub: criar um Release na tag e anexar o Soundpad-Setup.exe
```

## Licença

[MIT](LICENSE). Usa [NAudio](https://github.com/naudio/NAudio) (MIT).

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
- Para **usar**: nada mais (o `.exe` já traz o runtime do .NET embutido)
- Para **compilar**: [.NET 8 SDK](https://dotnet.microsoft.com/download)

## Instalação (usuário)

1. Baixe o **`Soundpad-Setup.exe`** na aba *Releases*.
2. Rode o instalador (o SmartScreen pode avisar por ser app sem assinatura paga:
   *Mais informações → Executar assim mesmo*). Ele cria atalho na Área de Trabalho/Menu Iniciar.
3. Instale o **VB-CABLE** (o próprio app abre o download na primeira execução, se faltar) e reinicie.
4. No app: **Saída = `CABLE Input`** e **Microfone = seu microfone real**.
5. No seu app de voz/jogo: **microfone de entrada = `CABLE Output (VB-Audio Virtual Cable)`**.

Adicione sons arrastando `.mp3` para a janela ou no botão **➕ Adicionar**.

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

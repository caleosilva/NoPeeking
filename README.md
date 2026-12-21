# NoPeeking

App minimalista para Windows que ajusta a opacidade ou oculta qualquer janela usando atalhos globais.

## Pré-requisitos

- **Windows 10/11 (x64)**
- **Git**
- **.NET 8 SDK** (necessário apenas para compilar; o executável gerado é autocontido)

## Como rodar pela primeira vez em uma máquina

1. **Clone o repositório:**
   ```powershell
   git clone https://github.com/caleosilva/NoPeeking.git
   cd NoPeeking
   ```

2. **Gere o executável único (recomendado):**
   ```powershell
   .\publish.ps1
   ```
   O script cria o arquivo `dist\NoPeeking.exe`.

3. **Execute o app:**
   ```powershell
   .\dist\NoPeeking.exe
   ```
   > Dica: mova `dist\NoPeeking.exe` para uma pasta fixa (ex.: `C:\Apps\NoPeeking\NoPeeking.exe`) antes de ativar **Iniciar com o Windows** no menu da bandeja.

### Alternativa (sem gerar `.exe`, modo desenvolvimento)

```powershell
dotnet run --project src/NoPeeking.App
```

> Obs.: a opção **Iniciar com o Windows** funciona apenas no `NoPeeking.exe` publicado.

## Atalhos padrão

| Atalho | Ação |
| --- | --- |
| `Ctrl+Alt+↑` | Aumentar opacidade |
| `Ctrl+Alt+↓` | Diminuir opacidade |
| `Ctrl+Alt+H` | Sumir / mostrar janela |
| `Ctrl+Alt+A` | Selecionar janela em foco |
| `Ctrl+Alt+O` | Abrir a barra |
| `Ctrl+Alt+M` | Minimizar a barra |
| `Ctrl+Alt+Q` | Sair (restaura todas as janelas) |

Todos os atalhos podem ser personalizados pela própria interface do app.

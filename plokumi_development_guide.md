# Plokumi: Guia de Desenvolvimento

> Puzzle arcade autoral de tetrominós em Unity/C#, feito para demonstrar **como eu penso, organizo e desenvolvo software para jogos**.
> **Prazo final: segunda-feira, 15 de fevereiro de 2027.** Meta real de publicação: **sexta, 12 de fevereiro**, deixando 3 dias de reserva.

**Como usar este documento.** Ele é a referência durante o desenvolvimento. O código C# está em inglês porque é o que irá para o repositório. A explicação está em português porque é o que importa para você aprender.

**Sobre o nome.** O nome oficial do jogo é **Plokumi**. Todo o código usa o namespace `Plokumi`. O nome não tem alternativa nem versão provisória neste material. Antes de publicar, faça a verificação de marca da seção 11.6. A música vive em um repositório **independente**, o **BGM-Plokumi**, descrito na seção 12.

**Revisão de 12/12/2026.** Mudanças desta versão: (1) nome oficial Plokumi; (2) dois repositórios sem submódulos; (3) direção musical atualizada para *Kumiplok - Main Theme (from Plokumi)* com camadas Foundation, Momentum e Intensity como meta; (4) automação de demos do MuseScore (seção 12); (5) convenção de arquivos em `kebab-case`; (6) tipos de commit com `ci:`. O escopo do jogo e os critérios de corte **não mudaram**.

## Sumário

1. [Diagnóstico dos objetivos de aprendizagem](#1-diagnóstico-dos-objetivos-de-aprendizagem)
2. [Escopo e funcionalidades](#2-escopo-e-funcionalidades)
3. [Arquitetura recomendada](#3-arquitetura-recomendada)
4. [Estrutura de pastas](#4-estrutura-de-pastas)
5. [Responsabilidades das classes](#5-responsabilidades-das-classes)
6. [Fluxos de comunicação](#6-fluxos-de-comunicação)
7. [Exemplos de código C#](#7-exemplos-de-código-c)
8. [Estratégia de testes](#8-estratégia-de-testes)
9. [Cronograma até 15/02/2027](#9-cronograma-até-15022027)
10. [Checklist de qualidade](#10-checklist-de-qualidade)
11. [GitHub, itch.io e LinkedIn](#11-preparação-do-github-e-do-portfólio)
12. [Repositório BGM-Plokumi e fluxo de música](#12-repositório-bgm-plokumi-e-fluxo-de-música)

---

## 1. Diagnóstico dos objetivos de aprendizagem

### 1.1 Ponto de partida, sem exagero para cima nem para baixo

Você **já provou** que sabe começar, estruturar e terminar um jogo (40 scripts, 5.722 linhas, WebGL publicado). Isso é raro e não será retreinado aqui. O que a auditoria mostrou é outra coisa: o código do Manna funciona, mas **não é fácil de testar, modificar ou entregar a outra pessoa**. É essa lacuna que o Plokumi precisa fechar.

Este projeto é pequeno de propósito. O Tetris tem regras que você já conhece (você fez uma versão no micro:bit), então **a carga mental vai para a engenharia, não para o design de regras**. Esse é o motivo de ser um bom projeto de aprendizagem.

### 1.2 Os seis vícios da auditoria e como cada um aparece num jogo de tetrominós

A tabela resume. Os detalhes de "como evitar" estão nos parágrafos seguintes e, depois, nas seções de arquitetura.

| # | Vício no Manna | Como nasce no Tetris | Decisão no Plokumi |
|---|---|---|---|
| 1 | `static` mutável e Singletons | `GameManager.Instance.score`, `static Board`, `static bool isGameOver` | Todo o estado de uma partida vive em **uma instância** de `GameSession`, criada e descartada a cada partida |
| 2 | God Classes | Um `GameManager` de 800 linhas com spawn, input, gravidade, pontuação, texto da UI e SFX | **Domínio em C# puro** dividido por motivo de mudança; Unity só apresenta |
| 3 | Polling em `Update` | `Update() { scoreText.text = score.ToString(); if (board.IsFull()) ... }` | **Eventos** para mudanças; `Update` só avança o tempo do jogo |
| 4 | Hardcode e magic strings | `10`, `20`, `0.8f`, `CompareTag("Block")`, `anim.SetTrigger("lock")` | `GameConfig` (ScriptableObject), `GameRules`, `Animator.StringToHash`, enums |
| 5 | Duplicação (DRY) | Uma rotação escrita por peça (`if (type == I) ... else if (type == T)`), colisão repetida em mover, girar e spawnar | Formas definidas **como dados**; **um único** `Board.CanPlace` usado por tudo |
| 6 | Nomenclatura, idioma, higiene | `rotacionarPeca()`, pasta `Scripts/tela principal/`, `Teste.cs` esquecido | Inglês 100%, `.editorconfig` que **avisa** quando a convenção quebra, `.gitignore` e revisão antes de cada merge |

#### Vício 1: estado global

No Tetris a tentação é enorme: "pontuação é uma só, então `static int Score`". O problema aparece quando você reinicia a partida (o `static` sobrevive ao reload de cena), quando quer testar (dois testes compartilham o mesmo valor) ou quando adiciona um segundo tabuleiro (modo versus, replay, tela de demonstração do menu).

**Regra do projeto:** nenhum `static` mutável. `static readonly` com dados imutáveis é aceitável (o catálogo de formas dos tetrominós é exemplo). O teste é simples: *se eu criar duas partidas, elas se interferem?* Se sim, há estado global escondido.

Um detalhe que evita um Singleton clássico: o Plokumi usa **uma única cena** (`Main`) com painéis de UI para menu, pausa e Game Over. Sem troca de cena, não há `DontDestroyOnLoad`, não há nomes de cena em string e o áudio não precisa sobreviver a nada.

#### Vício 2: God Classes

A pergunta que previne a God Class é: **qual é o motivo de mudança desta classe?** Se a resposta contém "e" ("calcula pontos *e* toca o som *e* atualiza o texto"), ela tem três motivos para mudar e vai quebrar por três lados. No Plokumi, regra de pontuação muda quando o *design* muda; som muda quando o *áudio* muda; texto muda quando a *UI* muda. São classes diferentes, em assemblies diferentes.

Meta prática, não dogma: classes de domínio perto de 150 linhas, nenhuma passando de ~250. Passou disso, é sinal para olhar, não para entrar em pânico.

#### Vício 3: polling

`Update()` tem um uso legítimo em jogos: **avançar o tempo**. Gravidade é tempo. O que não deve acontecer é `Update` perguntando "algo mudou?". No Plokumi, o único `Update` do gameplay é `session.Tick(Time.deltaTime)`. Todo o resto (HUD, som, partículas) reage a **eventos** que o domínio dispara no instante em que a mudança acontece. A leitura de input usa as *callbacks* do New Input System, sem consultar teclas por frame.

#### Vício 4: valores soltos e magic strings

Tudo que um designer (você mesmo, na semana 6) pode querer ajustar sai do código: tamanho do tabuleiro, curva de gravidade, pontos por linha. Vai para `GameConfig`. O que é **invariante de domínio** (por exemplo, "o tabuleiro tem 2 linhas ocultas acima da área visível") fica como constante nomeada no código, porque mudar isso quebraria as regras. Distinguir "configurável" de "invariante" é uma das decisões mais úteis deste projeto.

Strings: sem nomes de cena (cena única), sem tags (nenhuma checagem por tag), `Animator.StringToHash` em constantes e `enum` para identificar sons.

#### Vício 5: duplicação

Quase todo bug de Tetris iniciante vem de **colisão escrita em vários lugares** (um para mover, outro para girar, outro para spawnar, outro para o fantasma). A decisão: `Board.CanPlace(Piece)` é a única fonte da verdade. Mover, girar, descer, spawnar e calcular a peça-fantasma chamam o mesmo método. Mesma ideia para rotação: as sete peças são **dados** (um mapa de texto) e a rotação é calculada, não escrita sete vezes.

#### Vício 6: nomenclatura e higiene

Convenção adotada (Microsoft C#): `PascalCase` para tipos, métodos, propriedades e constantes; `camelCase` para parâmetros e locais; `_camelCase` para campos privados. Para não depender de disciplina, o repositório inclui `.editorconfig` que gera **aviso** quando um campo privado não começa com `_` (trecho na seção 11). Pastas e arquivos **sem espaço, sem acento e sem parênteses**. Arquivos que não são código (cenas, assets, docs, áudio, partituras) em `kebab-case`, como `game-config.asset` e `kumiplok-main-theme.mscx`. **Exceções necessárias:** arquivos `.cs` levam o nome do tipo em `PascalCase` (a Unity exige que o arquivo de um `MonoBehaviour` tenha o nome da classe), arquivos `.asmdef` levam o nome do assembly, e `README.md` e `LICENSE` seguem a convenção do GitHub. Nenhum script vazio, commits em inglês no formato *Conventional Commits*.

### 1.3 As 12 competências e onde cada uma é exercitada

| Competência | Onde aparece no Plokumi | Como saber que aprendi |
|---|---|---|
| 1. Arquitetura aplicada a jogos | Assemblies `Core` / `Presentation` / `App` | Consigo trocar a UI sem tocar em `Core` |
| 2. SRP | `Board`, `ScoreKeeper`, `GameSession`, `GameFlow` | Cada classe tem uma frase de responsabilidade sem "e" |
| 3. Baixo acoplamento, alta coesão | Views conhecem só eventos do domínio | `Core` compila sem `UnityEngine` |
| 4. Encapsulamento | `IReadOnlyBoard`, structs imutáveis, setters privados | Nenhuma view consegue modificar o tabuleiro |
| 5. Interfaces, eventos, `Action` | `IPieceGenerator`, `IHighScoreStore`, eventos de `GameSession` | Sei dizer *por que* cada interface existe |
| 6. Domínio vs. `MonoBehaviour` | Pasta `Core` vs. `Presentation` | Testes rodam sem cena |
| 7. ScriptableObjects | `GameConfig`, `PieceTheme`, `AudioCueSet` | Mudo a dificuldade sem recompilar |
| 8. Padrões com critério | Seção 3.4 (o que foi adotado e o que foi **recusado**) | Sei justificar cada "não" |
| 9. Testes automatizados | 10 testes em Edit Mode | Quebro uma regra de propósito e um teste falha |
| 10. Nomenclatura e repositório | `.editorconfig`, README, estrutura | Um desconhecido entende o repo em 5 minutos |
| 11. Git e commits | Conventional Commits, branches curtas, tags | Histórico legível, sem "fix2" |
| 12. Profiling | Mini-estudo de 3 medições (semana 8) | README mostra números reais |

---

## 2. Escopo e funcionalidades

Princípio: **a v1.0 é um jogo pequeno e completo**, não um jogo grande e incompleto. Três faixas.

### 2.1 Obrigatórias para a primeira versão (sem isso não publica)

- Tabuleiro de 10 colunas × 20 linhas visíveis (+ 2 linhas ocultas de spawn).
- Sete tetrominós com gerador *7-bag* (sacola embaralhada, evita sequências injustas).
- Movimento horizontal, queda automática, **soft drop** (queda acelerada) e **hard drop** (queda instantânea).
- Rotação horária e anti-horária, com *wall kick* simples (tenta deslocar 1 ou 2 colunas).
- Colisão com bordas, piso e blocos travados.
- Detecção e remoção de linhas completas; pontuação; nível; velocidade crescente.
- Próxima peça visível.
- Game Over (spawn bloqueado ou peça travada inteira na zona oculta).
- Pausar, continuar, reiniciar; menu inicial.
- HUD funcional (pontos, nível, linhas, próxima peça).
- SFX para as ações principais e **uma** trilha em loop.
- Build WebGL jogável.

### 2.2 Polimentos importantes (entram se o marco de feature freeze for cumprido)

- Peça-fantasma (onde ela vai cair).
- Auto-repetição ao segurar a tecla (DAS/ARR), essencial para o jogo "parecer bom".
- Animação de linha eliminada (flash, rachadura dourada, estilhaços) e squash ao travar.
- Pequeno *screen shake* no hard drop e ao eliminar 4 linhas de uma vez.
- Trilha em três camadas (Foundation, Momentum, Intensity) que acompanha o nível. É **meta de produção**, não requisito da v1: a v1 funciona com um único loop.
- Recorde local (`PlayerPrefs` por trás de `IHighScoreStore`).
- Controle de volume de música e SFX.
- Transição entre telas (varredura de tiles).
- Atraso de travamento (*lock delay*) curto, para dar tempo de ajustar a peça.

### 2.3 Opcionais, somente se sobrar tempo

- Peça reserva (*hold*). Custa pouco no domínio, mas dobra os casos de teste de spawn.
- **Calor do Forno**: sistema de combo musical, em que sequências de linhas fazem as camadas da música reagirem. Só faz sentido depois que Momentum e Intensity existirem.
- Segunda paleta (tema alternativo trocando só o ramp de cores).
- Estatísticas da partida na tela de Game Over.

### 2.4 Cortar sem dó (decisão tomada agora, para não ser tomada com pressão depois)

T-spin e tabela SRS completa de kicks, controles de toque/mobile, localização, remapeamento de teclas, modos de jogo extras, shaders customizados, fundos animados complexos, ranking online, qualquer coisa multiplayer.

> **Regra de corte:** se uma tarefa de polimento passar de 1 dia sem estar pronta, ela é cortada ou simplificada. Sem negociação.

---
## 3. Arquitetura recomendada

### 3.1 A ideia central em uma frase

> **O jogo inteiro (regras, estado, pontuação) é C# puro que não sabe que a Unity existe. A Unity só mostra o que o domínio informa e traduz o input do jogador em comandos.**

Isso resolve de uma vez os vícios 1, 2 e 3, e torna possível a regra de ouro dos testes: **se roda sem cena, testa sem cena.**

### 3.2 Camadas e direção das dependências

```mermaid
flowchart TB
    subgraph Unity["Camada Unity (MonoBehaviours)"]
        App["Plokumi.App<br/>GameplayController, GameFlow, bootstrap"]
        Pres["Plokumi.Presentation<br/>BoardView, ActivePieceView, HudView, EffectsPlayer"]
        Aud["Plokumi.Audio<br/>GameAudioPlayer, MusicLayerController"]
        Inp["Plokumi.Input<br/>PlayerInputReader"]
        Cfg["Plokumi.Config<br/>GameConfig, PieceTheme, AudioCueSet (ScriptableObjects)"]
    end
    Core["Plokumi.Core<br/>C# puro: Board, Piece, GameSession, ScoreKeeper, GameRules<br/>noEngineReferences = true"]

    App --> Pres
    App --> Aud
    App --> Inp
    App --> Cfg
    App --> Core
    Pres --> Core
    Aud --> Core
    Inp --> Core
    Cfg --> Core
```

**Regras de dependência (verificadas pelo compilador, não pela sua memória):**

1. `Core` não referencia nada da Unity. Isso é imposto pela opção *No Engine References* do arquivo `.asmdef`. Se alguém escrever `using UnityEngine;` em `Core`, **o projeto não compila**.
2. `Presentation`, `Audio` e `Input` conhecem `Core`, mas **não conhecem uns aos outros**.
3. Só `App` conhece todo mundo. Ele é a "raiz de composição": o único lugar onde objetos são criados e ligados.
4. Setas nunca voltam. Dependência circular entre assemblies é **erro de compilação na Unity**, então o próprio ambiente impede o problema.

Por que `Presentation` não conhece `Audio`? Se a view de linha eliminada chamasse o tocador de som diretamente, trocar o áudio exigiria mexer na view. Os dois escutam o **mesmo evento** do domínio (`LinesCleared`) e cada um faz a sua parte. Nenhum sabe do outro. É isso que "baixo acoplamento" significa na prática.

### 3.3 O que é C# puro e o que é `MonoBehaviour`

| Classe | Tipo | Por quê |
|---|---|---|
| `GridPosition`, `Piece` | `struct` imutável | Valores pequenos, sem identidade, sem alocação |
| `TetrominoShapes` | classe estática com dados `readonly` | Catálogo imutável; é o único `static` do projeto, e é seguro |
| `Board` | C# puro | Estado do tabuleiro; precisa ser testável |
| `GameSession` | C# puro | Orquestra uma partida; precisa ser testável |
| `ScoreKeeper`, `GravityRules`, `ScoringRules`, `GameRules` | C# puro | Regras numéricas |
| `SevenBagGenerator` | C# puro (`IPieceGenerator`) | Aleatoriedade injetável |
| `GameFlow` | C# puro | Estados menu/jogo/pausa/fim; testável |
| `GameConfig`, `PieceTheme`, `AudioCueSet` | `ScriptableObject` | Dados editáveis no Inspector |
| `GameplayController` | `MonoBehaviour` | Cola: cria a sessão, chama `Tick`, liga views |
| `PlayerInputReader` | `MonoBehaviour` | Ponte com o New Input System |
| `BoardView`, `ActivePieceView`, `NextPieceView`, `HudView` | `MonoBehaviour` | Só desenham o que o domínio diz |
| `GameAudioPlayer`, `MusicLayerController` | `MonoBehaviour` | Precisam de `AudioSource` |
| `EffectsPlayer` | `MonoBehaviour` | Partículas, shake, tweens |

**Teste prático para decidir:** a classe precisa de `Transform`, `AudioSource`, `Camera`, `Update` ou do Inspector? Se não, **não herda de `MonoBehaviour`**.

### 3.4 Padrões de projeto: o que entra e o que fica de fora

Para cada padrão, as cinco perguntas que você pediu: problema que resolve, como implementar, responsabilidade, comunicação e risco.

| Padrão | Decisão | Motivo curto |
|---|---|---|
| Observer (`event Action`) | **Entra, é a espinha dorsal** | Desacopla domínio de UI/áudio/efeitos |
| State Machine | **Entra, em versão enxuta** | 4 estados do app com regras de transição |
| MVC / MVP completo | **Fora; entra "View passiva"** | Presenter intermediário não agrega com 4 views simples |
| Command | **Fora** | Sem desfazer/replay, é cerimônia |
| Object Pooling | **Fora por padrão; só com prova do Profiler** | Grade fixa pré-instanciada e `ParticleSystem` já resolvem |
| Strategy (via `IPieceGenerator`) | **Entra, sem alarde** | Troca o sorteio por uma sequência fixa nos testes |
| Singleton / Service Locator | **Fora** | É o vício 1 com outra roupa |
| Container de DI (Zenject, VContainer) | **Fora** | Injeção manual no `GameplayController` basta; citar como próximo estudo |

#### Observer / Events (entra)

- **Problema:** o domínio precisa avisar "a pontuação mudou" sem conhecer a UI.
- **Como:** `public event Action<int> ScoreChanged;` na classe dona do fato; quem se interessa assina em `OnEnable` e cancela em `OnDisable`.
- **Responsabilidade:** o evento **informa** o que aconteceu, com os dados necessários. Não manda ninguém fazer nada.
- **Comunicação:** um para muitos. O domínio não sabe quantos ouvintes existem.
- **Risco:** (a) esquecer de cancelar a assinatura gera `MissingReferenceException` ou vazamento; (b) passar uma referência mutável no evento permite que o ouvinte estrague o estado; (c) cadeias de eventos que disparam eventos tornam o fluxo impossível de seguir. Mitigação: eventos carregam **valores ou coleções imutáveis**, no máximo dois saltos de profundidade e uma tabela de eventos na documentação (seção 6.3).

#### State Machine enxuta (entra)

- **Problema:** "pausar durante o Game Over" ou "reiniciar durante a pausa" são combinações que precisam de regra.
- **Como:** `GameFlow` com enum `Menu, Playing, Paused, GameOver` e **métodos nomeados** (`StartMatch`, `Pause`, `Resume`, `EndMatch`, `QuitToMenu`), cada um validando o estado atual. Sem uma classe por estado: com 4 estados e poucos comportamentos, isso seria cerimônia.
- **Responsabilidade:** conhecer as transições válidas e avisar quando o estado muda.
- **Comunicação:** evento `StateChanged(previous, current)`; painéis de UI e música assinam.
- **Risco:** deixar a lógica de cada estado vazar para dentro do `GameFlow` (ele vira God Class). Ele **só** decide transições.

Observação importante: o ciclo da peça (cair, travar, eliminar linhas, nascer outra) **não** merece máquina de estados genérica. Dentro de `GameSession` basta um `enum SessionPhase { Falling, ClearingLines, GameOver }`. Padrão é ferramenta, não troféu.

#### MVC/MVP (fora, versão leve dentro)

O que você ganha de MVP é "a lógica não depende da tela". Você já ganha isso com `Core` isolado. Um `Presenter` entre `GameSession` e cada view seria uma classe a mais só repassando chamadas. A solução adotada é a de **view passiva**: a view recebe a sessão em `Bind(session)`, assina eventos e desenha. Se uma view crescer e acumular decisões, aí sim extraia um presenter (e o README pode contar essa decisão).

#### Command (fora)

Command compensa para desfazer ação, gravar *replay* ou enfileirar input com atraso. Nada disso está no escopo. Se você for adicionar replay no futuro, o input vira uma lista de comandos com carimbo de tempo, e isso é um bom projeto seguinte.

#### Object Pooling (fora por padrão)

- O tabuleiro tem 10×22 células. A view cria **uma grade fixa de `SpriteRenderer`** no início e só troca sprites. Zero instanciação em jogo.
- Estilhaços e poeira usam `ParticleSystem`, que já gerencia as próprias partículas.
- Pooling entra **se o Profiler mostrar** picos de GC ou instanciações em gameplay. Documentar antes/depois no README vale mais do que ter o padrão sem necessidade.

### 3.5 Interfaces: onde usar e onde não usar

Critério: interface existe quando há **uma segunda implementação real** (inclusive uma falsa de teste) ou quando ela **esconde poder que o consumidor não deve ter**.

| Interface | Justificativa | Risco se mal usada |
|---|---|---|
| `IPieceGenerator` | Produção usa `SevenBagGenerator`; testes usam sequência fixa e previsível | Nenhum relevante |
| `IReadOnlyBoard` | A view **lê** o tabuleiro, mas não pode alterar. Encapsulamento por tipo | Esquecer de expor só leitura e entregar `Board` completo |
| `IHighScoreStore` | Domínio não sabe de `PlayerPrefs`; teste usa memória | Interface "genérica demais" (`IRepository<T>`) que ninguém precisa |

**Onde não usar:** `Board`, `ScoreKeeper`, `GameSession` e `GameFlow` têm uma implementação só e nenhuma razão para ter outra. `IBoard`, `IScoreKeeper` ou `IGameSession` seriam abstrações sem utilidade prática, exatamente o que você pediu para evitar. Se um dia precisar, extrair interface leva 30 segundos na IDE.

### 3.6 Eventos `Action`: convenções do projeto

1. Declarar como `public event Action<T> Nome;` (com `event`, para que só a classe dona consiga disparar).
2. Nome no **passado** quando algo aconteceu (`PieceLocked`) e no **gerúndio** quando é uma janela de tempo (`LinesClearing`).
3. Disparar sempre com `Nome?.Invoke(...)`, em **um único ponto** da classe.
4. Carregar dados imutáveis (`Piece` é struct; coleções entram como `IReadOnlyList<T>`).
5. Assinar em `OnEnable`/`Bind`, cancelar em `OnDisable`/`Unbind`. Sempre em par.
6. Ouvinte não deve disparar mudança de estado no meio do evento (evita reentrância). Se precisar, adia para o próximo `Tick`.

### 3.7 Configuração versus estado de partida

| | **Configuração** | **Estado de partida** |
|---|---|---|
| O que é | Regras e ajustes: largura, curva de gravidade, pontos | Peça atual, tabuleiro, pontuação, nível |
| Onde mora | `GameConfig` (SO) convertido em `GameRules` imutável | `GameSession`, `Board`, `ScoreKeeper` |
| Vida útil | Existe como asset, compartilhada | Nasce em `StartMatch`, morre no Game Over |
| Quem escreve | Você, no Inspector | Somente o domínio, em resposta a comandos |
| Erro típico | Código alterar o SO em runtime (persiste no Editor) | Guardar estado em `static` ou no SO |

Fluxo: `GameConfig.ToRules()` cria um `GameRules` **imutável**. `GameSession` só enxerga `GameRules`, nunca o SO. Dois benefícios: o domínio continua livre de Unity, e os testes usam `GameRules.CreateDefault()` sem criar asset.

### 3.8 Estados do jogo

```mermaid
stateDiagram-v2
    [*] --> Menu
    Menu --> Playing: StartMatch
    Playing --> Paused: Pause
    Paused --> Playing: Resume
    Paused --> Playing: StartMatch (restart)
    Playing --> GameOver: EndMatch
    GameOver --> Playing: StartMatch (restart)
    Paused --> Menu: QuitToMenu
    GameOver --> Menu: QuitToMenu
```

**Pausa sem `Time.timeScale = 0`.** Quando `GameFlow` está em `Paused`, o `GameplayController` simplesmente **não chama** `session.Tick`. Vantagem: animações de UI e áudio continuam funcionando normalmente. Desvantagem: efeitos visuais que usam tempo escalado (partículas) continuam rodando; pause-os explicitamente no `EffectsPlayer` ao ouvir `StateChanged`.

---

## 4. Estrutura de pastas

```text
Plokumi/                                  (raiz do repositório Git)
├── .gitignore
├── .gitattributes
├── .editorconfig
├── README.md
├── LICENSE                               (código: MIT; arte/áudio: ver docs/licenses.md)
├── docs/
│   ├── architecture.md                   (diagramas e tabela de eventos)
│   ├── post-mortem.md
│   ├── licenses.md                       (fontes, plugins, créditos)
│   ├── plokumi-creative-direction.pdf
│   └── media/                            (gameplay.gif, screenshots)
├── Packages/
│   └── manifest.json
├── ProjectSettings/
└── Assets/
    └── _Project/                         (underscore mantém no topo do Project)
        ├── Art/
        │   ├── Source/                   (.aseprite)
        │   ├── Sprites/                  (PNG exportados)
        │   └── Fonts/
        ├── Audio/
        │   ├── Music/                    (stems .ogg)
        │   ├── Sfx/
        │   └── Mixer/
        ├── Data/                         (assets ScriptableObject)
        │   ├── game-config.asset
        │   ├── piece-theme.asset
        │   └── audio-cue-set.asset
        ├── Prefabs/
        ├── Scenes/
        │   └── main.unity                (cena única)
        ├── Scripts/
        │   ├── Core/                     Plokumi.Core.asmdef (noEngineReferences)
        │   │   ├── Board/                Board.cs, IReadOnlyBoard.cs, GridPosition.cs
        │   │   ├── Pieces/               TetrominoType.cs, TetrominoShapes.cs, Piece.cs,
        │   │   │                         RotationDirection.cs, IPieceGenerator.cs, SevenBagGenerator.cs
        │   │   ├── Session/              GameSession.cs, SessionPhase.cs, GameRules.cs
        │   │   ├── Scoring/              ScoreKeeper.cs, ScoringRules.cs, GravityRules.cs
        │   │   ├── Flow/                 GameFlow.cs, GameFlowState.cs
        │   │   └── Persistence/          IHighScoreStore.cs, HighScoreTracker.cs
        │   ├── Config/                   Plokumi.Config.asmdef
        │   │   └── GameConfig.cs, PieceTheme.cs, AudioCueSet.cs
        │   ├── Presentation/             Plokumi.Presentation.asmdef
        │   │   └── BoardSpace.cs, BoardView.cs, ActivePieceView.cs,
        │   │       NextPieceView.cs, HudView.cs, EffectsPlayer.cs
        │   ├── Audio/                    Plokumi.Audio.asmdef
        │   │   └── GameAudioPlayer.cs, MusicLayerController.cs, AudioCue.cs
        │   ├── Input/                    Plokumi.Input.asmdef
        │   │   └── PlayerInputReader.cs, AutoRepeater.cs
        │   ├── UI/                       Plokumi.UI.asmdef (painéis de menu/pausa/game over)
        │   └── App/                      Plokumi.App.asmdef
        │       └── GameplayController.cs, PlayerPrefsHighScoreStore.cs
        ├── Settings/                     (URP, Input Actions)
        └── Tests/
            └── EditMode/                 Plokumi.Tests.EditMode.asmdef
                └── (um arquivo de teste por classe de domínio)
```

**Observações:**

- Nomes de pastas e arquivos em inglês, sem espaço e sem acento. Um arquivo por tipo público, nome do arquivo igual ao nome do tipo.
- `Core` fica em pasta própria porque o `.asmdef` vale para toda a subárvore.
- O `.asmdef` de `Core` precisa de `"noEngineReferences": true`. Esse é o item de configuração mais valioso do projeto.

Exemplo de `Plokumi.Core.asmdef`:

```json
{
  "name": "Plokumi.Core",
  "rootNamespace": "Plokumi.Core",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "autoReferenced": true,
  "noEngineReferences": true
}
```

---

## 5. Responsabilidades das classes

Cada linha responde: **o que faz** (uma frase sem "e"), **o que sabe**, **o que não pode saber**.

### 5.1 Core (C# puro)

| Classe | Responsabilidade | Sabe | Não pode saber |
|---|---|---|---|
| `GridPosition` | Representar uma célula (coluna, linha) | Nada além de dois inteiros | Qualquer coisa |
| `TetrominoShapes` | Fornecer as células de cada peça em cada rotação | Layouts em texto | Tabuleiro |
| `Piece` | Descrever uma peça em uma posição e rotação | Tipo, rotação, origem | Se a posição é válida |
| `Board` | Guardar blocos travados e responder se uma peça cabe | Dimensões, células ocupadas | Pontuação, peça atual, tempo |
| `SevenBagGenerator` | Sortear a próxima peça sem repetir até esvaziar a sacola | `System.Random` injetado | Tabuleiro |
| `ScoreKeeper` | Converter ações em pontos, linhas e nível | `ScoringRules`, linhas por nível | Tabuleiro, tela |
| `GravityRules` | Responder "qual o intervalo de queda neste nível?" | Parâmetros da curva | Estado da partida |
| `GameSession` | Orquestrar uma partida (spawn, comandos, travamento, fase, eventos) | Todos os objetos acima | Unity, UI, áudio |
| `GameFlow` | Controlar transições Menu/Jogo/Pausa/Fim | Estado atual | Como cada tela se apresenta |
| `HighScoreTracker` | Decidir se um placar é novo recorde e salvá-lo via interface | `IHighScoreStore` | `PlayerPrefs` |

`GameSession` é a classe que mais corre risco de virar God Class. Ela **coordena**, não **calcula**: colisão fica no `Board`, pontos no `ScoreKeeper`, curva de queda no `GravityRules`. Se o arquivo passar de ~250 linhas, extraia a fase de eliminação de linhas para uma classe própria.

### 5.2 Camada Unity

| Classe | Responsabilidade | Assina | Não pode |
|---|---|---|---|
| `GameplayController` | Criar a sessão, chamar `Tick` e ligar as views | `GameFlow.StateChanged`, `PlayerInputReader` | Calcular regra de jogo |
| `PlayerInputReader` | Traduzir ações do Input System em eventos | `InputAction.performed/canceled` | Mover peça diretamente |
| `AutoRepeater` | Repetir uma direção segurada (DAS/ARR) | tempo via `Tick` | Conhecer `GameSession` |
| `BoardSpace` | Converter `GridPosition` em posição local | nada | Desenhar |
| `BoardView` | Desenhar blocos travados | `PieceLocked`, `LinesCleared` | Escrever no tabuleiro |
| `ActivePieceView` | Desenhar a peça atual e o fantasma | `PieceSpawned`, `PieceMoved`, `PieceRotated`, `PieceDescended`, `PieceLocked` | Decidir onde a peça cai |
| `NextPieceView` | Mostrar a próxima peça | `NextPieceChanged` | Sortear peça |
| `HudView` | Mostrar pontos, nível, linhas, recorde | `ScoreChanged`, `LevelChanged`, `LinesChanged` | Calcular pontos |
| `EffectsPlayer` | Partículas, shake, squash | `LinesClearing`, `HardDropped`, `PieceLocked` | Alterar estado de jogo |
| `GameAudioPlayer` | Tocar SFX por evento | eventos da sessão | Conhecer views |
| `MusicLayerController` | Misturar camadas da trilha | `LevelChanged`, `StateChanged` | Conhecer a sessão inteira |

### 5.3 Como evitar dependência circular (resumo)

1. **Assemblies** impedem ciclos entre pastas (a Unity recusa compilar).
2. **Eventos** invertem a dependência: o domínio não conhece quem ouve, então não pode depender dele.
3. **Quem cria liga**: só `GameplayController` faz `new` e `Bind`. Nenhuma view procura outra com `FindObjectOfType`.
4. Se duas classes do mesmo assembly parecem precisar uma da outra, o conceito compartilhado provavelmente é uma **terceira** classe (ex.: `BoardSpace` existe porque `BoardView` e `ActivePieceView` precisavam do mesmo cálculo de coordenadas).

---

## 6. Fluxos de comunicação

### 6.1 Fluxo A: o jogador aperta Espaço (hard drop)

```mermaid
sequenceDiagram
    participant P as Player
    participant IR as PlayerInputReader
    participant GC as GameplayController
    participant GS as GameSession
    participant B as Board
    participant SK as ScoreKeeper
    participant AV as ActivePieceView
    participant AU as GameAudioPlayer
    participant FX as EffectsPlayer
    participant HUD as HudView

    P->>IR: Space pressed (InputAction.performed)
    IR->>GC: HardDropPressed (event)
    GC->>GS: HardDrop()
    GS->>B: CanPlace(piece moved down)? (loop)
    GS->>SK: AddHardDrop(distance)
    SK-->>HUD: ScoreChanged(score)
    GS-->>AU: HardDropped(landedPiece, distance)
    GS-->>FX: HardDropped(landedPiece, distance)
    GS->>B: Lock(piece)
    GS-->>AU: PieceLocked(piece)
    GS-->>FX: PieceLocked(piece)
```

Observe: **uma** chamada de comando entra (`HardDrop()`), **vários** eventos saem. Ninguém no caminho de volta chama de novo o domínio.

### 6.2 Fluxo B: linha completa e janela de eliminação

```mermaid
sequenceDiagram
    participant GC as GameplayController
    participant GS as GameSession
    participant B as Board
    participant SK as ScoreKeeper
    participant FX as EffectsPlayer
    participant AU as GameAudioPlayer
    participant BV as BoardView
    participant MU as MusicLayerController

    Note over GS: Peça travou e há linhas completas
    GS->>B: FindCompletedRows()
    GS-->>FX: LinesClearing(rows)
    GS-->>AU: LinesClearing(rows)
    Note over GS: fase ClearingLines (Tick só conta o atraso)
    GC->>GS: Tick(dt) ... até o atraso acabar
    GS->>B: RemoveRows(rows)
    GS->>SK: AddLineClear(count)
    SK-->>MU: LevelChanged(level) (se subiu)
    GS-->>BV: LinesCleared(count)
    GS->>GS: SpawnNext()
```

Por que existe a janela `ClearingLines`? Porque o *atraso de eliminação* é uma **regra do jogo** (ritmo e leitura da jogada), não um detalhe de animação. O domínio espera N segundos; a view usa esse tempo para a animação. Se a animação fosse esperada pela view, a lógica passaria a depender do visual, que é exatamente a inversão que queremos evitar.

### 6.3 Tabela de eventos (cole em `docs/architecture.md` e mantenha atualizada)

| Evento | Origem | Dados | Ouvintes |
|---|---|---|---|
| `PieceSpawned` | `GameSession` | `Piece` | `ActivePieceView` |
| `PieceMoved` (horizontal, pelo jogador) | `GameSession` | `Piece` | `ActivePieceView`, `GameAudioPlayer` |
| `PieceRotated` | `GameSession` | `Piece` | `ActivePieceView`, `GameAudioPlayer` |
| `PieceDescended` (gravidade ou soft drop) | `GameSession` | `Piece` | `ActivePieceView` |
| `NextPieceChanged` | `GameSession` | `TetrominoType` | `NextPieceView` |
| `HardDropped` | `GameSession` | `Piece landed, int distance` | `GameAudioPlayer`, `EffectsPlayer` |
| `PieceLocked` | `GameSession` | `Piece` | `BoardView`, `ActivePieceView`, `GameAudioPlayer`, `EffectsPlayer` |
| `LinesClearing` | `GameSession` | `IReadOnlyList<int>` linhas | `EffectsPlayer`, `GameAudioPlayer` |
| `LinesCleared` | `GameSession` | `int count` | `BoardView`, `GameAudioPlayer` |
| `ScoreChanged` | `ScoreKeeper` | `int` | `HudView` |
| `LevelChanged` | `ScoreKeeper` | `int` | `HudView`, `GameAudioPlayer`, `MusicLayerController` |
| `LinesChanged` | `ScoreKeeper` | `int` total | `HudView` |
| `GameOver` | `GameSession` | nenhum | `GameplayController`, `GameAudioPlayer`, `EffectsPlayer` |
| `StateChanged` | `GameFlow` | `previous, current` | painéis de UI, `MusicLayerController`, `EffectsPlayer`, `GameplayController` |
| `MatchStarted` | `GameFlow` | nenhum | `GameplayController` |

### 6.4 Fluxo C: Game Over

1. `GameSession` detecta spawn bloqueado ou lock-out e dispara `GameOver`.
2. `GameplayController` ouve, chama `HighScoreTracker.TrySubmit(score)` e `GameFlow.EndMatch()`.
3. `GameFlow` dispara `StateChanged(Playing, GameOver)`.
4. Painel de Game Over aparece, `MusicLayerController` desce a trilha, `EffectsPlayer` toca a animação de "forno esfriando".

Nenhum desses cinco ouvintes conhece os outros.

### 6.5 Onde ficam os "ticks" (tabela do que roda por frame)

| Quem | O que faz por frame | Justificativa |
|---|---|---|
| `GameplayController.Update` | `session.Tick(Time.deltaTime)` se `Playing` | Tempo é a única coisa que precisa ser consultada |
| `AutoRepeater` | Avança contadores de repetição, chamado pelo controller | Tempo |
| `MusicLayerController.Update` | `MoveTowards` nos volumes das camadas (só enquanto há transição) | Interpolação |
| Todo o resto | **Nada** | Reage a eventos |

---
## 7. Exemplos de código C#

Todos os trechos abaixo **formam um conjunto coerente**: os tipos de uma seção são usados nas seguintes. Compilam em Unity 2022.3 LTS ou Unity 6 (C# 9, `.NET Standard 2.1`). Código de produção e de teste usa os mesmos nomes.

Mapa rápido de como as peças se encaixam:

```text
TetrominoType ─► TetrominoShapes ─► Piece ─► Board (IReadOnlyBoard)
                                              ▲
IPieceGenerator ─► GameSession ───────────────┘
GameRules ───────►     │   ├─► ScoreKeeper (eventos de pontuação)
                       │   └─► eventos de partida (PieceLocked, LinesClearing, GameOver...)
                       ▼
        BoardView / ActivePieceView / HudView / GameAudioPlayer (só ouvem)
```

### 7.1 Domínio: tipos básicos (C# puro)

```csharp
// Core/Pieces/TetrominoType.cs
namespace Plokumi.Core
{
    public enum TetrominoType { I, O, T, S, Z, J, L }
}

// Core/Pieces/RotationDirection.cs
namespace Plokumi.Core
{
    public enum RotationDirection { Clockwise, CounterClockwise }
}
```

```csharp
// Core/Board/GridPosition.cs
using System;

namespace Plokumi.Core
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int Column { get; }
        public int Row { get; }

        public GridPosition(int column, int row)
        {
            Column = column;
            Row = row;
        }

        public GridPosition Offset(int columnDelta, int rowDelta)
            => new GridPosition(Column + columnDelta, Row + rowDelta);

        public bool Equals(GridPosition other) => Column == other.Column && Row == other.Row;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Column, Row);
        public override string ToString() => $"({Column}, {Row})";
    }
}
```

`GridPosition` existe em vez de `Vector2Int` por um motivo: **`Core` não pode usar `UnityEngine`**. É um bom exemplo de "pequena duplicação consciente" que protege uma fronteira importante.

```csharp
// Core/Pieces/TetrominoShapes.cs
using System.Collections.Generic;
using System.Linq;

namespace Plokumi.Core
{
    /// <summary>
    /// Immutable catalog of piece shapes. Shapes are DATA (text layouts) and rotations
    /// are computed once, so there is no per-piece rotation code to duplicate.
    /// </summary>
    public static class TetrominoShapes
    {
        // The first text line is the TOP row of the bounding box. '#' marks a filled cell.
        private static readonly string[][] Layouts =
        {
            new[] { "....", "####", "....", "...." }, // I
            new[] { "##", "##" },                     // O
            new[] { ".#.", "###", "..." },            // T
            new[] { ".##", "##.", "..." },            // S
            new[] { "##.", ".##", "..." },            // Z
            new[] { "#..", "###", "..." },            // J
            new[] { "..#", "###", "..." },            // L
        };

        private static readonly GridPosition[][][] Rotations = BuildAllRotations();

        public static int GetBoxSize(TetrominoType type) => Layouts[(int)type].Length;

        public static IReadOnlyList<GridPosition> GetCells(TetrominoType type, int rotation)
            => Rotations[(int)type][rotation & 3];

        private static GridPosition[][][] BuildAllRotations()
        {
            var all = new GridPosition[Layouts.Length][][];
            for (int i = 0; i < Layouts.Length; i++)
            {
                all[i] = BuildRotations(Layouts[i]);
            }
            return all;
        }

        private static GridPosition[][] BuildRotations(string[] layout)
        {
            int size = layout.Length;
            var cells = new List<GridPosition>();
            for (int line = 0; line < size; line++)
            {
                for (int column = 0; column < size; column++)
                {
                    if (layout[line][column] == '#')
                    {
                        cells.Add(new GridPosition(column, size - 1 - line)); // row 0 = bottom
                    }
                }
            }

            var rotations = new GridPosition[4][];
            GridPosition[] current = cells.ToArray();
            for (int step = 0; step < 4; step++)
            {
                rotations[step] = current;
                // Clockwise quarter turn inside the bounding box: (x, y) -> (y, size - 1 - x)
                current = current.Select(c => new GridPosition(c.Row, size - 1 - c.Column)).ToArray();
            }
            return rotations;
        }
    }
}
```

Este é o `static` "bom": **dados imutáveis, calculados uma vez, sem estado de jogo**. A regra do projeto não é "nunca use `static`", é "nunca use `static` **mutável** para estado de jogo".

```csharp
// Core/Pieces/Piece.cs
namespace Plokumi.Core
{
    /// <summary>A piece at a position and rotation. Immutable: every change returns a new value.</summary>
    public readonly struct Piece
    {
        public const int CellCount = 4;

        public TetrominoType Type { get; }
        public int Rotation { get; }          // 0..3
        public GridPosition Origin { get; }   // bottom-left corner of the bounding box

        public Piece(TetrominoType type, int rotation, GridPosition origin)
        {
            Type = type;
            Rotation = rotation & 3;
            Origin = origin;
        }

        public Piece Moved(int columnDelta, int rowDelta)
            => new Piece(Type, Rotation, Origin.Offset(columnDelta, rowDelta));

        public Piece Rotated(RotationDirection direction)
        {
            int step = direction == RotationDirection.Clockwise ? 1 : 3;
            return new Piece(Type, Rotation + step, Origin);
        }

        /// <summary>Absolute board position of one of the four cells. Allocation-free.</summary>
        public GridPosition GetCell(int index)
        {
            GridPosition local = TetrominoShapes.GetCells(Type, Rotation)[index];
            return Origin.Offset(local.Column, local.Row);
        }
    }
}
```

`Piece` ser `readonly struct` elimina uma classe inteira de bugs: ninguém consegue mudar a peça "por fora" sem passar pelo `Board.CanPlace`.

### 7.2 Interfaces: `IPieceGenerator` e `IReadOnlyBoard`

```csharp
// Core/Pieces/IPieceGenerator.cs
namespace Plokumi.Core
{
    /// <summary>Decides which piece comes next. Swappable so tests can use a fixed sequence.</summary>
    public interface IPieceGenerator
    {
        TetrominoType Next();
    }
}

// Core/Pieces/SevenBagGenerator.cs
using System;
using System.Collections.Generic;

namespace Plokumi.Core
{
    public sealed class SevenBagGenerator : IPieceGenerator
    {
        private readonly Random _random;
        private readonly Queue<TetrominoType> _bag = new Queue<TetrominoType>(7);

        public SevenBagGenerator(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public TetrominoType Next()
        {
            if (_bag.Count == 0)
            {
                Refill();
            }
            return _bag.Dequeue();
        }

        private void Refill()
        {
            var pieces = (TetrominoType[])Enum.GetValues(typeof(TetrominoType));
            for (int i = pieces.Length - 1; i > 0; i--) // Fisher-Yates shuffle
            {
                int j = _random.Next(i + 1);
                (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
            }
            foreach (TetrominoType piece in pieces)
            {
                _bag.Enqueue(piece);
            }
        }
    }
}

// Core/Board/IReadOnlyBoard.cs
namespace Plokumi.Core
{
    /// <summary>What views are allowed to know about the board: read access only.</summary>
    public interface IReadOnlyBoard
    {
        int Width { get; }
        int VisibleHeight { get; }
        int TotalHeight { get; }
        TetrominoType? GetCell(int column, int row);
    }
}
```

**Por que `IPieceGenerator` vale a pena:** recebe `System.Random` por construtor. Com uma *seed* fixa o sorteio é reproduzível; com uma implementação falsa nos testes, você controla exatamente qual peça vem. **Risco:** criar interfaces assim para tudo. Esta tem duas implementações reais (produção e teste).

**Por que `IReadOnlyBoard` vale a pena:** é o `Board` visto por quem não deve escrever nele. É encapsulamento aplicado pelo tipo, e não por boa vontade.

### 7.3 O tabuleiro: única fonte da verdade para colisão

```csharp
// Core/Board/Board.cs
using System;
using System.Collections.Generic;

namespace Plokumi.Core
{
    public sealed class Board : IReadOnlyBoard
    {
        private readonly TetrominoType?[,] _cells; // [column, row]; row 0 is the bottom

        public int Width { get; }
        public int VisibleHeight { get; }
        public int TotalHeight { get; }

        public Board(int width, int visibleHeight, int hiddenRows)
        {
            if (width < 4) throw new ArgumentOutOfRangeException(nameof(width));
            if (visibleHeight < 4) throw new ArgumentOutOfRangeException(nameof(visibleHeight));
            if (hiddenRows < 2) throw new ArgumentOutOfRangeException(nameof(hiddenRows));

            Width = width;
            VisibleHeight = visibleHeight;
            TotalHeight = visibleHeight + hiddenRows;
            _cells = new TetrominoType?[Width, TotalHeight];
        }

        public TetrominoType? GetCell(int column, int row) => _cells[column, row];

        /// <summary>The ONLY collision check in the game. Move, rotate, drop, spawn and ghost all use it.</summary>
        public bool CanPlace(Piece piece)
        {
            for (int i = 0; i < Piece.CellCount; i++)
            {
                GridPosition cell = piece.GetCell(i);
                if (!IsInside(cell) || _cells[cell.Column, cell.Row].HasValue)
                {
                    return false;
                }
            }
            return true;
        }

        public void Lock(Piece piece)
        {
            if (!CanPlace(piece))
            {
                throw new InvalidOperationException("Cannot lock a piece that overlaps blocks or leaves the board.");
            }
            for (int i = 0; i < Piece.CellCount; i++)
            {
                GridPosition cell = piece.GetCell(i);
                _cells[cell.Column, cell.Row] = piece.Type;
            }
        }

        /// <summary>True when every cell of the piece sits above the visible area (lock-out).</summary>
        public bool IsEntirelyHidden(Piece piece)
        {
            for (int i = 0; i < Piece.CellCount; i++)
            {
                if (piece.GetCell(i).Row < VisibleHeight)
                {
                    return false;
                }
            }
            return true;
        }

        public IReadOnlyList<int> FindCompletedRows()
        {
            var rows = new List<int>();
            for (int row = 0; row < TotalHeight; row++)
            {
                if (IsRowFull(row))
                {
                    rows.Add(row);
                }
            }
            return rows;
        }

        public void RemoveRows(IReadOnlyList<int> rows)
        {
            int writeRow = 0;
            for (int readRow = 0; readRow < TotalHeight; readRow++)
            {
                if (Contains(rows, readRow))
                {
                    continue;
                }
                if (writeRow != readRow)
                {
                    CopyRow(readRow, writeRow);
                }
                writeRow++;
            }
            for (int row = writeRow; row < TotalHeight; row++)
            {
                ClearRow(row);
            }
        }

        private bool IsInside(GridPosition cell)
            => cell.Column >= 0 && cell.Column < Width && cell.Row >= 0 && cell.Row < TotalHeight;

        private bool IsRowFull(int row)
        {
            for (int column = 0; column < Width; column++)
            {
                if (!_cells[column, row].HasValue) return false;
            }
            return true;
        }

        private void CopyRow(int from, int to)
        {
            for (int column = 0; column < Width; column++)
            {
                _cells[column, to] = _cells[column, from];
            }
        }

        private void ClearRow(int row)
        {
            for (int column = 0; column < Width; column++)
            {
                _cells[column, row] = null;
            }
        }

        private static bool Contains(IReadOnlyList<int> rows, int value)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] == value) return true;
            }
            return false;
        }
    }
}
```

`Board` **não dispara eventos nem sabe de pontuação**. Ele responde perguntas ("cabe?") e executa operações ("trave", "remova"). Quem anuncia o que aconteceu é a `GameSession`. Isso mantém a classe pequena e fácil de testar.

### 7.4 Configuração: regras imutáveis e `ScriptableObject`

```csharp
// Core/Scoring/GravityRules.cs
using System;

namespace Plokumi.Core
{
    public sealed class GravityRules
    {
        private readonly float _baseInterval;
        private readonly float _decayPerLevel;
        private readonly float _minInterval;
        private readonly float _softDropInterval;

        public GravityRules(float baseInterval, float decayPerLevel, float minInterval, float softDropInterval)
        {
            if (baseInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(baseInterval));
            if (decayPerLevel <= 0f || decayPerLevel > 1f) throw new ArgumentOutOfRangeException(nameof(decayPerLevel));
            if (minInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(minInterval));
            if (softDropInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(softDropInterval));

            _baseInterval = baseInterval;
            _decayPerLevel = decayPerLevel;
            _minInterval = minInterval;
            _softDropInterval = softDropInterval;
        }

        /// <summary>Seconds per row. Shrinks geometrically with the level, never below the minimum.</summary>
        public float GetFallInterval(int level, bool isSoftDropping)
        {
            float interval = Math.Max(_minInterval, _baseInterval * (float)Math.Pow(_decayPerLevel, level));
            return isSoftDropping ? Math.Min(interval, _softDropInterval) : interval;
        }
    }
}

// Core/Scoring/ScoringRules.cs
using System;

namespace Plokumi.Core
{
    public sealed class ScoringRules
    {
        private readonly int[] _lineClearPoints; // index = lines cleared at once (0..4)

        public int SoftDropPointsPerCell { get; }
        public int HardDropPointsPerCell { get; }

        public ScoringRules(int[] lineClearPoints, int softDropPointsPerCell, int hardDropPointsPerCell)
        {
            if (lineClearPoints == null || lineClearPoints.Length != 5)
            {
                throw new ArgumentException("Expected 5 entries (0 to 4 lines).", nameof(lineClearPoints));
            }
            _lineClearPoints = (int[])lineClearPoints.Clone();
            SoftDropPointsPerCell = softDropPointsPerCell;
            HardDropPointsPerCell = hardDropPointsPerCell;
        }

        public int GetLineClearPoints(int lines) => _lineClearPoints[lines];
    }
}

// Core/Session/GameRules.cs
namespace Plokumi.Core
{
    /// <summary>Everything a designer can tune, frozen into one immutable object per match.</summary>
    public sealed class GameRules
    {
        /// <summary>Domain invariant (not configurable): rows above the visible area where pieces spawn.</summary>
        public const int HiddenRows = 2;

        public int BoardWidth { get; }
        public int VisibleHeight { get; }
        public int LinesPerLevel { get; }
        public float LineClearDelaySeconds { get; }
        public GravityRules Gravity { get; }
        public ScoringRules Scoring { get; }

        public GameRules(int boardWidth, int visibleHeight, int linesPerLevel,
                         float lineClearDelaySeconds, GravityRules gravity, ScoringRules scoring)
        {
            BoardWidth = boardWidth;
            VisibleHeight = visibleHeight;
            LinesPerLevel = linesPerLevel;
            LineClearDelaySeconds = lineClearDelaySeconds;
            Gravity = gravity;
            Scoring = scoring;
        }

        /// <summary>Handy for tests: no asset required.</summary>
        public static GameRules CreateDefault() => new GameRules(
            boardWidth: 10,
            visibleHeight: 20,
            linesPerLevel: 10,
            lineClearDelaySeconds: 0.35f,
            gravity: new GravityRules(0.8f, 0.85f, 0.05f, 0.04f),
            scoring: new ScoringRules(new[] { 0, 100, 300, 500, 800 }, 1, 2));
    }
}
```

```csharp
// Config/GameConfig.cs   (assembly Plokumi.Config, references Plokumi.Core)
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Config
{
    /// <summary>
    /// Designer-facing tuning data. READ-ONLY at runtime: fields are private and the only
    /// output is an immutable GameRules object, so no code can mutate the asset by accident.
    /// </summary>
    [CreateAssetMenu(menuName = "Plokumi/Game Config", fileName = "game-config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Board")]
        [SerializeField, Min(4)] private int _boardWidth = 10;
        [SerializeField, Min(4)] private int _visibleHeight = 20;

        [Header("Progression")]
        [SerializeField, Min(1)] private int _linesPerLevel = 10;
        [SerializeField, Min(0f)] private float _lineClearDelaySeconds = 0.35f;

        [Header("Gravity (seconds per row)")]
        [SerializeField, Min(0.01f)] private float _baseFallInterval = 0.8f;
        [SerializeField, Range(0.5f, 0.99f)] private float _decayPerLevel = 0.85f;
        [SerializeField, Min(0.01f)] private float _minFallInterval = 0.05f;
        [SerializeField, Min(0.01f)] private float _softDropInterval = 0.04f;

        [Header("Scoring")]
        [Tooltip("Points for clearing 0, 1, 2, 3 and 4 lines at once. Multiplied by (level + 1).")]
        [SerializeField] private int[] _lineClearPoints = { 0, 100, 300, 500, 800 };
        [SerializeField, Min(0)] private int _softDropPointsPerCell = 1;
        [SerializeField, Min(0)] private int _hardDropPointsPerCell = 2;

        public GameRules ToRules() => new GameRules(
            _boardWidth,
            _visibleHeight,
            _linesPerLevel,
            _lineClearDelaySeconds,
            new GravityRules(_baseFallInterval, _decayPerLevel, _minFallInterval, _softDropInterval),
            new ScoringRules(_lineClearPoints, _softDropPointsPerCell, _hardDropPointsPerCell));
    }
}
```

Observe a separação pedida: o `GameConfig` é **configuração** (mora no projeto, compartilhada). O que muda durante a partida (peça atual, pontuação) mora em `GameSession`. **Não há `static` em lugar nenhum.**

Sobre a curva de gravidade: com `0.8 × 0.85^nível`, o nível 0 cai a cada 0,80 s, o 10 a ~0,16 s e o 15 a ~0,07 s. Seu histórico com modelagem matemática ajuda aqui: **plote a curva** (uma planilha serve) antes de aceitar os números, e valide que a diferença percebida entre níveis seja gradual.

### 7.5 Pontuação com eventos

```csharp
// Core/Scoring/ScoreKeeper.cs
using System;

namespace Plokumi.Core
{
    public sealed class ScoreKeeper
    {
        private readonly ScoringRules _scoring;
        private readonly int _linesPerLevel;

        public int Score { get; private set; }
        public int Level { get; private set; }       // zero-based; the HUD shows Level + 1
        public int TotalLines { get; private set; }

        public event Action<int> ScoreChanged;
        public event Action<int> LevelChanged;
        public event Action<int> LinesChanged;

        public ScoreKeeper(ScoringRules scoring, int linesPerLevel)
        {
            _scoring = scoring ?? throw new ArgumentNullException(nameof(scoring));
            if (linesPerLevel < 1) throw new ArgumentOutOfRangeException(nameof(linesPerLevel));
            _linesPerLevel = linesPerLevel;
        }

        public void AddSoftDrop(int cells) => AddPoints(cells * _scoring.SoftDropPointsPerCell);

        public void AddHardDrop(int cells) => AddPoints(cells * _scoring.HardDropPointsPerCell);

        public void AddLineClear(int lines)
        {
            if (lines < 1 || lines > 4) throw new ArgumentOutOfRangeException(nameof(lines));

            AddPoints(_scoring.GetLineClearPoints(lines) * (Level + 1)); // uses the level BEFORE this clear
            TotalLines += lines;
            LinesChanged?.Invoke(TotalLines);

            int newLevel = TotalLines / _linesPerLevel;
            if (newLevel != Level)
            {
                Level = newLevel;
                LevelChanged?.Invoke(Level);
            }
        }

        private void AddPoints(int points)
        {
            if (points == 0) return;
            Score += points;
            ScoreChanged?.Invoke(Score);
        }
    }
}
```

Veja o exemplo de evento `Action` que você pediu: `ScoreChanged` informa **o novo valor** e não sabe quem ouve. O HUD, um efeito de "pulo" no número e um som de recorde podem assinar sem que `ScoreKeeper` mude uma linha.

### 7.6 `GameSession`: o orquestrador

```csharp
// Core/Session/SessionPhase.cs
namespace Plokumi.Core
{
    public enum SessionPhase { Falling, ClearingLines, GameOver }
}

// Core/Session/GameSession.cs
using System;
using System.Collections.Generic;

namespace Plokumi.Core
{
    /// <summary>
    /// One match. Receives commands (TryMove, TryRotate, HardDrop, Tick...) and announces
    /// what happened through events. Knows nothing about Unity, UI or audio.
    /// </summary>
    public sealed class GameSession
    {
        private static readonly int[] KickOffsets = { 0, -1, 1, -2, 2 };

        private readonly GameRules _rules;
        private readonly IPieceGenerator _generator;
        private readonly Board _board;

        private Piece _current;
        private IReadOnlyList<int> _pendingRows = Array.Empty<int>();
        private float _fallTimer;
        private float _clearTimer;
        private bool _isSoftDropping;
        private bool _started;

        public SessionPhase Phase { get; private set; } = SessionPhase.Falling;
        public ScoreKeeper Score { get; }
        public IReadOnlyBoard Board => _board;
        public Piece CurrentPiece => _current;
        public TetrominoType NextPiece { get; private set; }

        public event Action<Piece> PieceSpawned;
        public event Action<Piece> PieceMoved;       // horizontal, player-driven
        public event Action<Piece> PieceRotated;
        public event Action<Piece> PieceDescended;   // one row down (gravity or soft drop)
        public event Action<Piece, int> HardDropped; // landed piece, distance in rows
        public event Action<Piece> PieceLocked;
        public event Action<TetrominoType> NextPieceChanged;
        public event Action<IReadOnlyList<int>> LinesClearing; // rows about to disappear
        public event Action<int> LinesCleared;                 // how many rows disappeared
        public event Action GameOver;

        public GameSession(GameRules rules, IPieceGenerator generator)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));
            _board = new Board(rules.BoardWidth, rules.VisibleHeight, GameRules.HiddenRows);
            Score = new ScoreKeeper(rules.Scoring, rules.LinesPerLevel);
        }

        /// <summary>Call AFTER subscribing to events, so listeners receive the first spawn.</summary>
        public void Start()
        {
            if (_started) throw new InvalidOperationException("Session already started.");
            _started = true;
            NextPiece = _generator.Next();
            SpawnNext();
        }

        // ---- Time ----------------------------------------------------------------

        public void Tick(float deltaSeconds)
        {
            switch (Phase)
            {
                case SessionPhase.Falling: TickFalling(deltaSeconds); break;
                case SessionPhase.ClearingLines: TickClearing(deltaSeconds); break;
            }
        }

        private void TickFalling(float deltaSeconds)
        {
            _fallTimer += deltaSeconds;
            float interval = _rules.Gravity.GetFallInterval(Score.Level, _isSoftDropping);

            while (_fallTimer >= interval && Phase == SessionPhase.Falling)
            {
                _fallTimer -= interval;
                if (!TryStepDown(_isSoftDropping))
                {
                    LockCurrentPiece();
                }
            }
        }

        private void TickClearing(float deltaSeconds)
        {
            _clearTimer -= deltaSeconds;
            if (_clearTimer > 0f) return;

            int count = _pendingRows.Count;
            _board.RemoveRows(_pendingRows);
            _pendingRows = Array.Empty<int>();
            Score.AddLineClear(count);
            Phase = SessionPhase.Falling;
            LinesCleared?.Invoke(count);
            SpawnNext();
        }

        // ---- Commands ------------------------------------------------------------

        public bool TryMove(int columnDelta)
        {
            if (Phase != SessionPhase.Falling) return false;

            Piece moved = _current.Moved(columnDelta, 0);
            if (!_board.CanPlace(moved)) return false;

            _current = moved;
            PieceMoved?.Invoke(_current);
            return true;
        }

        public bool TryRotate(RotationDirection direction)
        {
            if (Phase != SessionPhase.Falling) return false;

            Piece rotated = _current.Rotated(direction);
            foreach (int kick in KickOffsets) // simple wall kick: try sliding sideways
            {
                Piece candidate = rotated.Moved(kick, 0);
                if (_board.CanPlace(candidate))
                {
                    _current = candidate;
                    PieceRotated?.Invoke(_current);
                    return true;
                }
            }
            return false;
        }

        public void SetSoftDrop(bool isActive) => _isSoftDropping = isActive;

        public void HardDrop()
        {
            if (Phase != SessionPhase.Falling) return;

            Piece landing = GetLandingPiece();
            int distance = _current.Origin.Row - landing.Origin.Row;
            _current = landing;
            Score.AddHardDrop(distance);
            HardDropped?.Invoke(_current, distance);
            LockCurrentPiece();
        }

        /// <summary>Where the current piece would land. Used by the ghost piece and by HardDrop.</summary>
        public Piece GetLandingPiece()
        {
            Piece landing = _current;
            while (_board.CanPlace(landing.Moved(0, -1)))
            {
                landing = landing.Moved(0, -1);
            }
            return landing;
        }

        // ---- Internals -----------------------------------------------------------

        private bool TryStepDown(bool awardSoftDropPoint)
        {
            Piece lowered = _current.Moved(0, -1);
            if (!_board.CanPlace(lowered)) return false;

            _current = lowered;
            if (awardSoftDropPoint)
            {
                Score.AddSoftDrop(1);
            }
            PieceDescended?.Invoke(_current);
            return true;
        }

        private void LockCurrentPiece()
        {
            _board.Lock(_current);
            PieceLocked?.Invoke(_current);

            if (_board.IsEntirelyHidden(_current)) // lock-out
            {
                EndGame();
                return;
            }

            IReadOnlyList<int> rows = _board.FindCompletedRows();
            if (rows.Count == 0)
            {
                SpawnNext();
                return;
            }

            _pendingRows = rows;
            _clearTimer = _rules.LineClearDelaySeconds;
            Phase = SessionPhase.ClearingLines;
            LinesClearing?.Invoke(rows);
        }

        private void SpawnNext()
        {
            TetrominoType type = NextPiece;
            NextPiece = _generator.Next();
            NextPieceChanged?.Invoke(NextPiece);

            int boxSize = TetrominoShapes.GetBoxSize(type);
            var origin = new GridPosition((_board.Width - boxSize) / 2, _board.TotalHeight - boxSize);
            _current = new Piece(type, 0, origin);
            _fallTimer = 0f;

            if (!_board.CanPlace(_current)) // block-out
            {
                EndGame();
                return;
            }
            PieceSpawned?.Invoke(_current);
        }

        private void EndGame()
        {
            Phase = SessionPhase.GameOver;
            GameOver?.Invoke();
        }
    }
}
```

**Pontos de atenção que valem estudar:**

- Os eventos de movimento são **separados por intenção** (`PieceMoved`, `PieceRotated`, `PieceDescended`). O áudio não precisa "adivinhar" o que mudou comparando peças. É melhor o domínio dizer o que aconteceu.
- `Phase` não é uma máquina de estados completa, é um `enum` simples: três valores, duas transições.
- `GameSession` **não sabe** o que é pausa. Pausar é não chamar `Tick`.
- **Risco principal:** esta classe crescer. Se ganhar *lock delay*, *hold* e *combo*, extraia `LockDelayTimer` e `HoldSlot` como classes pequenas em vez de aumentar a `GameSession`.

### 7.7 Fluxo do app: `GameFlow` e `HighScoreTracker`

```csharp
// Core/Flow/GameFlow.cs
using System;

namespace Plokumi.Core
{
    public enum GameFlowState { Menu, Playing, Paused, GameOver }

    /// <summary>Which screen/mode the app is in, and which transitions are legal.</summary>
    public sealed class GameFlow
    {
        public GameFlowState Current { get; private set; } = GameFlowState.Menu;

        public event Action<GameFlowState, GameFlowState> StateChanged; // previous, current
        public event Action MatchStarted;

        /// <summary>Allowed from Menu, Paused (restart) and GameOver.</summary>
        public bool StartMatch()
        {
            if (Current == GameFlowState.Playing) return false;
            ChangeState(GameFlowState.Playing);
            MatchStarted?.Invoke();
            return true;
        }

        public bool Pause() => TryChange(GameFlowState.Playing, GameFlowState.Paused);
        public bool Resume() => TryChange(GameFlowState.Paused, GameFlowState.Playing);
        public bool EndMatch() => TryChange(GameFlowState.Playing, GameFlowState.GameOver);

        public bool QuitToMenu()
        {
            if (Current != GameFlowState.Paused && Current != GameFlowState.GameOver) return false;
            ChangeState(GameFlowState.Menu);
            return true;
        }

        private bool TryChange(GameFlowState required, GameFlowState next)
        {
            if (Current != required) return false;
            ChangeState(next);
            return true;
        }

        private void ChangeState(GameFlowState next)
        {
            GameFlowState previous = Current;
            Current = next;
            StateChanged?.Invoke(previous, next);
        }
    }
}

// Core/Persistence/IHighScoreStore.cs and HighScoreTracker.cs
namespace Plokumi.Core
{
    public interface IHighScoreStore
    {
        int Load();
        void Save(int score);
    }

    public sealed class HighScoreTracker
    {
        private readonly IHighScoreStore _store;

        public int HighScore { get; private set; }

        public HighScoreTracker(IHighScoreStore store)
        {
            _store = store ?? throw new System.ArgumentNullException(nameof(store));
            HighScore = store.Load();
        }

        /// <returns>True when the score is a new record (and was saved).</returns>
        public bool TrySubmit(int score)
        {
            if (score <= HighScore) return false;
            HighScore = score;
            _store.Save(score);
            return true;
        }
    }
}
```

```csharp
// App/PlayerPrefsHighScoreStore.cs   (the only place that knows PlayerPrefs)
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.App
{
    public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
    {
        private const string Key = "plokumi.highscore";

        public int Load() => PlayerPrefs.GetInt(Key, 0);

        public void Save(int score)
        {
            PlayerPrefs.SetInt(Key, score);
            PlayerPrefs.Save(); // on WebGL this flushes to the browser's IndexedDB
        }
    }
}
```

### 7.8 Apresentação visual: views que só ouvem

```csharp
// Config/PieceTheme.cs
using System;
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Config
{
    /// <summary>Maps each piece type to its tile sprite. Artists edit this; code never changes.</summary>
    [CreateAssetMenu(menuName = "Plokumi/Piece Theme", fileName = "piece-theme")]
    public sealed class PieceTheme : ScriptableObject
    {
        [SerializeField] private Sprite[] _tileSprites; // index = (int)TetrominoType
        [SerializeField] private Sprite _ghostSprite;

        public Sprite GhostSprite => _ghostSprite;

        public Sprite GetTileSprite(TetrominoType type) => _tileSprites[(int)type];

        private void OnValidate()
        {
            int expected = Enum.GetValues(typeof(TetrominoType)).Length;
            if (_tileSprites == null || _tileSprites.Length != expected)
            {
                Array.Resize(ref _tileSprites, expected); // stays in sync with the enum, no magic number
            }
        }
    }
}
```

```csharp
// Presentation/BoardSpace.cs   (single place that converts grid cells to local positions: DRY)
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Presentation
{
    public sealed class BoardSpace : MonoBehaviour
    {
        [SerializeField] private float _cellSize = 1f; // 16 px at 16 pixels-per-unit

        public Vector3 ToLocal(GridPosition cell) => new Vector3(cell.Column * _cellSize, cell.Row * _cellSize, 0f);
    }
}
```

```csharp
// Presentation/BoardView.cs
using Plokumi.Config;
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Presentation
{
    /// <summary>Draws locked blocks. Pure listener: it can read the board but never write to it.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] private PieceTheme _theme;
        [SerializeField] private BoardSpace _space;
        [SerializeField] private SpriteRenderer _tilePrefab;

        private SpriteRenderer[,] _tiles;
        private IReadOnlyBoard _board;
        private GameSession _session;

        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _board = session.Board;
            EnsureGrid();

            _session.PieceLocked += HandlePieceLocked;
            _session.LinesCleared += HandleLinesCleared;
            Redraw();
        }

        public void Unbind()
        {
            if (_session == null) return;
            _session.PieceLocked -= HandlePieceLocked;
            _session.LinesCleared -= HandleLinesCleared;
            _session = null;
            _board = null;
        }

        private void OnDestroy() => Unbind();

        private void EnsureGrid()
        {
            if (_tiles != null) return; // built once; restarting a match reuses the same tiles

            _tiles = new SpriteRenderer[_board.Width, _board.VisibleHeight];
            for (int column = 0; column < _board.Width; column++)
            {
                for (int row = 0; row < _board.VisibleHeight; row++)
                {
                    SpriteRenderer tile = Instantiate(_tilePrefab, _space.transform);
                    tile.transform.localPosition = _space.ToLocal(new GridPosition(column, row));
                    tile.enabled = false;
                    _tiles[column, row] = tile;
                }
            }
        }

        private void HandlePieceLocked(Piece piece) => Redraw();
        private void HandleLinesCleared(int count) => Redraw();

        private void Redraw()
        {
            for (int column = 0; column < _board.Width; column++)
            {
                for (int row = 0; row < _board.VisibleHeight; row++)
                {
                    TetrominoType? cell = _board.GetCell(column, row);
                    SpriteRenderer tile = _tiles[column, row];
                    tile.enabled = cell.HasValue;
                    if (cell.HasValue)
                    {
                        tile.sprite = _theme.GetTileSprite(cell.Value);
                    }
                }
            }
        }
    }
}
```

```csharp
// Presentation/ActivePieceView.cs
using Plokumi.Config;
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Presentation
{
    /// <summary>Draws the falling piece and its ghost (landing preview).</summary>
    public sealed class ActivePieceView : MonoBehaviour
    {
        [SerializeField] private PieceTheme _theme;
        [SerializeField] private BoardSpace _space;
        [SerializeField] private SpriteRenderer[] _pieceTiles; // exactly Piece.CellCount
        [SerializeField] private SpriteRenderer[] _ghostTiles; // exactly Piece.CellCount

        private GameSession _session;

        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _session.PieceSpawned += Render;
            _session.PieceMoved += Render;
            _session.PieceRotated += Render;
            _session.PieceDescended += Render;
            _session.PieceLocked += HandlePieceLocked;
            HideAll();
        }

        public void Unbind()
        {
            if (_session == null) return;
            _session.PieceSpawned -= Render;
            _session.PieceMoved -= Render;
            _session.PieceRotated -= Render;
            _session.PieceDescended -= Render;
            _session.PieceLocked -= HandlePieceLocked;
            _session = null;
        }

        private void OnDestroy() => Unbind();

        private void Render(Piece piece)
        {
            Piece landing = _session.GetLandingPiece();
            Sprite sprite = _theme.GetTileSprite(piece.Type);
            int visibleHeight = _session.Board.VisibleHeight;

            for (int i = 0; i < Piece.CellCount; i++)
            {
                ShowTile(_pieceTiles[i], sprite, piece.GetCell(i), visibleHeight);
                ShowTile(_ghostTiles[i], _theme.GhostSprite, landing.GetCell(i), visibleHeight);
            }
        }

        private void ShowTile(SpriteRenderer tile, Sprite sprite, GridPosition cell, int visibleHeight)
        {
            tile.enabled = cell.Row < visibleHeight; // hide cells still in the spawn rows
            tile.sprite = sprite;
            tile.transform.localPosition = _space.ToLocal(cell);
        }

        private void HandlePieceLocked(Piece piece) => HideAll();

        private void HideAll()
        {
            for (int i = 0; i < Piece.CellCount; i++)
            {
                _pieceTiles[i].enabled = false;
                _ghostTiles[i].enabled = false;
            }
        }
    }
}
```

Duas coisas para notar: (1) o `Update` não aparece em nenhuma view; (2) a view **nunca decide** onde a peça cai, só pergunta `GetLandingPiece()`, a mesma função que o hard drop usa. Isso é DRY aplicado.

```csharp
// Presentation/HudView.cs   (add "Unity.TextMeshPro" to the asmdef references)
using Plokumi.Core;
using TMPro;
using UnityEngine;

namespace Plokumi.Presentation
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _scoreLabel;
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private TMP_Text _linesLabel;

        private ScoreKeeper _score;

        public void Bind(GameSession session)
        {
            Unbind();
            _score = session.Score;
            _score.ScoreChanged += ShowScore;
            _score.LevelChanged += ShowLevel;
            _score.LinesChanged += ShowLines;

            ShowScore(_score.Score);
            ShowLevel(_score.Level);
            ShowLines(_score.TotalLines);
        }

        public void Unbind()
        {
            if (_score == null) return;
            _score.ScoreChanged -= ShowScore;
            _score.LevelChanged -= ShowLevel;
            _score.LinesChanged -= ShowLines;
            _score = null;
        }

        private void OnDestroy() => Unbind();

        // string allocations happen only when a value changes, never per frame
        private void ShowScore(int score) => _scoreLabel.text = score.ToString();
        private void ShowLevel(int level) => _levelLabel.text = (level + 1).ToString();
        private void ShowLines(int lines) => _linesLabel.text = lines.ToString();
    }
}
```

### 7.9 Áudio por eventos e raiz de composição

```csharp
// Audio/AudioCue.cs, AudioCueSet.cs   (enum + ScriptableObject: no magic strings for sounds)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Plokumi.Audio
{
    public enum AudioCue
    {
        Move, Rotate, Lock, HardDrop,
        LineClear1, LineClear2, LineClear3, LineClear4,
        LevelUp, GameOver, MenuMove, MenuConfirm
    }

    [CreateAssetMenu(menuName = "Plokumi/Audio Cue Set", fileName = "audio-cue-set")]
    public sealed class AudioCueSet : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public AudioCue Cue;
            public AudioClip[] Variations;
        }

        [SerializeField] private Entry[] _entries;

        private Dictionary<AudioCue, AudioClip[]> _lookup; // runtime cache, not serialized

        public AudioClip GetClip(AudioCue cue)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<AudioCue, AudioClip[]>();
                foreach (Entry entry in _entries) _lookup[entry.Cue] = entry.Variations;
            }
            if (!_lookup.TryGetValue(cue, out AudioClip[] clips) || clips.Length == 0) return null;
            return clips[UnityEngine.Random.Range(0, clips.Length)];
        }
    }
}
```

```csharp
// Audio/GameAudioPlayer.cs   (assembly Plokumi.Audio references Plokumi.Core only)
using System.Collections.Generic;
using Plokumi.Core;
using UnityEngine;

namespace Plokumi.Audio
{
    public sealed class GameAudioPlayer : MonoBehaviour
    {
        [SerializeField] private AudioCueSet _cues;
        [SerializeField] private AudioSource _sfxSource;

        private GameSession _session;

        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _session.PieceMoved += HandleMoved;
            _session.PieceRotated += HandleRotated;
            _session.PieceLocked += HandleLocked;
            _session.HardDropped += HandleHardDropped;
            _session.LinesClearing += HandleLinesClearing;
            _session.Score.LevelChanged += HandleLevelChanged;
            _session.GameOver += HandleGameOver;
        }

        public void Unbind()
        {
            if (_session == null) return;
            _session.PieceMoved -= HandleMoved;
            _session.PieceRotated -= HandleRotated;
            _session.PieceLocked -= HandleLocked;
            _session.HardDropped -= HandleHardDropped;
            _session.LinesClearing -= HandleLinesClearing;
            _session.Score.LevelChanged -= HandleLevelChanged;
            _session.GameOver -= HandleGameOver;
            _session = null;
        }

        private void OnDestroy() => Unbind();

        private void HandleMoved(Piece piece) => Play(AudioCue.Move);
        private void HandleRotated(Piece piece) => Play(AudioCue.Rotate);
        private void HandleLocked(Piece piece) => Play(AudioCue.Lock);
        private void HandleHardDropped(Piece piece, int distance) => Play(AudioCue.HardDrop);
        private void HandleLevelChanged(int level) => Play(AudioCue.LevelUp);
        private void HandleGameOver() => Play(AudioCue.GameOver);

        private void HandleLinesClearing(IReadOnlyList<int> rows)
        {
            switch (rows.Count)
            {
                case 1: Play(AudioCue.LineClear1); break;
                case 2: Play(AudioCue.LineClear2); break;
                case 3: Play(AudioCue.LineClear3); break;
                default: Play(AudioCue.LineClear4); break;
            }
        }

        private void Play(AudioCue cue)
        {
            AudioClip clip = _cues.GetClip(cue);
            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }
    }
}
```

```csharp
// App/GameplayController.cs   (the composition root: the ONLY class that creates and wires things)
using Plokumi.Audio;
using Plokumi.Config;
using Plokumi.Core;
using Plokumi.Input;
using Plokumi.Presentation;
using UnityEngine;

namespace Plokumi.App
{
    public sealed class GameplayController : MonoBehaviour
    {
        [SerializeField] private GameConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private BoardView _boardView;
        [SerializeField] private ActivePieceView _activePieceView;
        [SerializeField] private HudView _hudView;
        [SerializeField] private GameAudioPlayer _audioPlayer;

        private readonly GameFlow _flow = new GameFlow();
        private HighScoreTracker _highScore;
        private GameSession _session;

        public GameFlow Flow => _flow; // UI panels bind to this
        public HighScoreTracker HighScore => _highScore;

        private GameSession ActiveSession => _flow.Current == GameFlowState.Playing ? _session : null;

        private void Awake()
        {
            _highScore = new HighScoreTracker(new PlayerPrefsHighScoreStore());
        }

        private void OnEnable()
        {
            _flow.MatchStarted += BeginMatch;
            _input.MoveRequested += HandleMove;
            _input.RotateRequested += HandleRotate;
            _input.SoftDropChanged += HandleSoftDrop;
            _input.HardDropRequested += HandleHardDrop;
        }

        private void OnDisable()
        {
            _flow.MatchStarted -= BeginMatch;
            _input.MoveRequested -= HandleMove;
            _input.RotateRequested -= HandleRotate;
            _input.SoftDropChanged -= HandleSoftDrop;
            _input.HardDropRequested -= HandleHardDrop;
            DisposeSession();
        }

        // The only per-frame work: advance game time. Everything else is event-driven.
        private void Update() => ActiveSession?.Tick(Time.deltaTime);

        private void BeginMatch()
        {
            DisposeSession();

            _session = new GameSession(_config.ToRules(), new SevenBagGenerator(new System.Random()));
            _session.GameOver += HandleGameOver;

            _boardView.Bind(_session);          // 1) create  2) subscribe  3) start
            _activePieceView.Bind(_session);
            _hudView.Bind(_session);
            _audioPlayer.Bind(_session);

            _session.Start();
        }

        private void DisposeSession()
        {
            if (_session == null) return;
            _session.GameOver -= HandleGameOver;
            _boardView.Unbind();
            _activePieceView.Unbind();
            _hudView.Unbind();
            _audioPlayer.Unbind();
            _session = null;
        }

        private void HandleGameOver()
        {
            _highScore.TrySubmit(_session.Score.Score);
            _flow.EndMatch();
        }

        private void HandleMove(int direction) => ActiveSession?.TryMove(direction);
        private void HandleRotate(RotationDirection direction) => ActiveSession?.TryRotate(direction);
        private void HandleSoftDrop(bool isActive) => ActiveSession?.SetSoftDrop(isActive);
        private void HandleHardDrop() => ActiveSession?.HardDrop();
    }
}
```

`PlayerInputReader` (assembly `Plokumi.Input`) expõe apenas `event Action<int> MoveRequested`, `event Action<RotationDirection> RotateRequested`, `event Action<bool> SoftDropChanged`, `event Action HardDropRequested` e `event Action PauseRequested`, alimentados pelos `InputAction.performed/canceled` do New Input System. A repetição ao segurar (DAS/ARR) fica em um `AutoRepeater` pequeno e testável, dentro desse assembly. Escrever essa classe é parte do seu estudo da semana 3.

**Onde a "magia" está:** `GameplayController` é a única classe que conhece todas as outras, e **só liga**. Se ele crescer com `if`s de regra, o vício 2 voltou.

---

## 8. Estratégia de testes

### 8.1 Como testar a lógica sem iniciar uma cena

Três decisões tornam isso possível:

1. **`Core` é C# puro.** `Board`, `GameSession` e `ScoreKeeper` são classes comuns: `new Board(10, 20, 2)` funciona em qualquer lugar.
2. **Edit Mode Tests.** Rodam dentro do Editor, sem *Play Mode* e sem cena. São rápidos (milissegundos), o que incentiva rodar sempre.
3. **O tempo é um parâmetro.** `session.Tick(0.8f)` simula 0,8 s instantaneamente. Não existe `Time.deltaTime` dentro do domínio, então nenhum teste precisa esperar.

Configuração (`Plokumi.Tests.EditMode.asmdef`):

```json
{
  "name": "Plokumi.Tests.EditMode",
  "rootNamespace": "Plokumi.Tests",
  "references": [ "Plokumi.Core", "UnityEngine.TestRunner", "UnityEditor.TestRunner" ],
  "includePlatforms": [ "Editor" ],
  "overrideReferences": true,
  "precompiledReferences": [ "nunit.framework.dll" ],
  "defineConstraints": [ "UNITY_INCLUDE_TESTS" ],
  "autoReferenced": false
}
```

Abra com **Window > General > Test Runner > EditMode**.

### 8.2 Os 10 testes (cada um prova uma regra, não um número)

| # | Nome do teste | Regra que comprova | Arrange / Act / Assert (resumo) |
|---|---|---|---|
| 1 | `Rotated_Clockwise_TPieceBumpPointsRight` | Geometria da rotação | T em rotação 0 girado 1× horário tem as células esperadas |
| 2 | `CanPlace_ReturnsFalse_WhenPieceCrossesLeftWall` | Colisão com borda | O em coluna -1 não cabe |
| 3 | `CanPlace_ReturnsFalse_WhenOverlappingLockedBlock` | Colisão com blocos | Trava um O; segundo O na mesma posição não cabe |
| 4 | `RemoveRows_ShiftsRowsAboveDown` | Remoção de linha | Linha cheia + O acima; após remover, O desce 1 linha |
| 5 | `TryRotate_KicksPieceAwayFromLeftWall` | Wall kick | I vertical na parede esquerda gira e termina dentro do tabuleiro |
| 6 | `AddLineClear_MultipliesPointsByLevelAndRaisesLevel` | Pontuação e nível | 2 linhas no nível 0 e 1 linha no nível 1 somam 500 |
| 7 | `HardDrop_RaisesGameOver_WhenStackReachesTheTop` | Game Over (lock-out) | Empilhar O's no centro até estourar dispara o evento |
| 8 | `HardDrop_LocksPieceOnFloor_AndAwardsPointsPerRow` | Hard drop | Peça termina no piso e soma 2 pontos por linha |
| 9 | `SevenBag_ReturnsEveryPieceOncePerBag` | Justiça do gerador | 7 sorteios seguidos têm 7 tipos distintos |
| 10 | `GetFallInterval_DecreasesWithLevel_AndNeverBelowMinimum` | Progressão de dificuldade | Intervalo diminui por nível e respeita o mínimo |

**Teste bônus (11):** `GameFlow` rejeita `Pause()` no menu e `Resume()` fora da pausa. Fica fora da contagem principal por ser trivial, mas é ótimo para treinar o hábito.

Os quatro primeiros exemplos completos:

```csharp
// Tests/EditMode/TestHelpers.cs
using Plokumi.Core;

namespace Plokumi.Tests
{
    internal sealed class SequenceGenerator : IPieceGenerator
    {
        private readonly TetrominoType[] _sequence;
        private int _index;

        public SequenceGenerator(params TetrominoType[] sequence) => _sequence = sequence;

        public TetrominoType Next() => _sequence[_index++ % _sequence.Length];
    }

    internal static class TestSessions
    {
        public static GameSession Create(params TetrominoType[] sequence)
            => new GameSession(GameRules.CreateDefault(), new SequenceGenerator(sequence));
    }
}
```

```csharp
// Tests/EditMode/PieceTests.cs
using System.Collections.Generic;
using NUnit.Framework;
using Plokumi.Core;

namespace Plokumi.Tests
{
    public sealed class PieceTests
    {
        [Test]
        public void Rotated_Clockwise_TPieceBumpPointsRight()
        {
            var piece = new Piece(TetrominoType.T, 0, new GridPosition(0, 0));

            Piece rotated = piece.Rotated(RotationDirection.Clockwise);

            var cells = new List<GridPosition>();
            for (int i = 0; i < Piece.CellCount; i++) cells.Add(rotated.GetCell(i));
            Assert.That(cells, Is.EquivalentTo(new[]
            {
                new GridPosition(1, 0), new GridPosition(1, 1), new GridPosition(1, 2), // vertical bar
                new GridPosition(2, 1),                                                  // bump to the right
            }));
        }
    }
}
```

```csharp
// Tests/EditMode/BoardTests.cs
using System.Collections.Generic;
using NUnit.Framework;
using Plokumi.Core;

namespace Plokumi.Tests
{
    public sealed class BoardTests
    {
        [Test]
        public void CanPlace_ReturnsFalse_WhenPieceCrossesLeftWall()
        {
            var board = new Board(10, 20, GameRules.HiddenRows);
            var piece = new Piece(TetrominoType.O, 0, new GridPosition(-1, 5));

            Assert.That(board.CanPlace(piece), Is.False);
        }

        [Test]
        public void RemoveRows_ShiftsRowsAboveDown()
        {
            var board = new Board(4, 4, GameRules.HiddenRows);
            board.Lock(new Piece(TetrominoType.I, 0, new GridPosition(0, -2))); // fills row 0 completely
            board.Lock(new Piece(TetrominoType.O, 0, new GridPosition(0, 1)));  // occupies rows 1-2, columns 0-1

            IReadOnlyList<int> completed = board.FindCompletedRows();
            board.RemoveRows(completed);

            Assert.That(completed, Is.EqualTo(new[] { 0 }));
            Assert.That(board.GetCell(0, 0), Is.EqualTo(TetrominoType.O)); // moved from row 1
            Assert.That(board.GetCell(1, 1), Is.EqualTo(TetrominoType.O)); // moved from row 2
            Assert.That(board.GetCell(0, 2), Is.Null);
        }
    }
}
```

```csharp
// Tests/EditMode/GameSessionTests.cs
using NUnit.Framework;
using Plokumi.Core;

namespace Plokumi.Tests
{
    public sealed class GameSessionTests
    {
        [Test]
        public void TryRotate_KicksPieceAwayFromLeftWall()
        {
            GameSession session = TestSessions.Create(TetrominoType.I, TetrominoType.O);
            session.Start();
            session.TryRotate(RotationDirection.Clockwise); // vertical bar
            while (session.TryMove(-1)) { }                 // push against the left wall

            bool rotated = session.TryRotate(RotationDirection.Clockwise); // would leave the board without a kick

            Assert.That(rotated, Is.True);
            Assert.That(MinColumn(session.CurrentPiece), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void HardDrop_RaisesGameOver_WhenStackReachesTheTop()
        {
            GameSession session = TestSessions.Create(TetrominoType.O);
            bool gameOverRaised = false;
            session.GameOver += () => gameOverRaised = true;
            session.Start();

            for (int i = 0; i < 12 && session.Phase != SessionPhase.GameOver; i++)
            {
                session.HardDrop(); // each O adds 2 rows to the center column
            }

            Assert.That(gameOverRaised, Is.True);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.GameOver));
        }

        [Test]
        public void HardDrop_LocksPieceOnFloor_AndAwardsPointsPerRow()
        {
            GameSession session = TestSessions.Create(TetrominoType.O);
            session.Start();
            int distance = session.CurrentPiece.Origin.Row - session.GetLandingPiece().Origin.Row;

            session.HardDrop();

            Assert.That(session.Board.GetCell(4, 0), Is.EqualTo(TetrominoType.O));
            Assert.That(session.Score.Score, Is.EqualTo(distance * 2)); // default rules: 2 points per row
        }

        private static int MinColumn(Piece piece)
        {
            int min = int.MaxValue;
            for (int i = 0; i < Piece.CellCount; i++) min = System.Math.Min(min, piece.GetCell(i).Column);
            return min;
        }
    }
}
```

```csharp
// Tests/EditMode/ScoreKeeperTests.cs
using NUnit.Framework;
using Plokumi.Core;

namespace Plokumi.Tests
{
    public sealed class ScoreKeeperTests
    {
        [Test]
        public void AddLineClear_MultipliesPointsByLevelAndRaisesLevel()
        {
            var scoring = new ScoringRules(new[] { 0, 100, 300, 500, 800 }, softDropPointsPerCell: 1, hardDropPointsPerCell: 2);
            var keeper = new ScoreKeeper(scoring, linesPerLevel: 2);

            keeper.AddLineClear(2); // level 0: 300 points; 2 lines total -> level 1
            keeper.AddLineClear(1); // level 1: 100 * 2 = 200 points

            Assert.That(keeper.Score, Is.EqualTo(500));
            Assert.That(keeper.Level, Is.EqualTo(1));
        }
    }
}
```

Os testes 3, 9 e 10 seguem o mesmo molde e ficam para você escrever: é treino de verdade.

### 8.3 Como saber se os testes valem alguma coisa

- **Sabotagem controlada.** Troque `row >= 0` por `row > 0` em `IsInside` e rode a suíte. Se nenhum teste falhar, a suíte é decorativa. Faça isso uma vez por regra importante.
- **Nome conta a regra**, no formato `Metodo_Resultado_Condicao`. O Test Runner vira documentação.
- **Um comportamento por teste**, sem lógica condicional dentro do teste.
- **Sem mock de Unity.** Se um teste precisa de `GameObject`, a lógica está no lugar errado.
- **Não teste a view** (`SpriteRenderer` na posição X). O retorno é baixo e a manutenção é cara. Teste o que a view recebe do domínio.

Como extra opcional, para quem quiser ir além: como `Core` não depende de Unity, os mesmos arquivos podem ser compilados por um projeto `dotnet test` e executados no GitHub Actions **sem licença da Unity**. Só vale se sobrar tempo; não é requisito.

---
## 9. Cronograma até 15/02/2027

### 9.1 Premissas (ajuste se forem falsas)

- Hoje é **sábado, 12/12/2026**. Prazo: **segunda, 15/02/2027** = 65 dias (9 semanas e 2 dias).
- Capacidade assumida: **~15 horas por semana** (cerca de 2 h em dias úteis e 2 a 3 h em cada dia de fim de semana), com semanas **mais leves de 21/12 a 03/01** (festas). Total realista: **~125 a 135 horas**. Se sua rotina na UEM for mais apertada, reduza o escopo opcional, **nunca a data**.
- Carnaval em 2027 cai em 8 e 9 de fevereiro (confirme no seu calendário). A semana final já conta com isso.
- **Meta interna de publicação: sexta, 12/02.** Os dias 13 a 15 são **reserva intocável** para imprevistos. Se tudo estiver no prazo, eles viram descanso e divulgação.

### 9.2 Visão geral

| Etapa | Período | Horas | Marco ao final |
|---|---|---|---|
| 1. Planejamento e arquitetura | 12/12 a 20/12 | ~15 h | **M0:** repositório público, `Core` compilando, 2 testes verdes |
| 2. Lógica central | 21/12 a 27/12 | ~12 h | **M1:** `Core` completo, 10 testes verdes (tag `v0.1.0`) |
| 3. Integração com a Unity | 28/12 a 03/01 | ~12 h | **M2:** *greybox* jogável + primeiro build WebGL de teste (tag `v0.2.0`) |
| 4. Interface e identidade visual | 04/01 a 17/01 | ~28 h | **M3:** arte v1 dentro do jogo, menus e HUD funcionais |
| 5. Áudio e trilha | 11/01 a 24/01 (em paralelo à parte final da etapa 4) | ~22 h | **M4 (feature freeze, 24/01):** tudo que é obrigatório e polimento aprovado está dentro (tag `v0.5.0`) |
| 6. Testes e refatoração | 25/01 a 31/01 | ~14 h | **M5:** checklist de qualidade 100%, medições de profiling iniciadas |
| 7. Polimento e otimização | 01/02 a 07/02 | ~14 h | **M6:** *release candidate* na itch.io (rascunho privado) com 3 pessoas testando |
| 8. Documentação e publicação | 08/02 a 12/02 | ~12 h | **M7:** README, GIF, itch.io público, post no LinkedIn (tag `v1.0.0`) |
| Reserva | 13/02 a 15/02 | 0 a 6 h | Só correções críticas e divulgação |

Sobreposição da etapa 4 com a 5: de 11 a 17/01 você alterna dias de arte com dias de SFX. Não é paralelismo de verdade, é **revezar** para evitar fadiga e desbloquear o que depende de som (efeitos de linha eliminada).

### 9.3 Pontos de decisão e "chaves de corte"

| Data | Se isto ainda não aconteceu... | ...então corte |
|---|---|---|
| 27/12 | `Core` completo | *Lock delay*, *hold* e DAS ficam fora definitivamente |
| 06/01 | Jogo jogável com quadrados simples (*greybox*) | Peça-fantasma vira opcional; arte de menu reduzida a texto |
| 17/01 | Arte v1 em jogo e HUD completo | Animação de linha vira só *flash* + estilhaços; sem transição de tiles |
| 24/01 | Loop final da trilha (Foundation) exportado da DAW e integrado | Momentum e Intensity ficam para depois da publicação; SFX mantidos |
| 31/01 | 10 testes verdes e checklist limpo | Cancela qualquer polimento novo, só corrige |
| 07/02 | Build WebGL estável no itch (rascunho) | Cancela qualquer feature; só bugs críticos |

### 9.4 Detalhamento por etapa

#### Etapa 1: Planejamento e arquitetura (12/12 a 20/12)

- **Objetivo:** ter o repositório e a espinha dorsal prontos antes de escrever regra de jogo.
- **Funcionalidades:** nenhuma de jogo. Apenas infraestrutura e os tipos básicos (`GridPosition`, `TetrominoType`, `TetrominoShapes`, `Piece`).
- **Conceitos a estudar:** `.asmdef` e `noEngineReferences`; `readonly struct`; Conventional Commits; `.editorconfig`; leitura rápida da seção 3 deste guia.
- **Entregáveis:**
  1. Repositório GitHub com `.gitignore`, `.gitattributes`, `.editorconfig`, `README.md` esqueleto e licença.
  2. Projeto Unity (2022.3 LTS ou Unity 6 LTS, a versão que você já domina) com os `.asmdef` descritos na seção 4.
  3. `TetrominoShapes` e `Piece` com testes de rotação.
  4. Issues no GitHub, uma por marco (M0 a M7).
  5. Repositório **BGM-Plokumi** criado a partir do esqueleto (`BGM-Plokumi-starter.zip`), **independente** do jogo (sem submódulo).
- **Concluída quando:** `git clone` + abrir na Unity compila sem erro, o Test Runner mostra testes verdes e adicionar `using UnityEngine;` em `Core` **quebra a compilação** (teste isso de propósito uma vez).

#### Etapa 2: Lógica central (21/12 a 27/12)

- **Objetivo:** o jogo completo existindo como C# puro, provado por testes.
- **Funcionalidades:** `Board`, `SevenBagGenerator`, `GameRules`, `GravityRules`, `ScoringRules`, `ScoreKeeper`, `GameSession` (movimento, rotação com kick, soft/hard drop, travamento, eliminação com atraso, Game Over), `GameFlow`, `HighScoreTracker`.
- **Conceitos a estudar:** ciclo de teste curto (escreva o teste, veja falhar, faça passar); eventos `Action`; imutabilidade; embaralhamento Fisher-Yates; **ler** sobre SRS (apenas para saber o que está sendo simplificado).
- **Entregáveis:** os 10 testes da seção 8; tag `v0.1.0`; `docs/architecture.md` com a tabela de eventos.
- **Concluída quando:** um teste consegue simular uma partida inteira até o Game Over **sem Unity**; nenhuma classe de `Core` passa de ~250 linhas; sabotagem controlada em 3 regras faz testes falharem.

#### Etapa 3: Integração com a Unity (28/12 a 03/01)

- **Objetivo:** ver e jogar o domínio com gráficos mínimos, e descobrir cedo os problemas de WebGL.
- **Funcionalidades:** cena `Main`, `GameplayController`, `BoardSpace`, `BoardView`, `ActivePieceView` (com fantasma), `NextPieceView`, `HudView` (texto simples), `PlayerInputReader` com New Input System, `GameFlow` ligado a painéis básicos (menu, pausa, game over). Quadrados coloridos de uma cor por peça servem (arte vem depois).
- **Conceitos a estudar:** Input Actions e *callbacks*; ciclo `OnEnable`/`OnDisable` para assinar e cancelar eventos; Pixel Perfect Camera (URP 2D); composição manual de dependências.
- **Entregáveis:** jogo jogável em *greybox*; primeiro **build WebGL enviado como rascunho privado na itch.io** (para descobrir cedo problemas de compressão, áudio e teclas); tag `v0.2.0`.
- **Concluída quando:** você consegue jogar 5 minutos, reiniciar e pausar sem bug de estado; nenhum `static` mutável no projeto (busque por `static` no repositório); o build WebGL abre e responde ao teclado no navegador.

#### Etapa 4: Interface e identidade visual (04/01 a 17/01)

- **Objetivo:** dar ao jogo a identidade do PDF de direção criativa com o mínimo de assets.
- **Funcionalidades:** tile 16×16 base e 7 motivos (ver PDF), `PieceTheme`, fundo do tabuleiro, HUD com fonte pixel, menu inicial, tela de pausa e de Game Over, efeito de linha eliminada (flash, rachadura dourada, estilhaços), *squash* ao travar, *shake* pequeno no hard drop e ao eliminar 4 linhas de uma vez. Transição de tiles **somente** se o marco de 17/01 estiver em dia.
- **Conceitos a estudar:** importação de sprites (Point, sem compressão, 16 PPU); tags e exportação do Aseprite; TextMeshPro com fonte pixel (filtro Point); `ParticleSystem`; interpolação simples por corrotina.
- **Entregáveis:** `Assets/_Project/Art/Source/*.aseprite`, sprites exportados, prefab de tile, cena visualmente coerente, capturas de tela para o README.
- **Concluída quando:** uma pessoa que nunca viu o jogo identifica as 7 peças pela cor **e** pelo motivo (teste com alguém, ou com você em escala de cinza); nenhum efeito visual altera o estado do jogo (desligue o `EffectsPlayer` e a partida continua correta).

#### Etapa 5: Áudio e trilha sonora (11/01 a 24/01)

- **Objetivo:** identidade sonora implementada, com *Kumiplok - Main Theme (from Plokumi)* tocando durante as partidas e, se as camadas já existirem, reagindo à dificuldade.
- **Funcionalidades:** SFX da seção de som do PDF (movimento, rotação, travamento, hard drop, 1 a 4 linhas, level up, game over, menu), `AudioCueSet`, `GameAudioPlayer`, `AudioMixer` (grupos Music/SFX e *snapshots* Normal/Paused/GameOver), `MusicLayerController` preparado para as camadas Foundation, Momentum e Intensity (funcionando com uma só), sliders de volume.
- **Conceitos a estudar:** `AudioMixer` (grupos, snapshots, parâmetros expostos); `AudioSource.PlayScheduled` para camadas alinhadas; compressão OGG; desbloqueio de áudio em navegadores (primeiro clique).
- **Entregáveis:** pasta `Audio/` organizada; **nível mínimo:** um loop final (Foundation) exportado da DAW em `.ogg`, sem silêncio no início e com loop sem estalo; **nível desejável:** acrescentar Momentum e Intensity com mesmo BPM, duração e pontos de loop; ao menos 12 SFX; nota no README com a origem da música (repositório BGM-Plokumi, por texto, sem submódulo). **Os MP3 de demonstração do MuseScore não entram no jogo.**
- **Concluída quando:** o loop toca sem estalo na emenda; se as camadas existirem, a música muda de camada ao subir de nível sem interrupções; pausar abafa a música em vez de cortá-la; e o jogo continua jogável no WebGL.
- **Feature freeze em 24/01:** depois dessa data **nada de feature nova**.

#### Etapa 6: Testes e refatoração (25/01 a 31/01)

- **Objetivo:** auditar o próprio código com a lente da auditoria do Manna.
- **Funcionalidades:** nenhuma. Completar testes pendentes, extrair classes que cresceram, remover código morto.
- **Conceitos a estudar:** *code smells* (God Class, *feature envy*, *shotgun surgery*); refatoração segura com testes verdes; checklist de revisão (seção 10).
- **Entregáveis:** checklist da seção 10 preenchida e anexada a `docs/`; `docs/architecture.md` final; 10 testes verdes + opcionais.
- **Concluída quando:** busca por `static` (exceto `readonly`), `Find`, `GetComponent` em `Update` e strings literais de animação/cena não retorna nada indevido; revisão de ponta a ponta: outra pessoa (ou você 48 h depois) consegue explicar o fluxo de um hard drop lendo só o código.

#### Etapa 7: Polimento e otimização (01/02 a 07/02)

- **Objetivo:** fazer o jogo "parecer bom" e medir desempenho com dados.
- **Funcionalidades:** ajuste de DAS/ARR e curva de gravidade; *lock delay* se couber; balanço de volumes; correção de bugs encontrados por testers.
- **Conceitos a estudar:** Unity Profiler (CPU, Memory, GC Alloc); *WebGL build size*; Chrome DevTools para frame time.
- **Entregáveis:** **mini-estudo de profiling** com 3 medições registradas no README: (1) alocação de GC por frame em partida normal, (2) frame time no WebGL, (3) tamanho do build e tempo de carregamento. Se uma otimização for feita, registre antes e depois. Se nada precisar ser otimizado, diga isso com os números.
- **Concluída quando:** 3 pessoas jogaram o *release candidate* e os bugs críticos dessas sessões estão fechados.

#### Etapa 8: Documentação e publicação (08/02 a 12/02)

- **Objetivo:** transformar o jogo em portfólio.
- **Funcionalidades:** nenhuma.
- **Conceitos a estudar:** configuração de página da itch.io; gravação de GIF; estrutura de README técnico (seção 11).
- **Entregáveis:** README final em inglês com GIF, capturas e link jogável; `docs/post-mortem.md`; página pública na itch.io; release `v1.0.0` no GitHub; post no LinkedIn; verificação de marca feita.
- **Concluída quando:** um desconhecido clica no link do README, joga no navegador em menos de 30 segundos e entende a arquitetura em 5 minutos de leitura.

### 9.5 Rotina semanal sugerida

| Dia | Foco |
|---|---|
| Segunda a quinta | Sessões de 1,5 a 2 h: uma tarefa pequena, com commit |
| Sexta | Revisão curta do que foi feito, atualizar issues |
| Sábado | Sessão longa (3 a 4 h) para a tarefa mais difícil da semana |
| Domingo | Playtest de 20 min, anotar bugs; planejar a semana seguinte |

---

## 10. Checklist de qualidade

Use antes de cada *merge* para a `main` e de novo na etapa 6. Cada item nasce de um vício da auditoria.

### Vício 1: estado global
- [ ] Nenhum `static` mutável guardando estado de jogo (busca por `static` mostra só `readonly`, `const` ou métodos puros).
- [ ] Nenhum Singleton com `Instance`.
- [ ] Reiniciar a partida cria **nova** `GameSession`; nada sobrevive por acidente.
- [ ] `GameConfig` nunca é escrito em runtime.

### Vício 2: God Classes
- [ ] Cada classe se descreve em uma frase sem "e".
- [ ] Nenhuma classe de `Core` passa de ~250 linhas; nenhum método passa de ~40.
- [ ] `GameplayController` só cria e liga; não contém regra de jogo.
- [ ] `Core` compila sem `UnityEngine` (`noEngineReferences` ligado).

### Vício 3: polling
- [ ] O único `Update` de gameplay é o que chama `Tick`.
- [ ] Nenhuma view lê estado do domínio em `Update` ou `LateUpdate`.
- [ ] Todo `+=` de evento tem `-=` correspondente.
- [ ] Eventos carregam dados imutáveis.

### Vício 4: hardcode e magic strings
- [ ] Valores de balanceamento estão em `GameConfig`, não no código.
- [ ] Invariantes de domínio são constantes nomeadas (`GameRules.HiddenRows`).
- [ ] Nenhum `CompareTag`, `Find("...")` ou nome de cena em string.
- [ ] Parâmetros de `Animator` usam `Animator.StringToHash` em constante.
- [ ] Sons identificados por `enum AudioCue`.

### Vício 5: duplicação
- [ ] Existe **um** método de colisão (`Board.CanPlace`) e todo mundo o usa.
- [ ] Formas e rotações são dados, não código por peça.
- [ ] Conversão grade para mundo está só em `BoardSpace`.
- [ ] Nenhum bloco de 5+ linhas copiado e colado entre classes.

### Vício 6: nomenclatura e higiene
- [ ] Tipos, métodos, propriedades e constantes em `PascalCase`; campos privados `_camelCase`; locais e parâmetros `camelCase`.
- [ ] Código, comentários, pastas, arquivos e commits em inglês.
- [ ] Sem espaços nem acentos em nomes de pastas e arquivos.
- [ ] Sem scripts vazios, rascunhos ou código comentado.
- [ ] Um arquivo por tipo público, nome igual ao do tipo.
- [ ] `.editorconfig` sem avisos.

### Testes e processo
- [ ] Testes rodam sem cena e passam.
- [ ] Sabotagem controlada: quebrar uma regra importante faz pelo menos um teste falhar.
- [ ] Commits no formato Conventional Commits, cada um com uma mudança coerente.
- [ ] Nenhum arquivo da pasta `Library/` ou binário grande no histórico.

### Antes de publicar
- [ ] Build WebGL testado no navegador de outra pessoa.
- [ ] README com GIF, controles, link jogável e seção de arquitetura.
- [ ] `docs/licenses.md` com créditos de fontes, plugins e sons de terceiros (se houver).
- [ ] Verificação de marca registrada no `docs/`.

---

## 11. Preparação do GitHub e do portfólio

### 11.1 Repositório

Estrutura na raiz já está na seção 4. Princípios:

- **Nome do repositório:** `plokumi` (ou `plokumi-unity`), minúsculo, sem espaços. O repositório de música, **BGM-Plokumi**, é separado e independente (seção 12).
- **Descrição curta:** "Original falling-block puzzle built in Unity/C# with a testable, Unity-independent game core."
- **Tópicos (topics):** `unity`, `csharp`, `game-development`, `puzzle-game`, `webgl`, `clean-architecture`, `nunit`. Evite usar a marca "tetris" como tópico ou título (veja 11.6).
- Fixe (pin) o repositório no seu perfil.

#### `.gitignore` (base: modelo oficial "Unity" do GitHub, escolhido ao criar o repo)

Garanta que estas linhas estejam presentes:

```gitignore
# Unity generated
/[Ll]ibrary/
/[Tt]emp/
/[Oo]bj/
/[Bb]uild/
/[Bb]uilds/
/[Ll]ogs/
/[Uu]ser[Ss]ettings/
/[Mm]emoryCaptures/
/[Rr]ecordings/

# IDE
.vs/
.idea/
*.csproj
*.sln
*.suo
*.user
*.pidb
.vscode/

# OS
.DS_Store
Thumbs.db

# Packages and misc
*.unitypackage
sysinfo.txt
*.apk
*.aab
```

**Nunca** ignore os arquivos `.meta`. Em *Edit > Project Settings > Editor*: `Version Control Mode = Visible Meta Files` e `Asset Serialization = Force Text`.

#### `.gitattributes`

```gitattributes
* text=auto
*.cs      text diff=csharp eol=lf
*.md      text
*.json    text
*.asmdef  text
*.unity   text eol=lf merge=unityyamlmerge
*.prefab  text eol=lf merge=unityyamlmerge
*.asset   text eol=lf merge=unityyamlmerge
*.meta    text eol=lf merge=unityyamlmerge

*.png       binary
*.aseprite  binary
*.ogg       binary
*.wav       binary
*.pdf       binary
```

Como você é desenvolvedor solo, conflitos de cena serão raros. O `merge=unityyamlmerge` só funciona após configurar o driver localmente; é opcional e vale como estudo.

#### `.editorconfig` (trecho que transforma a convenção em aviso do compilador/IDE)

```ini
root = true

[*.cs]
indent_style = space
indent_size = 4
insert_final_newline = true
charset = utf-8

# Private fields: _camelCase
dotnet_naming_symbols.private_fields.applicable_kinds = field
dotnet_naming_symbols.private_fields.applicable_accessibilities = private
dotnet_naming_style.underscore_camel.required_prefix = _
dotnet_naming_style.underscore_camel.capitalization = camel_case
dotnet_naming_rule.private_fields_underscore.symbols = private_fields
dotnet_naming_rule.private_fields_underscore.style = underscore_camel
dotnet_naming_rule.private_fields_underscore.severity = warning

# Constants and public members: PascalCase
dotnet_naming_symbols.constants.applicable_kinds = field
dotnet_naming_symbols.constants.required_modifiers = const
dotnet_naming_style.pascal.capitalization = pascal_case
dotnet_naming_rule.constants_pascal.symbols = constants
dotnet_naming_rule.constants_pascal.style = pascal
dotnet_naming_rule.constants_pascal.severity = warning
```

(Se o Rider ou o Visual Studio acusarem conflito com `static readonly`, ajuste o `applicable_kinds`. O importante é a regra existir e avisar.)

### 11.2 Git LFS e binários

- **Padrão recomendado: não usar LFS.** Sprites 16×16, `.aseprite` e `.ogg` de poucos MB cabem no Git comum, e o limite de banda gratuito do LFS pode quebrar `git clone` para quem visita seu repositório.
- Use LFS **somente** se algum arquivo passar de ~5 MB (por exemplo `.wav` de master): `git lfs install` e `git lfs track "*.wav"` antes do primeiro commit do arquivo.
- **Não versionar:** projeto da DAW, samples comprados, builds WebGL e `.psd` grandes. Guarde em nuvem pessoal e referencie no `docs/licenses.md` o que for necessário.
- Builds vão para **GitHub Releases** (zip) e para a itch.io, não para a `main`.

### 11.3 Estratégia de commits e branches

Formato *Conventional Commits*, em inglês, modo imperativo:

```text
feat(core): add Board with single CanPlace collision check
test(core): cover wall kick against the left wall
refactor(core): extract ScoringRules from ScoreKeeper
fix(presentation): unsubscribe BoardView on destroy
art: add 16x16 tile sprites and palette
audio: add marimba and pad stems
docs: add event table to architecture.md
chore: configure .editorconfig naming rules
ci: add GitHub Actions build check
```

No BGM-Plokumi: `chore: initialize music production structure`, `feat: add initial Kumiplok main theme composition`, `ci: automate MuseScore preview exports`.

- `main` sempre compila e passa nos testes.
- Branches curtas (até 2 dias): `feature/core-board`, `feature/hud-view`, `fix/ghost-offset`. Abra **Pull Request para si mesmo** e faça merge com a checklist da seção 10 aberta. Parece formalidade, mas deixa o histórico legível para um recrutador.
- Tags: `v0.1.0` (core), `v0.2.0` (greybox), `v0.5.0` (feature freeze), `v1.0.0` (publicação).
- Commits pequenos e frequentes. Evite "fix", "update", "wip".

### 11.4 Estrutura do `README.md` (em inglês)

```markdown
# Plokumi

> Fit the pieces. Feel the heat.

[▶ Play in your browser](https://<user>.itch.io/plokumi) · [Architecture notes](docs/architecture.md) · [Post-mortem](docs/post-mortem.md)

![Gameplay](docs/media/gameplay.gif)

## What is it?
One paragraph: an original falling-block puzzle built in Unity/C#, ceramic-mosaic art direction,
adaptive layered soundtrack, and a game core that runs and is tested without Unity.

## Features
- 7 tetrominoes with a 7-bag randomizer, wall kicks, ghost piece, hard/soft drop
- Level-based gravity curve configured through ScriptableObjects
- Original soundtrack (adaptive layers if finished in time)
- WebGL build playable on itch.io

## Controls
| Action | Key |
|---|---|
| Move | Left / Right (A / D) |
| Rotate | Up or X (clockwise), Z (counter-clockwise) |
| Soft drop | Down (S) |
| Hard drop | Space |
| Pause | Esc or P |

## Screenshots
(3 images: gameplay, line clear moment, menu)

## Tech stack
Unity <version> · C# · New Input System · URP 2D · NUnit / Unity Test Runner · Aseprite · WebGL

## Architecture highlights
- **Unity-free core.** `Plokumi.Core` has `noEngineReferences`; the compiler enforces it.
- **Events instead of polling.** The only gameplay `Update` advances time; views react to events.
- **Immutable value types.** `Piece` and `GridPosition` are `readonly struct`s.
- **Single source of truth for collisions.** `Board.CanPlace`.
- **Config vs state.** `GameConfig` (ScriptableObject) -> immutable `GameRules`; match state lives in `GameSession`.
- Diagram + link to the event table in `docs/architecture.md`.

## Automated tests
10 Edit Mode tests (rotation, collisions, line removal, scoring, game over, difficulty curve).
Run: Unity > Window > General > Test Runner > EditMode > Run All.

## Run the project
1. Install Unity <version>.
2. Clone the repo, open it in Unity Hub, open `Assets/_Project/Scenes/main.unity`.
3. Press Play.

## Performance notes
Three measurements (GC alloc per frame, WebGL frame time, build size) with numbers.

## What I learned
Honest, specific, short: what I got wrong first, what I would do differently.

## Credits and licenses
See docs/licenses.md. Code under MIT. Art and music: <your choice>.
Music is composed and versioned in the separate BGM-Plokumi repository (no Git dependency between the two).
This is an independent project, not affiliated with any commercial falling-block franchise.
```

### 11.5 Publicação WebGL na itch.io

- Faça o **primeiro build de teste na etapa 3**, não na etapa 8. Problemas típicos: compressão, áudio bloqueado até o primeiro clique, teclas de seta rolando a página.
- Em *Player Settings > Publishing Settings*, comece com **Compression Format = Disabled** ou **Gzip com Decompression Fallback**. Teste no rascunho da itch.io antes de otimizar.
- No upload: zip com `index.html` na raiz; marque "This file will be played in the browser"; defina tamanho de viewport adequado ao 16:9 (por exemplo 960×540) e habilite botão de tela cheia.
- Inclua uma tela inicial com "Click to play" ou botão Start: isso também **desbloqueia o áudio** do navegador.
- Meta de tamanho: abaixo de ~20 MB. O jogo tem poucos assets, então é viável.
- Teste em Chrome e Firefox, e em um computador que não é o seu.
- Na página: GIF de capa, 3 a 5 capturas, descrição curta, controles, link do GitHub.

### 11.6 Nome e marca (sem análise jurídica definitiva)

Antes de publicar, **verifique**, e registre o resultado em `docs/`:

1. Busca do nome na itch.io, Steam, Google Play e App Store.
2. Busca na base de marcas do **INPI** (Brasil) e, se tiver ambição internacional, USPTO e EUIPO, na classe de jogos eletrônicos.
3. Disponibilidade de domínio e de *handle* no GitHub/itch.io.
4. Se houver conflito: o nome oficial já está definido, então o objetivo da verificação é **conhecer o risco**, não escolher outro nome. Se necessário, use um subtítulo descritivo no título público (ex.: "Plokumi: Block Puzzle") e registre a decisão em `docs/`.

Para reduzir risco com a franquia original: não use o nome nem o logotipo; evite o esquema clássico de uma cor por peça (a paleta do PDF já embaralha isso); não use as músicas ou efeitos conhecidos; evite descrever o jogo como "clone de Tetris" no título, na descrição e nos *tags*. As regras de um jogo geralmente não são protegidas do mesmo modo que a aparência e a marca, mas **isso varia por país e por caso, e eu não sou advogado**: se pretende monetizar, consulte um profissional.

### 11.7 Como apresentar no LinkedIn (sem exagerar)

Estrutura do post (em português, ajuste números reais):

> Terminei um projeto que eu queria muito fazer: o **Plokumi**, um puzzle de blocos autoral feito em Unity/C#, jogável no navegador.
>
> O objetivo não era só "fazer um jogo". Depois de auditar o código do meu projeto anterior (o Manna, da minha Iniciação Científica), identifiquei vícios que eu queria corrigir. Então usei este projeto como laboratório.
>
> O que eu pratiquei de forma concreta:
> • Núcleo do jogo em C# puro, sem dependência da Unity, testado com NUnit ([N] testes)
> • Eventos no lugar de polling em `Update`
> • ScriptableObjects só para configuração, nunca para estado de partida
> • Nenhum `static` mutável de estado de jogo
> • Trilha sonora autoral, composta por mim em um repositório separado (com camadas adaptativas, se chegarem a tempo)
>
> O que ainda é limitação: a rotação usa um wall kick simplificado (não o sistema completo da indústria) e não tem controles de toque.
>
> Joguem aqui: [link itch.io]
> Código e notas de arquitetura: [link GitHub]
>
> Se você trabalha com Unity e tiver feedback sobre a arquitetura, vou adorar ler.

**Boas práticas:**

- Abra com o resultado e o link, não com a história.
- Use **GIF ou vídeo curto** (10 a 20 s) no próprio post. Link no primeiro comentário se preferir alcance maior.
- Cite uma **limitação** real. Isso passa mais credibilidade do que uma lista só de pontos fortes.
- Evite "arquitetura de nível sênior", "padrão da indústria" e superlativos. Descreva o que **fez** e o que **aprendeu**.
- Adicione o projeto em **Projetos** e em **Destaques** no perfil, com a mesma imagem de capa.
- Prepare em 3 frases a resposta para "por que Tetris?": domínio conhecido, foco em engenharia, e o diferencial autoral (arte, trilha e identidade).

---

## 12. Repositório BGM-Plokumi e fluxo de música

Esta seção cobre o que mudou na revisão de 12/12/2026: a música agora tem **repositório próprio**, uma composição em andamento e uma automação de demos. Tudo o que se aplica ao jogo continua valendo nas seções 1 a 11.

### 12.1 Dois repositórios independentes

| | **Plokumi** | **BGM-Plokumi** |
|---|---|---|
| O que guarda | Projeto Unity, scripts C#, sistemas, interface, testes, documentação do jogo, builds e materiais de publicação | Partituras MuseScore (`.mscx`), scripts Python, MIDI intermediários, demos MP3 e documentação do processo musical |
| Quem consome | Jogadores, recrutadores | Quem quer ouvir ou entender a produção musical |
| Histórico | Evolui por funcionalidades | Evolui por composições |

**Regra: sem Git Submodules e sem qualquer dependência Git entre os dois.** O motivo é simples: um clone do jogo não deve exigir (nem arrastar) o histórico, as ferramentas e os arquivos de produção musical.

**Como o áudio chega ao jogo, sem submódulo:**

1. O áudio **final** é produzido na DAW e exportado em `.ogg` (nunca o MP3 de demonstração).
2. Você **copia** o arquivo para `Assets/_Project/Audio/Music/` no repositório do jogo, em um commit próprio, por exemplo `feat(audio): add kumiplok main theme loop`.
3. Em `docs/licenses.md` do jogo, registre a origem em **texto**: "Composed by <você>. Source scores: BGM-Plokumi, commit `<hash>`". É uma referência de leitura, não uma dependência.

O custo é um passo manual; o ganho é independência total. Para a escala deste projeto (poucos arquivos de áudio), vale a troca.

> **Os MP3 do MuseScore nunca entram no Unity.** Eles usam os instrumentos nativos do programa, servem só como referência de composição e demonstração pública.

### 12.2 Estrutura do BGM-Plokumi

```text
BGM-Plokumi/
├── .github/
│   └── workflows/
│       └── render-musescore-previews.yml
├── tools/
│   └── audio/
│       ├── render_musescore_previews.py
│       └── README.md
├── music/
│   ├── sources/
│   │   ├── arrangements/
│   │   │   └── kumiplok/
│   │   │       └── kumiplok-main-theme.mscx
│   │   └── midi/                       (sugestão minha: MIDI intermediários por peça)
│   │       └── kumiplok/
│   └── exports/
│       └── musescore-previews/
│           └── kumiplok/
│               └── kumiplok-main-theme.mp3
├── docs/
│   └── production-notes.md             (BPM, compasso, tonalidade, compassos totais, pontos de loop)
├── .gitignore
├── .gitattributes
└── README.md
```

A estrutura segue a do briefing. Acrescentei `docs/` (a documentação do processo que você pediu) e `music/sources/midi/` (você mencionou MIDI intermediários, mas eles não aparecem na árvore). Ignore se preferir outro lugar.

Um esqueleto pronto (script, workflow, READMEs, `.gitignore`, `.gitattributes`) acompanha este guia em **`BGM-Plokumi-starter.zip`**.

### 12.3 Automação das demos

**Fluxo:**

1. Você cria ou altera uma partitura `.mscx` no MuseScore (salve no formato `.mscx`, não `.mscz`).
2. O script Python localiza as partituras em `music/sources/arrangements/`.
3. Python chama o executável do MuseScore pela linha de comando.
4. O MuseScore renderiza com o perfil de som padrão (MuseScore Basic).
5. O MP3 é gravado em `music/exports/musescore-previews/`, espelhando a subpasta e o nome.
6. O GitHub Actions faz isso sozinho quando uma partitura muda na `main`.
7. O workflow registra os MP3 gerados em um commit.

**Responsabilidades (e só estas):**

| Peça | Faz | Não faz |
|---|---|---|
| Python | Localiza partituras, valida nomes, controla a exportação, devolve código de saída | Não toca em áudio, não mixa, não "melhora" nada |
| MuseScore CLI | Renderiza com instrumentos nativos | Não é a produção final |
| GitHub Actions | Roda tudo em Linux e faz o commit | Não decide nada musical |
| Git | Versiona partituras, scripts e demos | Não liga este repo ao do jogo |

**Versão fixada.** O workflow baixa o **MuseScore Studio 4.7.8** (AppImage x86_64) e **confere o SHA-256** antes de usar. Para atualizar, troque versão, nome do arquivo e checksum juntos. Se você abrir e salvar partituras localmente com uma versão **mais nova** que a fixada, o CI pode não conseguir abri-las: atualize o pin junto.

**Status de validação (o que foi realmente testado):**

| Item | Status |
|---|---|
| Script: renderizar, pular o que está atualizado, recusar nome fora de `kebab-case`, falhar com partitura corrompida, `--files-from` | **Testado** com o MuseScore 4.7.8 real, em Linux sem tela (`xvfb-run` + `QT_QPA_PLATFORM=offscreen`) |
| Checksum do AppImage | **Conferido** com o publicado na página da release |
| Sintaxe do workflow | **Validada** (YAML e `actionlint`, sem avisos) |
| Seleção das partituras alteradas (`git diff` com glob) | **Testada** em repositório de teste |
| Execução completa no runner do GitHub | **Ainda não validada.** Só dá para confirmar no GitHub |

**Como validar o workflow (faça uma vez, antes de confiar nele):**

1. Em *Settings > Actions > General > Workflow permissions*, marque **Read and write permissions** (o workflow faz commit). Se a `main` tiver proteção de branch, o *push* do bot pode ser bloqueado.
2. Faça commit de uma partitura real em `music/sources/arrangements/kumiplok/kumiplok-main-theme.mscx`.
3. Rode manualmente em *Actions > Render MuseScore previews > Run workflow*.
4. Confira: o job fica verde, aparece um commit `chore: update MuseScore preview exports [skip ci]` e o MP3 toca.
5. Se falhar por biblioteca ausente, o log mostra qual; acrescente o pacote no passo "Install system packages".
6. Só então considere a automação funcional e registre isso no README de `tools/audio/`.

**Cuidados conhecidos:**

- **Muse Sounds x MuseScore Basic.** Se você usa Muse Sounds localmente, o render local soará diferente do CI (que só tem o Basic). Para demos consistentes, mantenha a partitura no perfil Basic.
- **Sem loop infinito.** O workflow só dispara por mudanças nas partituras, no script ou no próprio workflow, não nos MP3, e o commit do bot leva `[skip ci]`.
- **Data de arquivo não conta no CI.** Cada checkout recria os arquivos, então o CI usa `--force` com a lista de partituras alteradas.
- **O MP3 é demo.** Não mexa na qualidade pensando em "melhorar o som": o som final vem da DAW.

### 12.4 Direção musical atualizada: Kumiplok - Main Theme (from Plokumi)

Como a composição já existe (cerca de 1 min 16 s), as decisões abaixo **partem dela** em vez de impor andamento ou tonalidade. Preencha `docs/production-notes.md` com BPM, compasso, tonalidade e número de compassos: tudo o que vem depois depende desses dados.

**A melodia como centro.**

- Identifique o **motivo** (a frase de 1 a 2 compassos que alguém cantarola depois de ouvir uma vez). Todo desenvolvimento deve ser reconhecível como variação dele.
- Desenvolver não é acrescentar: varie registro, ritmo e harmonia por baixo, e **deixe espaço** (pausas) para o motivo respirar.
- Teste simples: toque a música para uma pessoa, peça que cantarole um trecho dois minutos depois. Se ela cantar o motivo, a melodia está funcionando.
- Recomendação (decisão sua): faça a **Foundation carregar a melodia principal**, em orquestração simples. Como a Foundation precisa funcionar sozinha, a música continua reconhecível mesmo sem as outras camadas.

**Pensada para sessões longas.** Uma partida dura alguns minutos, então a faixa de ~76 s repete **muitas vezes**. O que ajuda: dinâmica moderada, registro médio sem agudos cortantes, harmonia que caminha em vez de ficar parada e, depois, a variação por camadas (a trilha "muda" sem trocar de música).

**Camadas planejadas (meta de produção, não requisito da v1):**

| Camada | Papel | Sugestão de conteúdo | Entra quando (sugestão) |
|---|---|---|---|
| **Foundation** | Base que funciona sozinha | Harmonia, baixo, melodia principal, percussão mínima | Desde o início da partida |
| **Momentum** | Movimento e elementos melódicos | Ostinatos ou arpejos, contramelodia, percussão mais ativa | A partir do nível 3 |
| **Intensity** | Mais energia em estágios avançados | Dobras de oitava, ritmo mais denso, timbres mais brilhantes | A partir do nível 7 |

As faixas de nível são pontos de partida para testar, não regra. Pausa: abafar a música (filtro passa-baixa ou queda de volume) em vez de cortar.

**Compatibilidade entre camadas (regra de ouro):** mesmo BPM, mesma duração em compassos inteiros, mesmo ponto de início e mesmo ponto de loop. Exportar todas a partir do **mesmo ponto zero**, com o mesmo comprimento.

**Conta do loop.** Um loop só emenda sem estalo se tiver número **inteiro de compassos**:

```text
compassos = duração em segundos x BPM / (60 x batidas por compasso)
Exemplo em 4/4 com 76 s: compassos = 76 x BPM / 240
  a 100 BPM  -> 31,67 compassos (não fecha)
  a 101 BPM  -> 31,98 compassos (quase; ajuste a duração para 32 compassos)
```

Se os 1:16 incluem introdução e final, o loop real é o trecho **central**, de compasso inteiro a compasso inteiro. Na exportação, deixe a cauda de reverb "dobrar" sobre o início (a maioria das DAWs tem opção de exportar com cauda ou de renderizar um compasso extra para sobrepor).

**Arquivos finais sugeridos (kebab-case, na pasta de áudio do jogo):**

```text
kumiplok-main-theme-foundation.ogg
kumiplok-main-theme-momentum.ogg
kumiplok-main-theme-intensity.ogg
```

**Uso no Unity:** as três faixas tocam juntas com `AudioSource.PlayScheduled` no mesmo `dspTime`; o `MusicLayerController` só muda o **volume** de cada uma (com `MoveTowards`, 1 a 2 s de transição). Se só houver a Foundation na data do feature freeze, o jogo publica com ela, e as outras entram depois sem mudar a arquitetura.

**Checklist de exportação da DAW:** taxa 44,1 kHz; master em WAV fora do Git (ou LFS, se precisar versionar); entrega em OGG Vorbis; loudness de música em torno de -16 LUFS integrado como ponto de partida e pico verdadeiro abaixo de -1 dBTP; ouvir o loop emendado por 10 minutos, sem ler o celular, para ver se cansa.

### 12.5 Convenções valem nos dois repositórios

- Commits, branches, arquivos e documentação em inglês, com Conventional Commits (`feat`, `fix`, `refactor`, `test`, `docs`, `chore`, `ci`).
- Exemplos do BGM-Plokumi: `chore: initialize music production structure`, `feat: add initial Kumiplok main theme composition`, `ci: automate MuseScore preview exports`.
- Arquivos em `kebab-case`, **sem espaços, acentos ou parênteses**: `kumiplok-main-theme.mscx`. O script de render **recusa** nomes fora do padrão, então o erro aparece na hora.

---

## Fechamento: a frase que você quer poder dizer

> "Este projeto demonstra como eu penso, organizo e desenvolvo software para jogos: separo regra de apresentação, meço o que afirmo com testes e entrego dentro do prazo."

Se cada marco da seção 9 for cumprido, essa frase será **verdadeira e verificável** no repositório. E se algum marco escorregar, a regra de corte decide por você: **publicado e menor vence adiado e perfeito.**

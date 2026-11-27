# Pigeon Rooftop Rush

Endless flyer 3D para Android em que **o próprio celular vira o controle de voo**. Você inclina o aparelho para conduzir um pombo entre prédios, fios, outdoors, antenas, árvores, drones e outros pássaros. Ao mesmo tempo, administra a energia batendo asas, planando, pegando migalhas e aproveitando correntes de ar.

Projeto 2 da disciplina de Desenvolvimento Mobile (2S2026), feito em **Unity 6.3 LTS (6000.3.8f1)** com **URP** e o **Input System**.

![Tela inicial](docs/img/tela-inicial.png)

| | |
|---|---|
| Gênero | Endless flyer / arcade 3D |
| Orientação | Paisagem |
| Recursos mobile | Acelerômetro (inclinação), touch / gestos (Enhanced Touch) e haptics (vibração) |
| Plataforma | Android 7.1+ (API 25), ARM64, IL2CPP |

---

## Como jogar

1. Abra o jogo e **segure o celular na posição em que vai jogar** (deitado na mão, em paisagem).
2. Toque em **CALIBRAR E VOAR**. Essa posição passa a ser o “neutro”.
3. Voe o mais longe possível!

### Controles no celular

| Ação | Comando |
|---|---|
| Virar para a esquerda/direita | Inclinar o celular para os lados (como um volante) |
| Subir | Puxar o topo do celular em sua direção |
| Mergulhar (descer) | Empurrar o topo do celular para longe |
| Bater asas (impulso para cima) | **Tap** na tela |
| Planar (cai devagar, quase não gasta energia) | **Pressionar e segurar** |
| Mergulho rápido (acelera) | **Swipe para baixo** |
| Frear / pairar (recupera energia) | **Swipe para cima** |
| Pausar | Botão **II** ou botão “voltar” do Android |

Na tela de calibragem dá para **inverter o eixo vertical** e ajustar a **sensibilidade**, além de ver uma prévia ao vivo da inclinação. Se o aparelho não tiver acelerômetro, o jogo usa um modo alternativo: tocar à esquerda/direita da tela para virar.

### Controles no Editor / PC

| Ação | Tecla |
|---|---|
| Direção | WASD ou setas |
| Bater asas | Espaço (ou clique) |
| Planar | Shift esquerdo (ou segurar o clique) |
| Mergulho | Q / Ctrl (ou arrastar o mouse para baixo) |
| Frear | E (ou arrastar o mouse para cima) |
| Pausar | Esc |

### Regras

- **Energia**: voar gasta energia aos poucos; subir e bater asas gastam mais; planar quase não gasta. Sem energia, o pombo cai e não consegue subir.
- **Migalhas** (amarelas): +18 de energia e +10 pontos.
- **Correntes de ar**: 🔵 **azul**, ascendente (sobe e recarrega); 🟢 **verde**, favorável (mais velocidade, quase sem gasto); 🔴 **vermelha**, turbulência (empurrões e gasto extra).
- **Power-ups**: **Escudo** (absorve uma batida), **Super Planador** (voo sem gasto e sem queda), **Pena Dourada** (pontos x2), **Migalhas Magnéticas** (atrai a comida).
- **Pontuação**: 1 ponto por metro + migalhas. O recorde fica salvo no aparelho.
- **Dificuldade**: a velocidade sobe com o tempo e aparecem mais obstáculos por quarteirão. A cidade muda de zona a cada 500 m: **Centro → Bairro residencial → Parque → Zona industrial → Centro noturno**. Cada zona tem cores, alturas de prédios e obstáculos típicos próprios.
- Bater em um obstáculo ou na rua termina o voo.

---

## Instalação do APK

1. Baixe `PigeonRooftopRush.apk` na página de **Releases** do repositório.
2. No Android, permita “instalar apps de fontes desconhecidas” para o navegador ou o gerenciador de arquivos.
3. Abra o APK e instale. Ou, com o celular no modo depuração USB:
   ```
   adb install -r PigeonRooftopRush.apk
   ```

O `PigeonRooftopRush.aab` (Android App Bundle) é o formato para publicação na Google Play. Ele está assinado com a chave de debug; para publicar de verdade, configure um keystore próprio em *Player Settings > Publishing Settings*.

---

## Abrindo e compilando o projeto

Pré-requisitos: Unity Hub com **Unity 6000.3.8f1** e o módulo **Android Build Support** (com *Android SDK & NDK Tools* e *OpenJDK*).

1. Clone o repositório e abra a pasta pelo Unity Hub.
2. Abra a cena `Assets/Scenes/Gameplay.unity` e aperte **Play**.
3. Para gerar as builds, use o menu **Pigeon Rush**:
   - `1 - Montar projeto (cena, materiais, settings)`: recria a cena, os materiais e as Player Settings do zero.
   - `2 - Build Android APK` gera `Builds/Android/PigeonRooftopRush.apk`.
   - `3 - Build Android AAB (Google Play)` gera `Builds/Android/PigeonRooftopRush.aab`.
   - `4 - Build Windows (teste desktop)` gera `Builds/Windows/`.

   Também funciona por *File > Build Profiles* (Aula 4): perfil Android, cena `Gameplay` no índice 0, *Build*.

Pela linha de comando (com o Editor fechado):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Android -executeMethod PigeonRush.EditorTools.PigeonProjectBuilder.BuildAndroidApk -logFile build.log
```

### Testes automatizados

*Window > General > Test Runner*: abas **EditMode** (lógica: calibragem, pooling, dificuldade, power-ups) e **PlayMode** (jogabilidade na cena real). Por linha de comando:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.8f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults docs/test-results-playmode.xml
```

O resultado mais recente está em [`docs/RELATORIO_DE_TESTES.md`](docs/RELATORIO_DE_TESTES.md).

---

## Arquitetura

```
GameManager (Singleton, máquina de estados: Calibração → Jogando → Pausado → Fim)
 ├── SensorInput ── IFlightInput (Strategy)
 │                   ├── MobileTiltInput  (acelerômetro + Enhanced Touch)
 │                   ├── EditorInput      (Input Actions: teclado/mouse)
 │                   └── SensorCalibration (neutro, sensibilidade, inverter eixo)
 ├── PigeonFlightController + EnergySystem + CollisionHandler   (FlightSystem)
 ├── SpawnManager ── WorldFactory + ObjectPool (blocos, obstáculos, comida, ventos, power-ups)
 ├── DifficultyManager (velocidade, densidade, zonas da cidade)
 ├── ScoreManager      (pontos, recorde em PlayerPrefs)
 └── PowerupManager    (escudo, super planador, pena dourada, ímã)
EventBus (Observer) ──► HUD / CalibrationUI
```

```
Assets/
  Scripts/
    Core/      GameManager.cs, EventBus.cs, Haptics.cs
    Input/     IFlightInput.cs, MobileTiltInput.cs, EditorInput.cs, SensorCalibration.cs,
               SensorInput.cs, TouchGestureDetector.cs
    Player/    PigeonFlightController.cs, EnergySystem.cs, CollisionHandler.cs, CameraFollow.cs
    World/     SpawnManager.cs, ObjectPool.cs, WorldFactory.cs, CitySegment.cs, TileEndBehaviour.cs,
               ObstacleBehaviour.cs, Collectible.cs, WindZone.cs, GameMaterials.cs
    Gameplay/  ScoreManager.cs, DifficultyManager.cs, PowerupManager.cs
    UI/        HUD.cs, CalibrationUI.cs, UIKit.cs
  Editor/      PigeonProjectBuilder.cs (monta cena, materiais, settings e builds)
  Input/       PigeonInputActions.inputactions
  Tests/       EditMode/ e PlayMode/
docs/          Relatório de testes e post-mortem
```

### Conteúdo das aulas aplicado

| Aula | Onde aparece no projeto |
|---|---|
| 1 · Input System, Input Actions, Update × FixedUpdate, câmera seguindo o jogador | `PigeonInputActions` (mapa *Flight*), `EditorInput`, leitura em `Update` e movimento do Rigidbody em `FixedUpdate`, `CameraFollow` |
| 2 · Blocos infinitos (*Basic Tile*, *Next Spawn Point*, *TileEnd*) | `CitySegment` com filho `Next Spawn Point`, `TileEndBehaviour`, `SpawnManager.SpawnNextTile()`, agora com pooling |
| 3 · Obstáculos e reinício com `SceneManager` | `ObstacleBehaviour`, pontos de spawn por bloco, `GameManager.Restart()` |
| 4 · Build Profiles e Player Settings (Android, package name, APK × AAB) | `PigeonProjectBuilder`: paisagem, `com.benefatec.pigeonrooftoprush`, IL2CPP/ARM64, APK e AAB |
| 5 · Pointer / Touch, screen × viewport space | Modo sem sensor em `MobileTiltInput` (toque à esquerda/direita via viewport), UI com `InputSystemUIInputModule` |
| 6 · Swipe com Enhanced Touch e distância mínima em polegadas (DPI) | `TouchGestureDetector`: tap, segurar, swipe ↑/↓, `TouchSimulation` no Editor |

### Checklist do MVP (PDF)

- [x] Voo 3D
- [x] Sensor de inclinação (acelerômetro com filtro passa-baixa)
- [x] Calibragem (neutro salvo, sensibilidade, inverter eixo)
- [x] Cinco obstáculos (são sete: fios elétricos, outdoors, antenas, prédios, árvores, drones, outros pássaros)
- [x] Duas correntes de ar (são três: azul, verde, vermelha)
- [x] Energia
- [x] Score (com recorde)
- [x] Pooling
- [x] Build Android (APK + AAB)
- Extras: 4 power-ups, 5 zonas da cidade, haptics, pausa, modo sem sensor.

---

## Documentos

- [Relatório de testes](docs/RELATORIO_DE_TESTES.md)
- [Post-mortem](docs/POST_MORTEM.md)

Todo o visual é gerado proceduralmente a partir de primitivas do Unity, sem assets de terceiros.

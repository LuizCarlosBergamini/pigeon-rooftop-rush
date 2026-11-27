# RelatÃ³rio de testes: Pigeon Rooftop Rush

**VersÃ£o testada:** 1.0.0 (build 1) Â· Unity 6000.3.8f1 Â· 27/11/2026

## Resumo

| SuÃ­te | Testes | Aprovados | Falhas |
|---|---|---|---|
| EditMode (lÃ³gica) | 19 | **19** | 0 |
| PlayMode (jogabilidade na cena `Gameplay`) | 12 | **12** | 0 |
| Build Android (APK e AAB) | 2 | **2** | 0 |
| **Total** | **33** | **33** | **0** |

Todos os testes automatizados passaram. Os resultados brutos (formato NUnit XML) estÃ£o em [`test-results-editmode.xml`](test-results-editmode.xml) e [`test-results-playmode.xml`](test-results-playmode.xml). Para reproduzir, veja a seÃ§Ã£o *Testes automatizados* do [README](../README.md).

Os testes de PlayMode rodam a cena real do jogo. A entrada (sensor/teclado) Ã© substituÃ­da por uma entrada roteirizada (`ScriptedFlightInput`) graÃ§as Ã  interface `IFlightInput`, o que permite verificar o voo de forma determinÃ­stica.

---

## 1. Calibragem e sensor de inclinaÃ§Ã£o (EditMode)

| # | Caso de teste | Resultado esperado | Resultado |
|---|---|---|---|
| 1.1 | PosiÃ§Ã£o neutra apÃ³s calibrar | Comando de voo (0, 0) | âœ… Aprovado |
| 1.2 | Tremor de 1Â° da mÃ£o | Ignorado pela zona morta | âœ… Aprovado |
| 1.3 | Inclinar 15Â° para a direita/esquerda | Pombo vira para a direita/esquerda | âœ… Aprovado |
| 1.4 | Puxar o topo do celular / empurrar | Sobe / mergulha | âœ… Aprovado |
| 1.5 | OpÃ§Ã£o "inverter eixo vertical" | Eixo de subida invertido | âœ… Aprovado |
| 1.6 | InclinaÃ§Ã£o extrema (80Â°) | Comando limitado a [-1, 1] | âœ… Aprovado |
| 1.7 | Calibragem salva | Neutro persistido em PlayerPrefs | âœ… Aprovado |

## 2. Pooling de objetos (EditMode)

| # | Caso de teste | Resultado esperado | Resultado |
|---|---|---|---|
| 2.1 | PrÃ©-aquecimento do pool | Objetos criados e desativados | âœ… Aprovado |
| 2.2 | Devolver e pegar de novo | Mesmo objeto reaproveitado | âœ… Aprovado |
| 2.3 | Devolver duas vezes | Segunda devoluÃ§Ã£o ignorada | âœ… Aprovado |
| 2.4 | 200 ciclos de uso | Nenhuma nova instÃ¢ncia criada | âœ… Aprovado |

## 3. Dificuldade, zonas e power-ups (EditMode)

| # | Caso de teste | Resultado esperado | Resultado |
|---|---|---|---|
| 3.1 | Densidade de obstÃ¡culos | 1 â†’ 2 â†’ 3 por bloco conforme a distÃ¢ncia | âœ… Aprovado |
| 3.2 | ProgressÃ£o da cidade | Centro â†’ Bairro residencial â†’ Parque â†’ Zona industrial â†’ Centro noturno â†’ (ciclo) | âœ… Aprovado |
| 3.3 | Pesos de obstÃ¡culos por zona | Respeitados no sorteio | âœ… Aprovado |
| 3.4 | Variedade | Os 7 tipos de obstÃ¡culo aparecem | âœ… Aprovado |
| 3.5 | Velocidade inicial | Igual Ã  velocidade base | âœ… Aprovado |
| 3.6 | Ativar power-up | Fica ativo pela duraÃ§Ã£o configurada | âœ… Aprovado |
| 3.7 | Escudo | Absorve exatamente um impacto | âœ… Aprovado |
| 3.8 | Texto da HUD | Lista os power-ups ativos | âœ… Aprovado |

## 4. Jogabilidade na cena real (PlayMode)

| # | Caso de teste | Resultado esperado | Resultado |
|---|---|---|---|
| 4.0 | Materiais da cidade | Rua e prédios usam os materiais do projeto (evita objetos rosa no build) | ✅ Aprovado |
| 4.1 | Abrir o jogo | ComeÃ§a na tela de calibragem, pombo parado | âœ… Aprovado |
| 4.2 | Voo de 9 s acima dos obstÃ¡culos | Mais de 90 m voados, blocos novos gerados, blocos antigos devolvidos ao pool, nenhum bloco novo instanciado | âœ… Aprovado |
| 4.3 | NÃ£o bater asas | Pombo perde altura, cai na rua e o voo termina ("VocÃª caiu na rua!") | âœ… Aprovado |
| 4.4 | Tap (bater asas) | Impulso para cima e gasto de energia | âœ… Aprovado |
| 4.5 | Segurar (planar) | Cai mais devagar que o voo normal | âœ… Aprovado |
| 4.6 | Swipe â†“ / swipe â†‘ | Mergulho acelera; freio desacelera | âœ… Aprovado |
| 4.7 | Pegar migalha | +energia e contagem de migalhas | âœ… Aprovado |
| 4.8 | Bater com escudo, depois sem | 1Âº impacto absorvido; 2Âº termina o voo ("Bateu em: â€¦") | âœ… Aprovado |
| 4.9 | Corrente azul (ascendente) | Pombo sobe e recarrega energia | âœ… Aprovado |
| 4.10 | Pausar / continuar | Jogo congela e depois retoma | âœ… Aprovado |
| 4.11 | Fim de voo | Recorde salvo e "NOVO RECORDE!" sinalizado | âœ… Aprovado |

## 5. Build

| # | Caso de teste | Resultado |
|---|---|---|
| 5.1 | Build Android APK (IL2CPP, ARM64, API mÃ­nima 25) | âœ… Aprovado (BUILD_APK) |
| 5.2 | Build Android App Bundle (AAB) | âœ… Aprovado (BUILD_AAB) |
| 5.3 | CompilaÃ§Ã£o sem erros dos assemblies `PigeonRush` e `PigeonRush.Editor` | âœ… Aprovado |

---

## 6. Roteiro de teste em dispositivo

O controle por inclinaÃ§Ã£o sÃ³ pode ser sentido de verdade num aparelho fÃ­sico (Aula 4). Este roteiro serve para registrar o teste no celular. Preencha a coluna *Resultado* ao jogar.

**Aparelho:** ____________________ Â· **Android:** ______ Â· **Data:** ___/___/______

| # | Passo | Esperado | Resultado |
|---|---|---|---|
| D1 | Instalar o APK e abrir | Abre em paisagem na tela de calibragem | |
| D2 | Inclinar o celular na tela de calibragem | Ponto amarelo da prÃ©via se move | |
| D3 | Tocar em "Calibrar e voar" | Voo comeÃ§a; segurar parado = voo reto | |
| D4 | Inclinar para os lados | Pombo vira para o mesmo lado | |
| D5 | Puxar / empurrar o topo | Pombo sobe / desce | |
| D6 | Tap / segurar | Bate asas / plana | |
| D7 | Swipe â†“ / swipe â†‘ | Mergulho / freio | |
| D8 | Pegar migalha, bater com escudo, colidir | VibraÃ§Ã£o curta / mÃ©dia / longa | |
| D9 | Voar atÃ© 500 m | Toast "Nova zona: Bairro residencial" e mudanÃ§a de cores | |
| D10 | Apertar "voltar" do Android | Jogo pausa | |
| D11 | Jogar 5 minutos seguidos | Sem travamentos perceptÃ­veis | |

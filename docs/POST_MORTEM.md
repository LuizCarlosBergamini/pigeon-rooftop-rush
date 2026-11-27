# Post-mortem: Pigeon Rooftop Rush

**Projeto 2, Desenvolvimento Mobile (2S2026)** · Unity 6.3 LTS · Android

## 1. Visão geral

Pigeon Rooftop Rush é um *endless flyer* 3D em paisagem em que o jogador conduz um pombo pela cidade inclinando o celular. A proposta do PDF era transformar o smartphone no controle de voo, e esse foi o eixo de todas as decisões. O acelerômetro controla a direção e a altitude; os gestos de toque complementam a inclinação (tap para bater asas, segurar para planar, swipe para mergulhar ou frear). A energia obriga o jogador a escolher entre subir, planar, comer e usar as correntes de ar.

O MVP pedido foi entregue completo: voo 3D, sensor de inclinação, calibragem, obstáculos (sete tipos, o mínimo era cinco), correntes de ar (três, o mínimo era duas), energia, score, pooling e build Android (APK e AAB). Além disso, entraram quatro power-ups, cinco zonas da cidade com progressão, haptics, pausa e um modo alternativo para aparelhos sem acelerômetro.

## 2. O que deu certo

**Separação da entrada (Strategy).** A interface `IFlightInput`, sugerida no PDF, foi a decisão mais valiosa do projeto. O `PigeonFlightController` só conhece um vetor de direção e quatro gestos. Por isso o mesmo código de voo funciona com o acelerômetro no celular (`MobileTiltInput`), com o teclado no Editor (`EditorInput`) e com uma entrada roteirizada nos testes automatizados (`ScriptedFlightInput`). Sem isso, testar o jogo exigiria sempre um celular na mão.

**Calibragem por ângulos, não por valores brutos.** O caminho mais simples seria subtrair o vetor do acelerômetro da posição neutra. Converter a gravidade em ângulos (rolagem com `asin(x)`, arfagem com `atan2(-y, -z)`) e medir a diferença em graus deixou o controle consistente em qualquer posição: com o celular quase deitado ou quase em pé, 15° de inclinação produzem o mesmo comando. Uma zona morta de 8% elimina o tremor natural da mão, e o filtro passa-baixa suaviza o sinal. A tela de calibragem mostra uma prévia ao vivo e permite inverter o eixo vertical, porque jogadores divergem sobre "puxar = subir" (manche de avião) ou o contrário.

**Reaproveitar as aulas, mas evoluir.** A base veio do Endless Runner das aulas: o bloco com `Next Spawn Point` e o gatilho de fim de bloco (Aula 2), os pontos de spawn de obstáculos (Aula 3), as Build Profiles e Player Settings (Aula 4), o Pointer em viewport space (Aula 5) e o swipe com Enhanced Touch e distância mínima em polegadas (Aula 6). A principal evolução foi trocar `Instantiate`/`Destroy` por **pooling**. Os testes confirmam que, depois do aquecimento, nenhum bloco novo é instanciado durante o voo, o que evita picos do Garbage Collector no celular.

**Mundo procedural.** Todo o visual é feito com primitivas e uma biblioteca de materiais (`GameMaterials`). Isso eliminou dependências de assets externos e deixou o APK pequeno. Também permitiu variar cada obstáculo no momento do spawn (altura dos fios, posição do outdoor, tamanho do prédio, trajetória do drone) e colorir os quarteirões por zona com `MaterialPropertyBlock`, sem duplicar materiais.

**Projeto reprodutível.** O script de editor `PigeonProjectBuilder` monta a cena, os materiais, as Player Settings e as builds a partir do código. Quem clonar o repositório consegue recriar tudo pelo menu *Pigeon Rush* ou pela linha de comando.

## 3. O que deu errado ou foi difícil

**Convenções de eixos dos sensores.** O maior risco técnico foi entender em que referencial o acelerômetro entrega os valores com a tela em paisagem. A solução foi ativar `compensateForScreenOrientation` no Input System, travar a orientação em *Landscape Left* (com tilt control, a rotação automática viraria a tela no meio de uma curva) e usar só o acelerômetro. O sensor de gravidade tem convenções de sinal diferentes entre plataformas.

**Equilíbrio da energia.** É fácil errar para um dos lados: com gasto alto, o jogador fica sem energia em menos de um minuto; com gasto baixo, a energia deixa de importar. Os valores escolhidos (gasto passivo 1,2/s, subir até +4/s, bater asas 5, migalha +18, corrente azul +10/s) foram calculados para que uma trilha de migalhas a cada quarteirão compense o voo normal, mas não a subida constante. Todos ficam expostos no Inspector, e o ajuste fino depende de testes com jogadores reais.

**Ferramentas.** Parte do trabalho foi feita com o Editor fechado, via *batchmode*, o que exigiu que cena e configurações fossem geradas por script. O que parecia um obstáculo acabou virando uma qualidade: o projeto ficou reprodutível e os testes rodam em linha de comando.

**Testes em dispositivo.** Sensores, desempenho e aquecimento variam muito entre aparelhos (Aula 4). Os testes automatizados cobrem a lógica e a jogabilidade no Editor, mas a sensação do controle por inclinação só se valida no aparelho físico. Por isso o relatório de testes traz um roteiro de validação em dispositivo.

## 4. Lições aprendidas

1. **Abstrair a entrada desde o primeiro dia.** Em jogos mobile com sensores, a interface de entrada é o que torna o jogo testável e jogável no Editor.
2. **Calibrar sempre.** Cada pessoa segura o celular de um jeito; um neutro fixo tornaria o jogo injogável para muita gente.
3. **Pooling não é otimização prematura no celular.** Num endless game a criação contínua de objetos é garantida, e o custo de implementar o pool é baixo.
4. **Testes automatizados de gameplay valem o esforço.** Testes como "sem bater asas o pombo cai na rua" ou "o escudo absorve exatamente uma batida" pegam regressões que passariam despercebidas.
5. **O recurso mobile precisa ser a mecânica.** A inclinação não é um enfeite: sem ela não há voo. Toque e haptics reforçam a sensação física de pilotar.

## 5. Próximos passos

- Testes de jogabilidade com mais pessoas para ajustar sensibilidade padrão, energia e curva de dificuldade.
- Áudio (bater de asas, vento, colisão) e partículas.
- Modelo 3D e animação de pombo no lugar das primitivas.
- Missões curtas ("colete 30 migalhas", "voe 1 km sem usar o freio") e loja de visuais com as penas coletadas.
- Uso do giroscópio (*AttitudeSensor*) como alternativa ao acelerômetro em aparelhos que o têm, para uma resposta mais rápida.
- Keystore de release e publicação em teste interno na Google Play.

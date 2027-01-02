# Primeiro teste (5 de janeiro)

## Se tiver pouco tempo, só isto
1. Abre no Unity sem erro vermelho no Console? Se não, copie o primeiro erro e mande.
2. Dá para andar, minerar e abrir o Tab?
3. Quantos FPS e qual nível gráfico (deve ser Ultra na RTX 5070)?
4. Jogue 20 minutos e conte o que cansou e o que deu vontade de continuar.

## Roteiro de validação (build real, ~60 min)
Em qualquer momento: **F3** mostra FPS, tempo do quadro, pior quadro, máquinas, partículas e tempo do setor. **F4** anota "aqui travou / cansou / bugou".

Tudo vai para o arquivo `ritmo.csv` (marcos e uma amostra por minuto). No Windows ele fica em `%USERPROFILE%\AppData\LocalLow\<empresa>\<jogo>\` (a pasta tem o mesmo nome do save). **Mande esse arquivo** junto com suas notas. O tempo contado é só o de jogo, sem pausa e telas.

Faça com o .exe (GameCage > Gerar jogo para Windows), não só no editor.

| Etapa | Faça | Passa se |
|---|---|---|
| Desempenho (5 min) | F3 na superfície, no fundo da mina e numa luta | 60 FPS ou mais na 5070; 30 ou mais no notebook; pior quadro abaixo de 50 ms |
| Shaders (5 min) | Olhe superfície e mina; ligue e desligue ray tracing, DLSS e motion blur | Nada rosa, preto ou piscando; cada opção muda algo visível |
| Áudio (3 min) | Mine, exploda gás, abra Opções > Áudio | Sem estalos; cada controle de volume funciona; trocar a saída funciona |
| Conforto (5 min) | Ajuste sensibilidade, FOV, tremor e clarões; dê Alt+Tab | Sem enjoo; o jogo pausa sozinho; fechar e abrir mantém o progresso |
| Primeiro minuto | Jogue sem pensar no teste | Primeiro upgrade em até 2 min; primeira máquina em até 8 min |
| Setores 1 a 3 (40 min) | Jogue normalmente | Depois da cota completa, as ligas não seguram você por mais de 3 min |

Anote também: o momento em que ficou sem objetivo, e o que te fez querer continuar.
As metas de tempo são um palpite inicial; o arquivo serve justamente para ajustá-las.

## Abrir
1. Instale o Unity Hub e o Unity 6.
2. Baixe a branch `unity-fps` (Code > Download ZIP) e extraia.
3. No Hub: Add > Add project from disk. Abra e aperte **Play** numa cena vazia.
4. Se perguntar sobre o novo Input System, aceite (o editor reinicia).

5. Na primeira abertura o Unity importa as texturas e muda para cor linear (pode levar um minuto).

## Gerar o .exe (Windows)
Depois que o jogo rodar no editor, saia do Play e use o menu **GameCage > Gerar jogo para Windows**.
O executável sai em `Build/CoreBreaker.exe` (leve a pasta `Build` inteira se for copiar). Ainda não testado num Unity de verdade.

## Laboratório (Tab)
- Os preços parecem alcançáveis ou distantes demais? Dá para sentir o efeito de cada pesquisa?

## Guardiões 6 a 8 (mais tarde)
- O aviso de cada ataque dá tempo de reagir? O feixe dá para pular? O puxão dá para vencer correndo ou com dash?

## Cofres 6 a 8 (mais tarde)
- A dica basta para entender o enigma sem explicação? Os tamanhos dos alvos são fáceis de distinguir?

## Tatu (tecla 9)
- Ele ajuda na mineração ou tira a graça dela? O preço e o consumo de carvão parecem justos?

## Conforto
Em Esc > **Opções** dá para ajustar sensibilidade, campo de visão, tremor, clarões e inverter o mouse. Se sentir enjoo, aumente o campo de visão.

## Gráficos
O jogo escolhe o nível pela placa na primeira vez: **Ultra** numa RTX 5070, **Notebook** em vídeo integrado. Dá para trocar no menu Esc, onde também aparece o FPS.
- Na 5070: confira se o menu mostra Ultra. Se for um notebook com duas placas, deixe o Unity (ou o .exe) em "Alto desempenho" nas configurações de gráficos do Windows.
- No notebook integrado: confira o FPS no nível Notebook. A redução de resolução só vale no .exe; no editor, escolha a resolução na janela Game.

## Visual novo
- O chão molhado reflete bem ou parece plástico? Os veios acesos (do setor 3 em diante) ajudam ou confundem com minério?
- Os braços atrapalham a visão? As bandeiras atravessam alguma coisa?

## Se não rodar
- Abra o Console (Window > General > Console), copie o **primeiro** erro vermelho e mande na conversa.
- Tela rosa: erro de shader. Mande a mensagem do Console.

## Se rodar, me diga (10 a 20 minutos de jogo)
1. Um print da superfície e um de dentro da mina.
2. Andar, pular, gancho e dash: o que parece estranho?
3. Minerar está gostoso? O laser superaquece cedo demais?
4. Está escuro ou claro demais? A interface dá para ler?
5. Quanto tempo levou para invocar o primeiro boss?
6. Monte uma perfuratriz, uma esteira (segure 5) e uma refinaria: o minério chega? A esteira aponta para o lado esperado?
7. O que foi chato?
8. Gráficos: algo rosa, piscando ou com manchas pretas? O FPS (janela Game > Stats) fica acima de 60?

## Animações e arte (conferir no Unity)

- Os vermes abrem as mandíbulas, incham ao surgir e piscam branco ao levar dano?
- A ferramenta na mão balança, dá coice e as bobinas ficam vermelhas ao superaquecer?
- Perfuratriz sobe e desce, torre gira até o alvo, gerador roda só com carvão, refinaria solta fumaça?
- O guardião surge crescendo, brilha antes de atirar e abre a carapaça quando exposto?
- Ícones e logo aparecem nítidos (sem borrão) e a borda fica vermelha ao levar dano?
- Achou alguma relíquia (bloco com quinas douradas e um cristal em cima)? Deu pra perceber o bônus?

## Mapa maior, automação e luz (conferir no Unity)
- O FPS se mantém com a mina maior? (se cair, anotar onde)
- Escavadeira (6) sobre a mina e extrator (7) fora dela funcionam? As teclas fazem sentido?
- Os halos das luminárias ficam bonitos ou embaçam demais? A lava se mexe?
- Fundição (8): deu pra entender que o guardião pede ligas? Esperar por elas foi chato ou deu pra ir fazendo outra coisa?
- Setores 6 a 8: a dureza dos blocos fica cansativa?
- Achou alguma gruta? Os enfeites e a luz ficaram bons, e o casulo deu pra destruir sem sufoco?
- Cair dentro de uma gruta deixou você preso?

## Desempenho (primeira coisa a ver)
1. Jogue em "Altos", desça um pouco na mina e abra a pausa (Esc): anote os quadros por segundo.
2. Se estiver abaixo de 30, troque em "Gráficos" para Médios ou Baixos e anote de novo.
- Limites: 6 extratores, 4 escavadeiras, 4 fundições.

## Memória e engasgos
- Jogue 20 minutos trocando de mina algumas vezes: o FPS do começo se mantém?
- Se souber abrir o Profiler (Window > Analysis > Profiler), anote a memória no começo e no fim.
- Ainda há engasgo ao explodir muitos blocos de uma vez? (os blocos ainda não são reaproveitados)

## Coração da jazida
- [ ] O HUD mostra "Âncoras do selo 0/4" com distância e profundidade, e dá para se guiar por isso.
- [ ] O coração mirado antes das âncoras diz SELADO e não quebra.
- [ ] Depois das quatro âncoras, minerar o coração libera o guardião.
- [ ] Achar as âncoras é gostoso ou vira procura cansativa? Anotar o tempo por setor.

## Curva de progressão
- [ ] O começo de cada setor é pesado sem irritar; depois de calibrar, a diferença se sente na mão.
- [ ] Depois do chefe, as camadas de cima desmancham e a rocha nova volta a pedir esforço.
- [ ] Máquinas parecem valer o que custam.
- [ ] Anotar o setor em que ficou repetitivo.

## Marcos de produção
- [ ] A barra de marco aparece com a primeira entrega e dá vontade de instalar mais máquinas.
- [ ] Os primeiros marcos chegam cedo o bastante.

## Presente do guardião
- [ ] Depois do chefe, dá para sentir que ficou bem mais forte.

## Protótipos
- [ ] A Forja dá vontade de atirar perto do superaquecimento.
- [ ] Eco, Arco e Nova se veem e se sentem na hora; nenhum trava o jogo.
- [ ] Algum ficou forte demais, fraco demais ou caro demais?

## Anomalias e luz
- [ ] A anomalia aparece em lugar visível e o aviso de direção ajuda a achar.
- [ ] A fúria é gostosa de usar.
- [ ] Os feixes de luz deixam a entrada bonita sem atrapalhar a visão.

## Pontos fracos
- [ ] O brilho é fácil de ver e acertá-lo é gostoso, sem cansar o pulso.

## Rachaduras
- [ ] As trincas aparecem no bloco mirado e crescem até ele quebrar, sem vazar para os vizinhos.

## Geodos
- [ ] Dá vontade de desviar do caminho para pegar um geodo.

## Flora
- [ ] As grutas e a borda do poço ficam mais bonitas, sem peças flutuando ou atravessando paredes.
- [ ] O cogumelo cura quando atingido e não atrapalha andar.

## Imagem
- [ ] A cor de cada setor agrada; a nitidez não serrilha; a Fúria não atrapalha a visão.

## Cristalino
- [ ] A perseguição é divertida, dá tempo de alcançar e ele não fica preso nem some dentro da parede.

## Monumentos
- [ ] Depois do chefe, o monumento se ergue, fica visível da borda do poço e não atrapalha máquinas.

## Distritos
- [ ] Os quatro portões no meio das muralhas levam à Loja (leste), Oficina (oeste), Laboratório (norte) e Protótipos (sul).
- [ ] E no balcão abre a tela certa; Loja e Oficina dão 15% de desconto.
- [ ] Os portões fecham durante a luta com o guardião.

## Ressonância
- [ ] Oito veios iguais seguidos derrubam o filão: dá para perceber e é gostoso?

## Obras dos distritos
- [ ] Parar na plataforma escoa o minério, a coluna enche e uma torre aparece ao concluir.
- [ ] Para pagar a etapa seguinte é preciso sair e voltar. Os preços parecem justos?

## Pólvora e prisma
- [ ] Os blocos se destacam; a explosão e o corte em cruz são gostosos e não confundem.

## Sacola, escavação e metas
- [ ] Chegar ao balcão da Loja vende a sacola. O painel da esquerda é claro e não cobre nada.
- [ ] O silo no pátio enche e ganha um anel a cada meta.

## Artefato e mochila a jato
- [ ] Há um artefato no fundo de cada setor (o scanner mostra de perto); o troféu aparece ao lado do silo.
- [ ] Depois de 10 mil minérios, segurar Espaço no ar dá empuxo. Ajuda a subir sem ficar exagerado?

## Evolução da ferramenta
- [ ] Nos níveis 10, 25 e 45 do laser a ferramenta ganha peças e não tapa a mira.

## Árvore de habilidades (T)
- [ ] Os 48 nós cabem na tela, o texto não corta e dá para entender o que cada um faz passando o mouse.
- [ ] Os preços parecem justos?

## Linha de produção
- [ ] G escolhe a peça e 0 instala. Fundidora → prensa → montadora, nessa ordem, dá mais minério.
- [ ] Divisor reveza saídas; junção é só apontar duas esteiras para a mesma casa.
- [ ] Elevador leva o item para a esteira da casa à frente, em outra altura.
- [ ] U numa esteira melhora a linha inteira (Mk2, Mk3).

# Core Breaker: direção do jogo

Meta: 5 a 10 horas. Primeira pessoa, mineração como 70% do jogo.

## Pilares
1. Minerar é gostoso e exige decisões (calor, combo, veios, gás).
2. Máquinas tiram o trabalho repetitivo, não a diversão.
3. Combate interrompe a mineração em doses curtas.
4. Nada de diálogos nem tutoriais longos. Morrer não apaga progresso.

## Direção de arte
Sci-fi escuro e geométrico. Rochas foscas e frias; minérios emissivos; luz quente da lanterna contra o azul da superfície.

## Regras para toda mecânica nova
- Progresso é permanente; nunca zerar o que o jogador conquistou.
- Inventário sem burocracia: nada de comparar atributos ou gerenciar peso.
- Combate por posição, leitura do inimigo e ferramentas; sem parry de timing milimétrico nem inimigo esponja.
- Chefes pedem preparação (torres, kits, arma) e dão recompensa única.
- Puzzles espaciais e físicos, ligados a movimento e máquinas.
- História só pelo ambiente.

## Situação
O autor só terá PC em 5 de janeiro de 2027. Até lá o código não é executado: manter mudanças compiláveis e de baixo risco. Migração para URP e pacotes de modelos ficam para depois do primeiro teste.

## Como trabalhar
O autor pede rodadas longas a cada "continua": várias entregas, cada uma compilada (contra stubs da API) e enviada antes da próxima.

## Fila das próximas rodadas
Feitos: cofres por setor, arenas, boss final em fases, máquinas, refinaria, música, perigos e inimigos por setor, habilidades dos guardiões, conquistas, ajuda, esteiras, dicas.
Há conteúdo demais sem teste. Antes de adicionar mais: revisar lógica, balancear custos e esperar o teste (TESTE.md).

## Arco planejado
| Setor | Horas | Novidade |
| --- | --- | --- |
| 1. Crosta | 0-1,5 | laser, veios, perfuratriz, primeiro boss |
| 2. Basalto | 1,5-3 | broca de carga, torres, inimigos blindados |
| 3. Geodo | 3-5 | energia e esteiras, cristais instáveis |
| 4. Manto | 5-7 | lava, refinaria, módulos de ferramenta |
| 5. Núcleo | 7-9 | boss final em fases |

## Já no código (não testado)
Movimento, mineração, upgrades, perfuratriz, torre, carga sísmica, oito setores (dureza, valor e inimigos), tela inicial, vitória, cota de minério por setor e salvamento automático, gerador de energia, recolher máquinas, gráficos (shader de rocha, lanterna, bloom, ACES).

## Próximos passos, em ordem
1. Abrir na Unity e corrigir o que aparecer. Compilado só contra uma imitação da API; nunca executado.
2. Recursos separados para os demais minérios.
3. Setores com mina, boss e inimigos próprios.
4. Arenas e inimigos próprios por setor (módulos e ataques de boss já feitos).
5. Refinaria e esteiras (energia já feita).
6. Interface e áudio melhores, menu e pausa.
7. Balanceamento para 5-10 horas. O menu Tab mostra os minutos por setor: usar esses dados dos testes (meta: 1 a 2 h por setor).

## Medições do simulador (26/12)
Medição antiga: robô perfeito minerava cinco setores em cerca de 12 min (hoje, oito em 55 min); um jogador real deve levar de
2 a 3 vezes isso, mais bosses e cofres. **A meta de 5-10 h não foi atingida.** Só aumentar
cotas viraria repetição: a duração precisa vir de conteúdo novo, calibrado depois do
primeiro teste.

## Relíquias
Cada setor esconde três, em faixas de profundidade diferentes. O scanner as encontra.
Fúria: +10% de dano. Fortuna: +10% de valor do minério. Gelo: -8% de aquecimento.
São permanentes e voltam a aparecer em minas novas enquanto não forem achadas.

## Automação e mapa (27/12)
Mina de 24x24x50 (antes 16x16x40); cotas de 240 a 800.
Escavadeira (tecla 6): cava sozinha uma coluna 3x3, gasta carvão, entrega na esteira.
Extrator (tecla 7): fora da mina, produz carvão e cobre; abastece o resto.
Mineração mínima medida pelo robô: 23 min (antes 12). Ainda longe de 5 a 10 horas.

## Oito setores e Fundição (27/12)
Novos: Abismo, Fornalha e Coração, com minério, cor e guardião próprios.
Fundição (tecla 8): 2 carvão + 1 cobre = 1 liga. O guardião exige ligas (0, 8, 20, 35, 50, 70, 95, 120),
gastas só na vitória. Ligas também pagam o Overclock (+15% de velocidade nas máquinas, até nv 10).
Módulos novos: Mestre de obras, Couraça, Alquimia.
Robô: 55 min de mineração mínima, sem contar ligas, combate nem exploração. Meta de 5 a 10 h ainda não atingida.

## Grutas (27/12)
Nove vazios fechados por mina: cristais, fungos e ninhos. Abrem quando um bloco da parede quebra.
O ninho tem um casulo que solta vermes até ser destruído; dá minério, carvão, cobre e ligas.

## Profundidades sem fim
Depois do oitavo guardião o Coração continua: cada vitória deixa os blocos 25% mais duros (sobre a base), o minério mais valioso e pede mais ligas.

## Medidor de automação
O painel à esquerda mostra o saldo do último minuto de minério, carvão, cobre e ligas vindos das máquinas.

## Laboratório
Na tela do Tab: seis pesquisas permanentes (16 níveis) pagas com minério, carvão, cobre e ligas. Aceleram esteiras, fundições e drones, aumentam os limites de máquinas, a carga dos extratores e a área das perfuratrizes. É o destino de longo prazo do que a automação produz. Custos ainda sem ajuste de ritmo em jogo real.

## Ataques dos últimos guardiões
- 6º: varredura, um feixe rasteiro que dá a volta na arena. Pule.
- 7º: chuva de meteoros em áreas marcadas, além da varredura.
- 8º: colapso, que puxa para o centro e explode, além dos dois anteriores.

## Cofres dos setores 6 a 8
- 6º: quatro alvos em ordem de tamanho, do menor para o maior.
- 7º: cada tiro inverte um conjunto de alvos; é preciso descobrir a fiação.
- 8º: duas placas (máquina e jogador) e três alvos em ordem.

## Tatu (tecla 9)
Tuneladora sobre a mina: cava um corredor de dois blocos de altura em vaivém e, terminada a camada, desce um nível. Queima carvão. Limite 2 (mais com Expansão industrial).

## Níveis gráficos
Notebook (720p, sem sombras nem oclusão, 60 FPS), Médios (até 1080p), Altos (resolução nativa, volumétrica, MSAA 4x) e Ultra (MSAA 8x, sombras longas e sombra nas 4 lâmpadas mais próximas). Escolha automática pela placa. Desempenho ainda não medido em hardware real.

## Visual: as oito técnicas
Geometria procedural (rochas, máquinas, cavernas), braços articulados em primeira pessoa, bandeiras de tecido simulado, materiais PBR, veios emissivos na rocha funda, luz volumétrica, goteiras/poeira/brasas e poças refletivas. Tudo gerado por código. Ainda não visto num Unity de verdade.

## Coração da jazida (30/12)
Um depósito 3x3x3 selado por setor, mais fundo a cada setor. Quatro âncoras, uma em cada quadrante, mantêm o selo.
Rompidas as quatro, minerar 20 blocos do coração libera o guardião (junto de cota, carga e ligas).
O HUD mostra distância e profundidade do próximo alvo. Robô: 58 min de mineração mínima; a meta de 5 a 10 h segue sem prova.

## Curva em dente de serra (30/12, pedido do autor)
Cada setor: começo pesado, aceleração com calibragem e loja, chefe, salto, e rocha nova mais dura.
- Calibragem da broca (Tab): 4 níveis por setor, +35% cada, vale para jogador e máquinas. Recomeça na rocha nova.
- Guardião vencido (permanente): +15% de mineração, +25% de velocidade das máquinas, além do módulo e da habilidade.
- Camadas já conhecidas ficam moles (x0,35); a rocha do setor resiste (x3,8; Crosta x2). Máquinas cavam x1,7.
Robô, tiros por bloco na rocha nova (entrada -> saída): S1 4,0->0,2; S4 9,3->3,3; S8 22,6->6,5. Total 53 min sem automação.

## Marcos de produção
Minério entregue por máquinas destrava 8 marcos (de 1 mil a 1,2 milhão, medidos no simulador): +10% de velocidade e carvão. Barra no HUD.

## Presente do guardião
Cada vitória dá +3 níveis de laser de graça, sem encarecer a loja, e a tela do módulo resume o salto de poder.

## Protótipos (30/12, pedido do autor: upgrades geniais)
Upgrades únicos e permanentes que mudam o jeito de jogar (Tab > Protótipos): Forja Térmica, Transmutador,
Eco Sísmico, Malha Industrial, Arco Voltaico, Enxame Focado e Nova de Calor. Abrem com os guardiões vencidos
e custam minério e ligas. Preços não calibrados; o robô não os usa (com eles o jogo fica mais curto).

## Anomalias e feixes de luz (30/12)
A cada 2,5 a 4,5 minutos surge um cristal vivo por 25 s: dourado (minério), vermelho (30 s de mineração em dobro
sem superaquecer) ou azul (carvão, cobre e ligas). Atire para colher. Feixes de luz descem pela boca da mina.

## Pontos fracos
Blocos que aguentam três tiros ou mais mostram um brilho na face; acertar nele causa 3x e o move. Mira conta.

## Rachaduras
O bloco mirado racha conforme perde vida e acende por dentro (Flat.shader, global _Crack).

## Geodos
12 por mina, visíveis no scanner. Pagam minério; cada 5 (somados entre setores) dão +2% de mineração, até 40%.

## Flora subterrânea (31/12)
Grutas com estalactites, cristais gigantes e cogumelos que curam 35 ao levar um tiro; moitas em volta do poço. Cor por setor.

## Cor de cinema por setor
Sombras tingidas com a cor do setor, leve nitidez e bordas ardendo durante a Fúria (Post.shader).

## Cristalino (31/12)
1 em 70 veios quebrados pelo jogador acorda um bicho de cristal que foge cavando por 12 s; capturado paga 25x o veio.

## Monumentos
Cada guardião vencido ergue um monumento com feixe de luz em volta do poço (até 8).

## Distritos e Ressonância (01/01)
Quatro áreas além de portões (Loja, Oficina, Laboratório, Protótipos). Tab continua abrindo tudo; ir ao balcão da Loja ou Oficina dá 15% de desconto.
Oito veios iguais seguidos derrubam até 6 vizinhos; o eco não conta para a cota. Robô: 63 min de mineração mínima.
Obras (tycoon): plataforma em cada distrito, 4 etapas (3 mil a 1,5 milhão), bônus permanente. Preços não calibrados; o robô não usa.
Sacola (50% extra do minério de mão, vendido na Loja), prêmios por % escavado e metas de 10 mil a 100 milhões (+5% de valor cada, silo no pátio). Referências: Moon Sweepers e jogos de cavar.
Artefato no fundo de cada setor (troféu no pátio) e mochila a jato liberada pela meta de 10 mil.
Árvore de habilidades (T): 6 ramos, 48 nós, cerca de 8 milhões de minério para completar.
Linha de produção: divisor, fundidora, prensa, montadora, elevador; esteiras Mk1 a Mk3. Perfuratriz entrega na esteira mais próxima (até 6 m).
Fundidora, prensa e montadora levam 1,5 s por item (menos com U); o excedente passa sem processar.

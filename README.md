# Core Breaker (Unity, primeira pessoa)

## Gráficos
Texturas geradas por script (`Tools/gerar_texturas.py`), relevo triplanar, oclusão de ambiente, bloom,
céu do setor, minérios que iluminam a caverna e cor linear (ajustada sozinha ao abrir no editor).

## Como rodar
1. Instale o Unity 6 pelo Unity Hub.
2. No Hub: **Add > Add project from disk** e escolha a pasta do repositório. Se pedir outra versão do editor, aceite.
3. Abra o projeto e aperte **Play** numa cena vazia: o jogo é montado por código.
4. Se o Unity perguntar sobre ativar o novo Input System, aceite.

## Controles
| Ação | Tecla |
| --- | --- |
| Andar / correr | WASD / Shift |
| Pulo e pulo duplo | Espaço |
| Deslizar | Ctrl ou C (correndo) |
| Dash (invencível) | Q |
| Wall run | no ar, junto à parede, segurando W |
| Gancho | botão direito (segurar) |
| Laser | botão esquerdo (segurar) |
| Scanner de minérios | E |
| Voltar ao topo (sem boss) | R |
| Perfuratriz (120 + 10 carvão) / torre (200 + 10 cobre) | 1 / 2, mirando o chão |
| Gerador (150 + 20 carvão): dobra o ritmo num raio de 14 m, gasta 1 carvão a cada 20 s | 3 |
| Refinaria (300 + 15 cobre): transforma carvão em minério | 4 |
| Esteira (10): leva o minério da perfuratriz; aponta para onde você olha. Na refinaria vale o dobro | 5 |
| Escavadeira (900 + 40 cobre): sobre a mina, cava sozinha uma área 3x3; gasta carvão | 6 |
| Extrator (500 + 30 carvão): fora da mina, produz carvão e cobre | 7 |
| Fundição (600 + 30 cobre): 2 carvão + 1 cobre viram 1 liga; os guardiões do setor 2 em diante exigem ligas | 8 |
| Tatu (1400 + 50 cobre): tuneladora que cava a camada em vaivém e desce sozinha; queima carvão | 9 |
| Melhorar máquina próxima (até 2 vezes) | U |
| Recolher máquina próxima (devolve o custo) | X |
| Carga sísmica (recarrega em 10 s) | F |
| Trocar arma (canhão vem do 1º guardião) | V |
| Kit de reparo (40 minério + 3 carvão) | H |
| Upgrades | Tab |
| Pausa: volume, mouse, qualidade gráfica e FPS | Esc |
| Pausa (volume, sensibilidade) | Esc |
| Invocar boss | B (carga 100%) |

## Mineração
- Mina de 24x24 e 50 blocos de profundidade, com cinco camadas; oito setores, cada um com seu minério-objetivo.
- Quebrar um minério racha o veio inteiro (reação em cadeia).
- Combo: quebras seguidas multiplicam o ganho, até x3.
- O laser superaquece; solte o botão para esfriar.
- Tetos: raio (nv 4), mobilidade (nv 5), drones (6) e vida (nv 20). O dano do laser não tem limite.
- Se o minério do setor acabar, use **Nova escavação** no menu (Tab).
- Setores têm blocos próprios: obsidiana (dura e valiosa), cristal instável (explode) e lava (queima de perto).
- Blocos verdes são bolsões de gás: explodem e machucam quem está perto.

## Módulos
Cada guardião derrotado deixa escolher um módulo permanente entre três (laser perfurante, dissipador, sifão, veio instável, propulsor ou fortuna).

## Cofres
Cada setor tem um puzzle na arena: placas que precisam de peso (você ou máquinas) e alvos que apagam depois de alguns segundos. Resolva para ganhar um módulo extra.

## Para continuar cavando
- **Contratos:** sempre há um ativo, com minério, carvão e cobre de recompensa.
- **Arcas de cristal:** raras e escondidas; curam e rendem muito.
- **Profundidade:** bônus na primeira vez em cada camada.
- **Vermes explosivos:** aparecem abaixo de 16 m; acerte antes que encostem.

## Recompensas dos guardiões
1. Canhão de pulso (V).
2. Impacto: Ctrl ou C no ar.
3. Planador: segure Espaço na queda.
4. Dash duplo.

## Gerar o .exe
**File > Build Profiles > Windows > Build**. Antes, salve a cena vazia e adicione-a à lista de cenas.

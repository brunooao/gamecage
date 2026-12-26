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
Feitos: cofres por setor, arenas e boss final em fases, níveis de máquina, refinaria, música.
1. Perigos e inimigos exclusivos por setor (mais variedade nas horas finais).
2. Habilidades de movimento desbloqueadas por boss.
3. Lista de conquistas e estatísticas.
4. Tela de controles/ajuda no menu de pausa.
5. Nova revisão de lógica.

## Arco planejado
| Setor | Horas | Novidade |
| --- | --- | --- |
| 1. Crosta | 0-1,5 | laser, veios, perfuratriz, primeiro boss |
| 2. Basalto | 1,5-3 | broca de carga, torres, inimigos blindados |
| 3. Geodo | 3-5 | energia e esteiras, cristais instáveis |
| 4. Manto | 5-7 | lava, refinaria, módulos de ferramenta |
| 5. Núcleo | 7-9 | boss final em fases |

## Já no código (não testado)
Movimento, mineração, upgrades, perfuratriz, torre, carga sísmica, cinco setores (dureza, valor e inimigos), tela inicial, vitória, cota de minério por setor e salvamento automático, gerador de energia, recolher máquinas, gráficos (shader de rocha, lanterna, bloom, ACES).

## Próximos passos, em ordem
1. Abrir na Unity e corrigir o que aparecer. Compilado só contra uma imitação da API; nunca executado.
2. Recursos separados para os demais minérios.
3. Setores com mina, boss e inimigos próprios.
4. Arenas e inimigos próprios por setor (módulos e ataques de boss já feitos).
5. Refinaria e esteiras (energia já feita).
6. Interface e áudio melhores, menu e pausa.
7. Balanceamento para 5-10 horas. O menu Tab mostra os minutos por setor: usar esses dados dos testes (meta: 1 a 2 h por setor).

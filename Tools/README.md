# Ferramentas de verificação (não fazem parte do jogo)

Ficam fora de `Assets/`, então o Unity ignora. Precisam do .NET 8.

## Simulador
`cd Tools/Simulador && dotnet run -c Release`

Executa o código do jogo num motor imitado (sem gráficos), testa mineração, máquinas,
cofres, menus, save e bosses, e roda um robô que estima o tempo mínimo por setor.
Não substitui o teste no Unity: física e desenho são aproximações.

## ValidarApi
Confere os tipos contra a API real do Unity (fontes públicas, só para consulta).

    git clone --depth 1 --branch 6000.0 https://github.com/Unity-Technologies/UnityCsReference.git /tmp/ucs
    git clone --depth 1 https://github.com/Unity-Technologies/InputSystem.git /tmp/inputsystem
    cd Tools/ValidarApi && dotnet run -c Release -- /tmp/ucs /tmp/inputsystem ../..

O caminho das DLLs do Roslyn no `.csproj` depende da versão do SDK instalada.

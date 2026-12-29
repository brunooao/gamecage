using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu GameCage: gera o executável sem precisar montar cena nem abrir o Build Profiles.
public static class BuildGame
{
    const string ScenePath = "Assets/Scenes/Jogo.unity";
    const string Output = "Build/CoreBreaker.exe";

    [MenuItem("GameCage/Gerar jogo para Windows")]
    static void Windows()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("GameCage", "Saia do modo Play antes de gerar o jogo.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // O Unity descarta a neblina dos shaders se nenhuma cena do build a usa.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);

        // As cópias para instanciamento só entram no build se algum material salvo as usar.
        const string instancing = "Assets/Resources/Instancing.mat";
        if (!AssetDatabase.LoadAssetAtPath<Material>(instancing))
            AssetDatabase.CreateAsset(new Material(Resources.Load<Shader>("Flat")) { enableInstancing = true }, instancing);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(Output);
        else EditorUtility.DisplayDialog("GameCage", "O build falhou. Copie o primeiro erro vermelho do Console.", "OK");
    }
}

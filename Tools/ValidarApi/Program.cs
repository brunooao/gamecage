using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

class P
{
    static void Main(string[] args)
    {
        foreach (var input in new[] { "ENABLE_INPUT_SYSTEM", "LEGACY" })
        {
            var opt = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: new[] { input, "UNITY_6000_0_OR_NEWER", "UNITY_2023_1_OR_NEWER", "UNITY_2022_3_OR_NEWER", "ENABLE_MONO", "UNITY_STANDALONE", "UNITY_STANDALONE_WIN", "ENABLE_NVIDIA", "UNITY_EDITOR_WIN" });
            SyntaxTree Parse(string f) => CSharpSyntaxTree.ParseText(File.ReadAllText(f), opt, f);
            var unity = new[] { args[0] + "/Runtime", args[0] + "/Modules", args[1] + "/Packages/com.unity.inputsystem/InputSystem" }
                .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains("Editor")).Select(Parse).ToList();
            // O módulo da NVIDIA não vem nas fontes públicas: a assinatura foi copiada do uso no HDRP.
            unity.Add(Parse(Path.Combine(args[2], "Tools/ValidarApi/Nvidia.cs.txt")));
            var game = Directory.GetFiles(Path.Combine(args[2], "Assets/Scripts"), "*.cs").Select(Parse).ToList();
            var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(':')
                .Where(p => !p.Contains("CodeAnalysis")).Select(p => MetadataReference.CreateFromFile(p));
            var comp = CSharpCompilation.Create("check", unity.Concat(game), refs,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
            var errors = game.SelectMany(t => comp.GetSemanticModel(t).GetDiagnostics())
                .Where(d => d.Severity == DiagnosticSeverity.Error || d.Id == "CS0618").ToList();
            // Confirma que os tipos vêm mesmo das fontes do Unity.
            var probe = comp.GetTypeByMetadataName("UnityEngine.CharacterController");
            // O script de editor é conferido à parte, com as fontes do editor.
            var editorSources = new[] { "/Editor/Mono", "/Modules/BuildReportingEditor/Managed", "/Modules/AssetDatabase/Editor" }
                .SelectMany(d => Directory.EnumerateFiles(args[0] + d, "*.cs", SearchOption.AllDirectories)).Select(Parse);
            var setup = Directory.GetFiles(Path.Combine(args[2], "Assets/Editor"), "*.cs").Select(Parse).ToList();
            var editorComp = comp.AddSyntaxTrees(editorSources.Concat(setup));
            errors.AddRange(setup.SelectMany(t => editorComp.GetSemanticModel(t).GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error));
            Console.WriteLine($"{input}: {unity.Count} arquivos do Unity, CharacterController {(probe == null ? "AUSENTE" : "ok")}, {errors.Count} problemas no jogo");
            foreach (var e in errors.Take(40)) Console.WriteLine("  " + e);
        }
    }
}

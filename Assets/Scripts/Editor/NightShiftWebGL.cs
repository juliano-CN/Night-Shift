#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Atalhos para publicar na web: aplica as configurações de WebGL e gera o build já em .zip com o index.html na raiz
/// (exigido pelo itch.io). Requer o módulo "WebGL Build Support" instalado no Unity Hub.
/// </summary>
public static class NightShiftWebGL
{
    [MenuItem("Night Shift/WebGL/Apply itch.io settings (Gzip)")]
    public static void ApplyItch() { Apply(WebGLCompressionFormat.Gzip, true); }

    [MenuItem("Night Shift/WebGL/Apply CrazyGames settings (Brotli)")]
    public static void ApplyCrazyGames() { Apply(WebGLCompressionFormat.Brotli, false); }

    [MenuItem("Night Shift/WebGL/Build + Zip for itch.io")]
    public static void BuildItch() { BuildAndZip("itch", ApplyItch); }

    [MenuItem("Night Shift/WebGL/Build + Zip for CrazyGames")]
    public static void BuildCrazyGames() { BuildAndZip("crazygames", ApplyCrazyGames); }

    /// <summary>
    /// Gzip + Decompression Fallback roda em qualquer servidor (o itch.io já teve problemas com Brotli; teste no seu caso).
    /// CrazyGames só aceita builds comprimidos (Brotli ou Gzip); Brotli gera arquivos menores.
    /// </summary>
    private static void Apply(WebGLCompressionFormat format, bool decompressionFallback)
    {
        PlayerSettings.WebGL.compressionFormat = format;
        PlayerSettings.WebGL.decompressionFallback = decompressionFallback;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; // evite "Full With Stacktrace" em release
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        Debug.Log($"Night Shift: WebGL configurado ({format}, decompression fallback = {decompressionFallback}, 1280x720).");
    }

    private static void BuildAndZip(string tag, System.Action apply)
    {
        apply();
        var scenes = new List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
        if (scenes.Count == 0) { Debug.LogError("Nenhuma cena no Build Settings: rode Night Shift > Build Everything antes."); return; }

        string outDir = $"Builds/{tag}";
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes.ToArray(), locationPathName = outDir, target = BuildTarget.WebGL, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Build WebGL falhou (o módulo WebGL Build Support está instalado?). Veja o Console.");
            return;
        }

        string zip = $"Builds/NightShift_{tag}.zip";
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(outDir, zip, System.IO.Compression.CompressionLevel.Optimal, false); // false = index.html na raiz do zip
        Debug.Log($"Night Shift: build pronto em {outDir} e zip em {zip} ({new FileInfo(zip).Length / 1024 / 1024f:0.0} MB).");
        EditorUtility.RevealInFinder(zip);
    }
}
#endif

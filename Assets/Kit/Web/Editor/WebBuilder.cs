using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class WebBuilder
{
    // Entry point for: unity build --execute-method WebBuilder.Build --output <dir>
    public static void Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (scenes.Length == 0) throw new BuildFailedException("Build Settings lists no enabled scene.");
        Build(scenes);
    }

    public static void Build(string[] scenes)
    {
        ApplyStaticHostSettings();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath(),
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Web build {report.summary.result}: {report.summary.totalErrors} errors.");
    }

    // GitHub Pages cannot send Content-Encoding for these files, so the loader unpacks them itself.
    public static void ApplyStaticHostSettings()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.SplashScreen.show = false;
    }

    private static string OutputPath()
    {
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, "-buildOutput");
        if (index < 0 || index + 1 >= args.Length) throw new BuildFailedException("Missing -buildOutput <dir>.");
        return args[index + 1];
    }
}

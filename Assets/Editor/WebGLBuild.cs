using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// WebGL derlemesi.
// Menuden: GrabPack > Build WebGL
// Komut satirindan: Unity.exe -batchmode -quit -projectPath <proje> -executeMethod WebGLBuild.Build
public static class WebGLBuild
{
    const string OutputFolder = "GrabPackWebGL/WebGLBuild";

    [MenuItem("GrabPack/Build WebGL")]
    public static void Build()
    {
        // Bellek: kucuk basla, 2 GB'a kadar buyu.
        // 4096 MB uzeri, WebAssembly64'u acar: heap 16 GB'a kadar buyuyebilir.
        PlayerSettings.WebGL.initialMemorySize = 512;
        PlayerSettings.WebGL.maximumMemorySize = 5120;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        // WebAssembly 2023 + Table: table index is out of bounds hatasini onler.
        PlayerSettings.WebGL.wasm2023 = true;
        PlayerSettings.WebGL.webAssemblyTable = true;
        PlayerSettings.WebGL.webAssemblyBigInt = true;
        // Kod sıkıştırma kapali: acikken oyun "table index is out of bounds" ile cokuyor.
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Disabled);
        PlayerSettings.stripEngineCode = false;

        // Ses ayarlari eski haline getirildi: sıkışmış hafızada tutma WebGL'de cokuyor.
        RestoreAudio();

        // Sahneler: Build Settings'te acik olanlar (Menu, TestScene, Deathscreen, AIDemo, HuggyDemo, FactoryDemo).
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
            if (scene.enabled) scenes.Add(scene.path);

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string output = Path.Combine(projectRoot, OutputFolder).Replace('\\', '/');
        Directory.CreateDirectory(output);

        PlayerSettings.WebGL.debugSymbols = false;
        // Hata yakalama acik: kapaliyken null erisimleri oyunu cokutuyor.
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[WebGLBuild] Sonuc: " + report.summary.result +
                  " | boyut: " + (report.summary.totalSize / (1024 * 1024)) + " MB" +
                  " | hata: " + report.summary.totalErrors);

        if (report.summary.result != BuildResult.Succeeded)
        {
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
        else if (Application.isBatchMode)
        {
            EditorApplication.Exit(0);
        }
    }

    static void RestoreAudio()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" });
        int changed = 0;
        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                var info = new FileInfo(path);
                if (!info.Exists || info.Length < 300 * 1024) continue;

                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool dirty = false;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (!settings.preloadAudioData) { settings.preloadAudioData = true; dirty = true; }
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    dirty = true;
                }
                if (settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate)
                {
                    settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    dirty = true;
                }
                if (importer.forceToMono) { importer.forceToMono = false; dirty = true; }

                if (!dirty) continue;

                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                changed++;
                EditorUtility.DisplayProgressBar("Ses ayarlari", path, (float)i / guids.Length);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        Debug.Log("[WebGLBuild] Ses ayari geri alinan dosya: " + changed);
    }

    static void ShrinkAudio()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" });
        int changed = 0;
        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                var info = new FileInfo(path);
                if (!info.Exists || info.Length < 300 * 1024) continue;

                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool dirty = false;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.preloadAudioData)
                {
                    settings.preloadAudioData = false;
                    dirty = true;
                }
                if (info.Length > 1024 * 1024 && settings.loadType != AudioClipLoadType.CompressedInMemory)
                {
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    dirty = true;
                }
                if (info.Length > 4 * 1024 * 1024)
                {
                    if (!importer.forceToMono) { importer.forceToMono = true; dirty = true; }
                    if (settings.sampleRateSetting != AudioSampleRateSetting.OverrideSampleRate ||
                        settings.sampleRateOverride != 22050)
                    {
                        settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                        settings.sampleRateOverride = 22050;
                        dirty = true;
                    }
                }

                if (!dirty) continue;

                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                changed++;
                EditorUtility.DisplayProgressBar("Ses ayarlari", path, (float)i / guids.Length);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        Debug.Log("[WebGLBuild] Ses ayari degisen dosya: " + changed);
    }
}

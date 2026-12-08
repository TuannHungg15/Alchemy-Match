using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using AlchemyMatch.Game;

[InitializeOnLoad]
public static class AlchemyBuild
{
    static AlchemyBuild()
    {
        EditorApplication.delayCall += AutoEnsureThemeOnce;
    }

    static void AutoEnsureThemeOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (AssetDatabase.LoadAssetAtPath<AlchemyTheme>("Assets/Resources/AlchemyTheme.asset") == null)
        {
            SetupProject();
        }
    }

    [MenuItem("Alchemy Match/1. Chuẩn bị Theme & Cấu hình Project")]
    public static void SetupProject()
    {
        PlayerSettings.companyName = "NguyenTuanHung_B24DCGA066";
        PlayerSettings.productName = "Alchemy Match";
        PlayerSettings.bundleVersion = "2.0";

        // Màn hình dọc chuẩn Mobile trên Android & Desktop
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 560;
        PlayerSettings.defaultScreenHeight = 996;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        // Icon ứng dụng trên màn hình chính Android & Desktop
        Texture2D appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Screenshot 2026-10-08 014533.png");
        if (appIcon == null) appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/unnamed.png");
        if (appIcon != null)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { appIcon }, IconKind.Any);
        }

        string[] texPaths = new string[]
        {
            "Assets/Sprites/Screenshot 2026-10-08 014436.png", // Earth
            "Assets/Sprites/Screenshot 2026-10-08 014458.png", // Water
            "Assets/Sprites/Screenshot 2026-10-08 014510.png", // Fire
            "Assets/Sprites/Screenshot 2026-10-08 014520.png", // Wind
            "Assets/Sprites/Screenshot 2026-10-08 014539.png", // Lightning
            "Assets/Sprites/Screenshot 2026-10-08 014533.png", // Void
            "Assets/Sprites/Screenshot 2026-10-08 031621.png", // Hammer
            "Assets/Sprites/Screenshot 2026-10-08 031632.png", // Swap
            "Assets/Sprites/Screenshot 2026-10-08 031930.png"  // Pause
        };

        foreach (string p in texPaths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti != null && (!ti.isReadable || ti.textureCompression != TextureImporterCompression.Uncompressed))
            {
                ti.isReadable = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        if (!Directory.Exists("Assets/Resources"))
            Directory.CreateDirectory("Assets/Resources");

        string themePath = "Assets/Resources/AlchemyTheme.asset";
        AlchemyTheme theme = AssetDatabase.LoadAssetAtPath<AlchemyTheme>(themePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<AlchemyTheme>();
            AssetDatabase.CreateAsset(theme, themePath);
        }

        theme.gemTextures = new Texture2D[6];
        for (int i = 0; i < 6; i++)
            theme.gemTextures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[i]);

        theme.hammerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[6]);
        theme.swapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[7]);
        theme.pauseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[8]);

        theme.bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Piki - Fancy Park (freetouse.com).mp3");
        theme.clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Pop FX 3-RCM.wav");
        theme.matchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Match FX 6-RCM.wav");
        theme.winClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Celebration FX 3-RCM.wav");
        theme.loseClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fail FX 1-RCM.wav");

        EditorUtility.SetDirty(theme);

        // Sửa danh sách Scene trong Build Settings (loại bỏ các scene GemHunterMatch không tồn tại gây lỗi build!)
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AlchemyBuild] SetupProject hoàn tất!");
    }

    [MenuItem("Alchemy Match/2. Build Windows EXE (Mượt nhất)")]
    public static void BuildWindowsExe()
    {
        SetupProject();

        string outDir = Path.GetFullPath("Builds/Windows");
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-alchemyOut") outDir = args[i + 1];
        if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
        string exePath = Path.Combine(outDir, "AlchemyMatch.exe");

        BuildPlayerOptions opt = new BuildPlayerOptions();
        opt.scenes = new string[] { "Assets/Scenes/SampleScene.unity" };
        opt.locationPathName = exePath;
        opt.target = BuildTarget.StandaloneWindows64;
        opt.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(opt);
        BuildSummary sum = report.summary;
        Debug.Log("[AlchemyBuild] Kết quả Build Windows64: " + sum.result + " | Dung lượng: " + sum.totalSize + " bytes | Lỗi: " + sum.totalErrors);
        if (sum.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("Alchemy Match/3. Build Android APK (Tải về là chạy)")]
    public static void BuildAndroidApk()
    {
        SetupProject();

        // Luôn trỏ tới bộ SDK / NDK / OpenJDK / Gradle nhúng sẵn của Unity Editor
        EditorPrefs.SetBool("SdkUseEmbedded", true);
        EditorPrefs.SetBool("NdkUseEmbedded", true);
        EditorPrefs.SetBool("JdkUseEmbedded", true);
        EditorPrefs.SetBool("GradleUseEmbedded", true);

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nguyentuanhung.alchemymatch");
        PlayerSettings.Android.bundleVersionCode = 2;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
        PlayerSettings.Android.useCustomKeystore = false; // Ký tự động debug keystore chuẩn Android để cài đặt trực tiếp trên mọi máy

        // Hỗ trợ cả ARM64 (điện thoại đời mới) và ARMv7 (máy cũ / giả lập Android)
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle = false; // Xuất thẳng file .APK cài trực tiếp (không xuất .AAB)
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        string outApk = Path.GetFullPath("Builds/Android/AlchemyMatch_Android.apk");
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-alchemyApkOut") outApk = args[i + 1];

        string outDir = Path.GetDirectoryName(outApk);
        if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

        BuildPlayerOptions opt = new BuildPlayerOptions();
        opt.scenes = new string[] { "Assets/Scenes/SampleScene.unity" };
        opt.locationPathName = outApk;
        opt.target = BuildTarget.Android;
        opt.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(opt);
        BuildSummary sum = report.summary;
        Debug.Log("[AlchemyBuild] Kết quả Build Android APK: " + sum.result + " | Dung lượng: " + sum.totalSize + " bytes | Lỗi: " + sum.totalErrors);
        if (sum.result != BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }

    public static void BuildAllDeliverables()
    {
        BuildWindowsExe();
        BuildAndroidApk();
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Client.Editor
{
    // Builds the game to run on its own, off the web (Docs/NativeBuild.md): Windows (x64) into Builds/Windows and
    // Android (an APK) into Builds/Android. The menu's Game > Build Windows / Build Android, or from a command line
    // RunBatchWindows and RunBatchAndroid through -executeMethod, with -customBuildPath for another folder or file.
    // The player settings each needs are set here as the build starts, not kept by hand in ProjectSettings, so the
    // project stays as the setup script leaves it until someone builds.
    //
    // Windows uses Mono: the Windows editor brings what it needs (the "Windows Build Support (Mono)" module comes with
    // it), while IL2CPP would also want the "Windows Build Support (IL2CPP)" module and Visual Studio's C++ tools.
    // Android uses IL2CPP for ARM64, which Google Play requires (Mono builds only the old 32-bit ARM); Unity Hub's
    // "Android Build Support" module brings the SDK, NDK and JDK it needs.
    public static class NativeBuild
    {
        public const string WindowsPath = "Builds/Windows/pray-to.exe";
        public const string AndroidPath = "Builds/Android/pray-to.apk";
        // The app's name on Android (Google Play's id, if it ever goes there; change it before the first upload).
        public const string AndroidId = "com.prayto.game";
        // The run test's own build (SmokeTest.cs): another app beside the game, so it can touch nobody's saves.
        public const string AndroidTestId = "com.prayto.smoketest";
        // Android 8.0: every phone of the last several years, and what Unity 6 supports well.
        const AndroidSdkVersions MinAndroid = AndroidSdkVersions.AndroidApiLevel26;
        // Android 16, which the builds have been made for since 0.190.0. A number of its own rather than the newest SDK
        // that happens to be on the machine: how the phone treats the app goes by it, so it is raised on purpose, once
        // the app was tried with the next one (2026-12-28, Docs/NativeBuild.md).
        const AndroidSdkVersions TargetAndroid = AndroidSdkVersions.AndroidApiLevel36;

        // The same numbers in ProjectSettings (ProjectSetup.SetUp), so that a build made from the editor's own window has
        // them too.
        public static void UseAndroidLevels()
        {
            PlayerSettings.Android.minSdkVersion = MinAndroid;
            PlayerSettings.Android.targetSdkVersion = TargetAndroid;
        }

        [MenuItem("Game/Build Windows")]
        public static void BuildWindowsFromMenu() => FromMenu(BuildWindows(WindowsPath));

        [MenuItem("Game/Build Android")]
        public static void BuildAndroidFromMenu() => FromMenu(BuildAndroid(AndroidPath));

        // Entry points for batch mode. Set the project up first, as the web build does, so a build never runs on a
        // stale scene or sheet list. Exit 0 when built, 1 when the build failed, 2 when the editor lacks the platform's
        // module (Unity Hub > Installs > the editor > Add modules).
        public static void RunBatchWindows() => RunBatch(BuildTarget.StandaloneWindows64, () => BuildWindows(Argument("-customBuildPath") ?? WindowsPath));

        public static void RunBatchAndroid() => RunBatch(BuildTarget.Android, () => BuildAndroid(Argument("-customBuildPath") ?? AndroidPath));

        // The run test's APK (Docs/Playtest.md, 실행 시험): the phones' own build but for playing itself as it starts. ARM
        // like theirs (Unity 6.5 dropped x64 Android), which the emulator's Google APIs images translate.
        public static void RunBatchAndroidTest() => RunBatch(BuildTarget.Android, () => BuildAndroid(Argument("-customBuildPath") ?? AndroidPath, test: true));

        static void RunBatch(BuildTarget target, Func<BuildReport> build)
        {
            try
            {
                if (!Supported(target))
                {
                    Debug.LogError($"Native build: this editor cannot build for {target}. Add its module in Unity Hub (Docs/NativeBuild.md).");
                    EditorApplication.Exit(2);
                    return;
                }
                ProjectSetup.SetUp();
                var report = build();
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void FromMenu(BuildReport report)
        {
            if (report != null && report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(report.summary.outputPath);
        }

        static bool Supported(BuildTarget target) => BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target);

        // A window on the desktop (full screen in a window, its size changeable), Mono, x64.
        public static BuildReport BuildWindows(string path)
        {
            if (!Supported(BuildTarget.StandaloneWindows64))
            {
                Debug.LogError("Native build: add \"Windows Build Support\" in Unity Hub to build for Windows.");
                return null;
            }
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            return Build(path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        }

        // An APK to put on a phone (adb install, or copied over): IL2CPP for ARM64, upright or sideways as the phone is
        // held, drawn under a notch or camera hole too (the screens keep to the safe area themselves, Ui.Inset). Signed
        // with the project's own key when it is there (AndroidSigning), else with the editor's debug key: enough to try
        // on one's own phone, but an APK signed elsewhere will not install over it.
        public static BuildReport BuildAndroid(string path, bool test = false)
        {
            if (!Supported(BuildTarget.Android))
            {
                Debug.LogError("Native build: add \"Android Build Support\" (with the SDK, NDK and OpenJDK) in Unity Hub to build for Android.");
                return null;
            }
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, test ? AndroidTestId : AndroidId);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            UseAndroidLevels();
            // Online play (the relay and the cloud saves) needs the network.
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false;
            // Only for the build: the number and the key's path would otherwise be left changed in ProjectSettings.
            int code = PlayerSettings.Android.bundleVersionCode;
            PlayerSettings.Android.bundleVersionCode = GameVersion.AndroidCode(DateTime.UtcNow);
            try
            {
                using (AndroidSigning.Use()) return Build(path, BuildTarget.Android, BuildOptions.None, test ? new[] { "SMOKE_TEST" } : null);
            }
            finally
            {
                PlayerSettings.Android.bundleVersionCode = code;
                if (test) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
            }
        }

        static BuildReport Build(string path, BuildTarget target, BuildOptions options, string[] defines = null)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No scenes in the build list. Run Game > Set Up Project first.");
            GameVersion.Apply();
            string folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = options,
                extraScriptingDefines = defines ?? Array.Empty<string>(),
            });
            var summary = report.summary;
            Debug.Log($"Native build {PlayerSettings.bundleVersion} ({target}) {summary.result} at {path}: {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalErrors} errors, took {summary.totalTime}");
            return report;
        }

        // The value after a command line flag, or null.
        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}

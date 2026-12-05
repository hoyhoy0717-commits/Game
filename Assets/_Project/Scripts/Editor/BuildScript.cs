using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MagicalGirlDefense.EditorTools
{
    /// <summary>
    /// 모바일 빌드 원클릭.
    ///  - Tools > MagicalGirl > Build Android APK          : APK 파일 생성 (Builds/Android)
    ///  - Tools > MagicalGirl > Build And Run on Android   : USB로 연결된 폰에 바로 설치·실행
    /// 필요: Unity Hub에서 Android Build Support (OpenJDK, SDK & NDK) 모듈 설치.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/_Project/Scenes/Main.unity";
        const string ApkPath = "Builds/Android/MagicalGirlDefense.apk";
        const string BundleId = "com.magicalgirl.randomdefense";

        [MenuItem("Tools/MagicalGirl/Build Android APK")]
        public static void BuildAndroid() => Build(false);

        [MenuItem("Tools/MagicalGirl/Build And Run on Android")]
        public static void BuildAndRunAndroid() => Build(true);

        static void Build(bool run)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CharacterCsvImporter.ImportAll();   // 최신 CSV → GameDatabase
            EnsureMainScene();
            ConfigurePlayer();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Build] 성공: {ApkPath} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalTime:mm\\:ss})");
                if (!run) EditorUtility.RevealInFinder(ApkPath);
            }
            else
            {
                Debug.LogError($"[Build] 실패: {summary.result}, 오류 {summary.totalErrors}개 — Console 확인");
            }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "MagicalGirl";
            PlayerSettings.productName = "마법소녀 랜덤디펜스";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            // 가로 화면 (좌/우 회전만 허용)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = false; // 테스트용 APK (스토어 출시는 AAB)
        }

        /// <summary>빈 씬 하나만 있으면 됨 (Bootstrap이 Play 시 게임을 자동 생성).</summary>
        static void EnsureMainScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}

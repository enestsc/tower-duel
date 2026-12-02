using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TowerDuel.Editor
{
    public static class BattleSceneSetup
    {
        private const string ScenePath = "Assets/TowerDuel/Scenes/Battle.unity";

        [MenuItem("Tools/TowerDuel/Create or Open Battle Scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateOrOpenScene();
        }

        // CLI entry point: no dialogs, suitable for the installed editor's real compiler.
        public static void ValidateBatch()
        {
            CreateOrOpenScene();
            var battle = new Simulation.BattleSimulation(1, false);
            if (!battle.TryDeploy(Simulation.Side.Player, 1, 40))
                throw new System.InvalidOperationException("Deployment smoke check failed.");
            for (int i = 0; i < 100; i++) battle.Tick(.05f);
            if (battle.Units.Count == 0 || battle.Units[0].Position <= 40)
                throw new System.InvalidOperationException("Movement smoke check failed.");
            Debug.Log("TOWERDUEL_VALIDATION_PASS: Unity compiled scripts, created the battle scene and ran a simulation smoke check.");
            AssetDatabase.SaveAssets();
        }

        public static void BuildPortfolioPlayer()
        {
            CreateOrOpenScene();
            Directory.CreateDirectory("Builds/Portfolio");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Portfolio/TowerDuel.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.InvalidOperationException("Portfolio player build failed: " + report.summary.result);
            Debug.Log("TOWERDUEL_PLAYER_BUILD_PASS");
        }

        private static void CreateOrOpenScene()
        {
            PlayerSettings.productName = "TowerDuel";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                EnsureBuildScene();
                return;
            }
            Directory.CreateDirectory("Assets/TowerDuel/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("TowerDuel").AddComponent<BattleGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScene();
            AssetDatabase.Refresh();
            Selection.activeGameObject = GameObject.Find("TowerDuel");
        }

        private static void EnsureBuildScene()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int existing = scenes.FindIndex(scene => scene.path == ScenePath);
            if (existing >= 0) scenes[existing].enabled = true;
            else scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

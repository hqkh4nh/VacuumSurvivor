#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace VacuumSurvivor.EditorTools
{
    /// Forces Play Mode in the Editor to start from MainMenu.unity unless toggled off for quick
    /// scene debugging or while Unity Test Framework is running tests.
    [InitializeOnLoad]
    public static class BootFromMainMenu
    {
        const string PrefKey = "VacuumSurvivor.BootFromMainMenu";
        const string TestRunKey = "VacuumSurvivor.TestRunActive";
        const string MenuPath = "VacuumSurvivor/Boot From MainMenu";
        const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        static readonly TestRunGuard Guard = new TestRunGuard();

        static BootFromMainMenu()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(Guard);
            EditorApplication.delayCall += Apply;
        }

        static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
        }

        [MenuItem(MenuPath, true)]
        static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
                return;
            if (!Enabled || SessionState.GetBool(TestRunKey, false))
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }

        sealed class TestRunGuard : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                SessionState.SetBool(TestRunKey, true);
                EditorSceneManager.playModeStartScene = null;
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                SessionState.SetBool(TestRunKey, false);
                EditorApplication.delayCall += Apply;
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
#endif

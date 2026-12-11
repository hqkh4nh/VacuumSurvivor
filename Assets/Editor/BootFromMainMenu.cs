#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

namespace VacuumSurvivor.EditorTools
{
    /// Forces Play Mode in the Editor to start from MainMenu.unity unless toggled off for quick
    /// scene debugging.
    [InitializeOnLoad]
    public static class BootFromMainMenu
    {
        const string PrefKey = "VacuumSurvivor.BootFromMainMenu";
        const string MenuPath = "VacuumSurvivor/Boot From MainMenu";
        const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        static BootFromMainMenu()
        {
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
            if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.Application.isBatchMode)
                return;
            if (!Enabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            if (scene != null) EditorSceneManager.playModeStartScene = scene;
        }
    }
}
#endif

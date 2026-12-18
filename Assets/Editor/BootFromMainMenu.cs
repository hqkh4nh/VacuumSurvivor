#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace VacuumSurvivor.EditorTools
{
    /// Chỉ chạy trong Unity Editor. Khi bấm Play, ưu tiên mở MainMenu dù đang chỉnh scene Game.
    /// Có thể tắt tùy chọn khi cần thử riêng scene hiện tại.
    [InitializeOnLoad]
    public static class BootFromMainMenu
    {
        const string PrefKey = "VacuumSurvivor.BootFromMainMenu";
        const string TestRunKey = "VacuumSurvivor.TestRunActive";
        const string MenuPath = "VacuumSurvivor/Boot From MainMenu";
        const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        static readonly TestRunGuard Guard = new TestRunGuard();

        // Trình khởi tạo static đăng ký với Test Runner để tạm bỏ ép mở menu trong lúc chạy kiểm thử.
        static BootFromMainMenu()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(Guard);
            EditorApplication.delayCall += Apply;
        }

        // EditorPrefs lưu lựa chọn trên máy người dùng. Lần đầu chưa có giá trị thì mặc định bật.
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

        // Unity gọi hàm kiểm tra menu để cập nhật dấu chọn bên cạnh lệnh.
        [MenuItem(MenuPath, true)]
        static bool ValidateToggle()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        // playModeStartScene chỉ định scene mở khi Play trong Editor. Thứ tự scene trong bản build do VSBuild thiết lập.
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

        // Gỡ scene khởi động khi bắt đầu chạy test và hẹn đặt lại ở lượt cập nhật Editor sau khi chạy xong.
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

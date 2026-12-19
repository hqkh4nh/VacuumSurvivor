#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace VacuumSurvivor.EditorTools
{
    /// <summary>
    /// Chỉ chạy trong Unity Editor. Khi bấm Play, ưu tiên mở MainMenu dù đang chỉnh scene Game.
    /// Có thể tắt bằng lệnh Boot From MainMenu để thử scene hiện tại.
    /// [InitializeOnLoad] gọi hàm khởi tạo static khi mở Editor hoặc khi Unity nạp lại mã sau biên dịch.
    /// </summary>
    [InitializeOnLoad]
    public static class BootFromMainMenu
    {
        const string PrefKey = "VacuumSurvivor.BootFromMainMenu";  // Khóa lưu tùy chọn của Editor trên máy.
        const string TestRunKey = "VacuumSurvivor.TestRunActive";  // Cờ của phiên Editor hiện tại, vẫn còn khi nạp lại mã.
        const string MenuPath = "VacuumSurvivor/Boot From MainMenu";  // Đường dẫn lệnh bật hoặc tắt trong thanh menu.
        const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";  // Đường dẫn tính từ thư mục gốc dự án.

        static readonly TestRunGuard Guard = new TestRunGuard();  // Cùng một đối tượng nhận sự kiện đầu và cuối đợt test.

        // Trình khởi tạo static đăng ký với Test Runner để tạm bỏ ép mở menu trong lúc chạy kiểm thử.
        static BootFromMainMenu()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(Guard);
            // delayCall đợi Inspector cập nhật xong rồi mới tìm scene trong Editor.
            EditorApplication.delayCall += Apply;
        }

        // EditorPrefs lưu lựa chọn trên máy người dùng. Lần đầu chưa có giá trị thì mặc định bật.
        static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        // Lệnh đổi tùy chọn rồi áp dụng ngay, không cần sửa thứ tự scene trong Build Profiles.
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

        // playModeStartScene chỉ định scene mở khi Play trong Editor.
        // Trong bản build, scene được bật đầu tiên trong danh sách Build Profiles sẽ chạy trước.
        public static void Apply()
        {
            // Tránh đổi scene khi đang chơi, chuẩn bị chuyển chế độ hoặc chạy Unity tự động ở batch mode.
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
                return;
            if (!Enabled || SessionState.GetBool(TestRunKey, false))
            {
                // null gỡ chỉ định scene khởi động, để Editor hoặc Test Runner tự chọn scene phù hợp.
                EditorSceneManager.playModeStartScene = null;
                return;
            }
            // LoadAssetAtPath lấy tham chiếu SceneAsset. Scene đang mở để chỉnh sửa vẫn giữ nguyên.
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
                // Đợi Test Runner kết thúc thao tác với scene rồi
                // áp dụng lại lựa chọn đang lưu trong EditorPrefs.
                SessionState.SetBool(TestRunKey, false);
                EditorApplication.delayCall += Apply;
            }

            // ICallbacks yêu cầu hai hàm này.
            // Chỉ cần đổi scene một lần cho cả đợt nên bỏ qua từng ca riêng lẻ.
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
#endif

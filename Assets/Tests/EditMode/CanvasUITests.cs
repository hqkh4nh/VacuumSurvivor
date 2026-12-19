using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VacuumSurvivor;

// Chạy trong Unity qua Window → General → Test Runner → EditMode. Nhóm này kiểm tra các liên kết đã lưu trên
// prefab và scene. Mỗi [TestCase] là một lần chạy với bộ tham số riêng.
public class CanvasUITests
{
    // NUnit chạy cùng hàm năm lần. name vừa là tên file prefab,
    // vừa là tên component điều khiển trên đối tượng gốc.
    [TestCase("MainMenuScreen")]
    [TestCase("HUD")]
    [TestCase("LevelUpPanel")]
    [TestCase("LevelBanner")]
    [TestCase("EndScreen")]
    public void Authored_UI_prefabs_have_assigned_controller_references(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + name + ".prefab");
        Assert.That(prefab, Is.Not.Null);
        var controller = prefab.GetComponent(name);
        Assert.That(controller, Is.Not.Null);
        // Duyệt các trường Unity hiển thị trong Inspector, kể cả trường con.
        // Chỉ kiểm tra kiểu tham chiếu đối tượng.
        // Nếu ô nào bị bỏ trống, propertyPath cho biết đường dẫn tới chính trường đó.
        var property = new SerializedObject(controller).GetIterator();
        while (property.NextVisible(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference)
                Assert.That(property.objectReferenceValue, Is.Not.Null, name + "." + property.propertyPath);
    }

    // Chữ phải nằm trong nhóm bubble để cùng ẩn hiện. alpha = 0 chỉ làm trong suốt,
    // nên còn phải kiểm tra blocksRaycasts = false để lời thoại không chặn thao tác.
    [Test]
    public void Story_caption_is_wired_and_cannot_block_input()
    {
        var banner = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelBanner.prefab");
        var presenter = new SerializedObject(banner.GetComponent<StoryPresenter>());
        var bubble = (CanvasGroup)presenter.FindProperty("bubble").objectReferenceValue;
        var caption = (Component)presenter.FindProperty("caption").objectReferenceValue;
        Assert.That(caption.transform.IsChildOf(bubble.transform), Is.True);
        Assert.That(bubble.blocksRaycasts, Is.False);
        Assert.That(bubble.alpha, Is.Zero);
    }

    // Tìm cả đối tượng đang tắt bằng tham số true. Robot ngủ trong bếp cần có sprite
    // và chỉ đóng vai trò trang trí, không được mang collider hay logic kẻ địch.
    [Test]
    public void Parked_vacuum_is_scenery_only()
    {
        var kitchen = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Maps/Rooms/Kitchen.prefab");
        var parked = kitchen.GetComponentInChildren<SleepingVacuum>(true);
        Assert.That(parked.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
        Assert.That(parked.GetComponentInChildren<Collider2D>(), Is.Null);
        Assert.That(parked.GetComponentInChildren<EnemyBase>(), Is.Null);
    }

    // Số nút và hành động On Click đã lưu phải đúng thì menu, bảng nâng cấp và màn kết quả mới dùng được.
    [TestCase("MainMenuScreen", 6)]
    [TestCase("LevelUpPanel", 3)]
    [TestCase("EndScreen", 2)]
    public void Authored_buttons_have_persistent_controller_actions(string name, int expectedCount)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/" + name + ".prefab");
        // expectedCount là số nút dự kiến theo prefab. count đếm Button thực tế, kể cả trong bảng con đang ẩn.
        int count = 0;
        foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component.GetType().FullName != "UnityEngine.UI.Button") continue;
            count++;
            // calls là danh sách hành động On Click lưu trong prefab.
            // Mỗi nút ở đây phải có đúng một hành động.
            var calls = new SerializedObject(component).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            Assert.That(calls.arraySize, Is.EqualTo(1));
            var call = calls.GetArrayElementAtIndex(0);
            // target là component nhận sự kiện, method là tên hàm đã lưu.
            // Kiểm tra cả hai để bắt lỗi đổi tên hàm mà quên nối lại trong Inspector.
            var target = call.FindPropertyRelative("m_Target").objectReferenceValue;
            string method = call.FindPropertyRelative("m_MethodName").stringValue;
            Assert.That(target, Is.Not.Null);
            Assert.That(target.GetType().GetMethod(method), Is.Not.Null, name + "." + method);
        }
        Assert.That(count, Is.EqualTo(expectedCount));
    }

    // Cho ít lựa chọn hơn số ô để thử ẩn thẻ thừa và đảm bảo chọn một lần chỉ gọi hàm xử lý một lần.
    [Test]
    public void Upgrade_choice_uses_existing_cards_hides_unavailable_cards_and_calls_back_once()
    {
        // Mở bản nội dung để có thể gọi Show và Choose mà không ghi đè asset. option là thẻ giả duy nhất.
        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/LevelUpPanel.prefab");
        var option = ScriptableObject.CreateInstance<UpgradeData>();
        float originalScale = Time.timeScale;
        try
        {
            var panel = root.GetComponent<LevelUpPanel>();
            // Đếm cả con đang ẩn để việc bật hoặc tắt thẻ không làm sai số lượng.
            // picked = -1 nghĩa là chưa chọn, calls đếm số lần hàm nhận kết quả được gọi.
            int childCount = root.GetComponentsInChildren<Transform>(true).Length;
            int picked = -1;
            int calls = 0;
            panel.Show(new[] { option }, index => { picked = index; calls++; });
            Assert.That(panel.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(GameManager.AcceptsPlayerInput, Is.False);

            // Chỉ có thẻ số 0 hợp lệ. Thử chọn ô 2 bị ẩn,
            // sau đó bấm ô 0 hai lần để bắt lỗi nhận nâng cấp trùng.
            panel.Choose(2);
            Assert.That(calls, Is.Zero);
            panel.Choose(0);
            panel.Choose(0);
            Assert.That(picked, Is.Zero);
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(panel.IsOpen, Is.False);
            Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(childCount));
        }
        // Dù một kiểm tra thất bại, vẫn phải trả lại tốc độ game
        // và giải phóng cả dữ liệu giả lẫn bản prefab đã mở.
        finally
        {
            Time.timeScale = originalScale;
            Object.DestroyImmediate(option);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Mở Game ở chế độ xem thử để kiểm tra liên kết lưu trong scene mà vẫn giữ scene đang chỉnh trong Editor.
    [Test]
    public void Game_scene_keeps_the_upgrade_manager_connected_to_the_authored_panel()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Game.unity");
        try
        {
            UpgradeManager manager = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<UpgradeManager>(true);
                if (candidate != null) manager = candidate;
            }
            Assert.That(manager, Is.Not.Null);
            // panel phải nằm trong scene vừa mở và truy được prefab nguồn. Như vậy test phát hiện cả trường
            // hợp gán nhầm file prefab trực tiếp thay cho đối tượng trong scene.
            var panel = new SerializedObject(manager).FindProperty("panel").objectReferenceValue as LevelUpPanel;
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.gameObject.scene, Is.EqualTo(scene));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(panel), Is.Not.Null);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}

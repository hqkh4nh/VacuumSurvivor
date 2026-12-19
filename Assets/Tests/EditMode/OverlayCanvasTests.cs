using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VacuumSurvivor;

// Kiểm tra các đối tượng có sẵn trên Canvas và phản ứng của chúng khi trạng thái trận thay đổi.
public class OverlayCanvasTests
{
    const string Prefab = "Assets/Prefabs/UI/HUD.prefab";  // Nguồn của cả bảng Pause và chỉ báo trong trận.
    // Dùng khi test cần thay camera mà GameplayOverlay đã lưu trong trường private.
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    // Tìm component theo tên và báo lỗi ngay nếu bản HUD này thiếu bộ điều khiển.
    static Component Overlay(GameObject root)
    {
        var overlay = root.GetComponent("GameplayOverlay");
        Assert.That(overlay, Is.Not.Null, "HUD must contain its authored overlay controller.");
        return overlay;
    }

    // T là kiểu đối tượng mong muốn, ví dụ Image hay Slider. field là tên trường được lưu trên component.
    // Kiểm tra riêng sự tồn tại của trường và tham chiếu trong trường để dễ xác định chỗ nối sai.
    static T Reference<T>(Component controller, string field) where T : Object
    {
        var property = new SerializedObject(controller).FindProperty(field);
        Assert.That(property, Is.Not.Null, field);
        Assert.That(property.objectReferenceValue, Is.Not.Null, field);
        return property.objectReferenceValue as T;
    }

    // Gọi hàm theo tên với số đối số tùy ý. Dùng được cho cả hàm công khai lẫn hàm vòng đời Unity.
    static object Call(Component component, string method, params object[] args) =>
        component.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(component, args);

    // Hai bảng phụ cần được gắn sẵn và ẩn lúc bắt đầu. Đọc prefab trực tiếp vì ca này chỉ xem cấu hình.
    [Test]
    public void HUD_contains_authored_pause_marker_and_boss_damage_trail()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var overlay = Overlay(root);
        Assert.That(Reference<GameObject>(overlay, "pause").activeSelf, Is.False);
        Assert.That(Reference<RectTransform>(overlay, "marker").gameObject.activeSelf, Is.False);
        foreach (string field in new[] { "pauseCard", "resume", "volume", "arrow", "dockIcon" })
            Reference<Object>(overlay, field);
        var hud = root.GetComponent<HUD>();
        // main hiển thị máu thật. trail nằm cùng cha nhưng đứng trước trong
        // Hierarchy để Canvas vẽ nó ở phía sau, chỉ lộ ra khi thanh chính ngắn lại.
        var main = Reference<Image>(hud, "bossFill");
        var trail = Reference<Image>(hud, "bossDamageTrail");
        Assert.That(trail.transform.parent, Is.SameAs(main.transform.parent));
        Assert.That(trail.transform.GetSiblingIndex(), Is.LessThan(main.transform.GetSiblingIndex()));
    }

    // So sánh số đối tượng để phát hiện HUD tự tạo thêm giao diện khi khởi tạo.
    [Test]
    public void HUD_initialization_uses_existing_UI_objects()
    {
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        // Awake có thể đọc âm lượng đã lưu và thay đổi AudioListener toàn game.
        // Giữ giá trị gốc để phục hồi trong finally.
        float volume = AudioListener.volume;
        try
        {
            // Đếm cả các con đang ẩn trước khi mô phỏng các hàm khởi tạo.
            // Bật một bảng có sẵn không được làm số Transform tăng.
            int before = root.GetComponentsInChildren<Transform>(true).Length;
            Call(root.GetComponent<HUD>(), "Awake");
            Call(root.GetComponent<HUD>(), "Start");
            var overlay = Overlay(root);
            Call(overlay, "Awake");
            Call(overlay, "LateUpdate");
            Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(before));
            Assert.That(root.GetComponents<Component>().Length, Is.GreaterThan(0));
        }
        finally { AudioListener.volume = volume; PrefabUtility.UnloadPrefabContents(root); }
    }

    // Kiểm tra liên kết sự kiện đã lưu trong prefab.
    // Chỉ đếm ba nút trong bảng Pause, không tính nút mở bảng trên HUD.
    [Test]
    public void Pause_buttons_and_volume_slider_have_persistent_controller_actions()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var overlay = Overlay(root);
        var pause = Reference<GameObject>(overlay, "pause");
        var buttons = pause.GetComponentsInChildren<Button>(true);
        Assert.That(buttons.Length, Is.EqualTo(3));
        foreach (var button in buttons)
        {
            Assert.That(button.onClick.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(button.onClick.GetPersistentTarget(0), Is.SameAs(overlay));
            Assert.That(overlay.GetType().GetMethod(button.onClick.GetPersistentMethodName(0)), Is.Not.Null);
            // Mỗi nút gọi một hàm trên overlay. Chế độ Void quy định Unity gọi hàm không có đối số.
            var call = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls").GetArrayElementAtIndex(0);
            Assert.That(call.FindPropertyRelative("m_Mode").intValue, Is.EqualTo((int)UnityEngine.Events.PersistentListenerMode.Void));
        }
        // Thanh trượt dùng thang 0 đến 1 và gửi giá trị mới vào đúng SetVolume trên cùng component.
        var slider = Reference<Slider>(overlay, "volume");
        Assert.That(slider.minValue, Is.Zero);
        Assert.That(slider.maxValue, Is.EqualTo(1f));
        Assert.That(slider.onValueChanged.GetPersistentEventCount(), Is.EqualTo(1));
        Assert.That(slider.onValueChanged.GetPersistentTarget(0), Is.SameAs(overlay));
        Assert.That(slider.onValueChanged.GetPersistentMethodName(0), Is.EqualTo("SetVolume"));
    }

    // Thử hành động thực của nút và thanh âm lượng sau khi đã kiểm tra liên kết trên prefab.
    [Test]
    public void Authored_pause_and_volume_controls_preserve_their_behavior()
    {
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        var managerObject = new GameObject("Pause behavior test");
        // Thay tạm GameManager.Instance để các hàm static như
        // AcceptsPlayerInput đọc trạng thái của ván giả lập.
        var instanceField = typeof(GameManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        object originalManager = instanceField.GetValue(null);
        float timeScale = Time.timeScale, audio = AudioListener.volume;
        // hadVolume phân biệt chưa từng lưu với đã lưu mức 0 (tắt tiếng).
        // Cuối test phải trả lại đúng cả hai trường hợp.
        const string key = "VacuumSurvivor.MasterVolume";
        bool hadVolume = PlayerPrefs.HasKey(key);
        float savedVolume = PlayerPrefs.GetFloat(key);
        try
        {
            var manager = managerObject.AddComponent<GameManager>();
            instanceField.SetValue(null, manager);
            Time.timeScale = 1f;
            var overlay = Overlay(root);
            Call(overlay, "Awake");
            // TogglePause đổi trạng thái game.
            // Gọi LateUpdate để giao diện kịp phản ánh thay đổi trước khi đọc bảng.
            manager.TogglePause();
            Call(overlay, "LateUpdate");
            Assert.That(Reference<GameObject>(overlay, "pause").activeSelf, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(GameManager.IsPlaying, Is.False);
            Assert.That(GameManager.AcceptsPlayerInput, Is.False);
            // Resume cần mở lại điều khiển và ẩn bảng.
            // Chỉ kiểm tra timeScale chưa đủ để biết người chơi có thể di chuyển.
            Call(overlay, "Resume");
            Call(overlay, "LateUpdate");
            Assert.That(manager.Current, Is.EqualTo(GameManager.State.Playing));
            Assert.That(GameManager.AcceptsPlayerInput, Is.True);
            Assert.That(Reference<GameObject>(overlay, "pause").activeSelf, Is.False);
            // Mức 0,37 phải khớp ở bốn nơi gồm âm thanh đang phát,
            // PlayerPrefs, nút trượt và chuỗi 37% trên nhãn.
            Call(overlay, "SetVolume", 0.37f);
            Assert.That(AudioListener.volume, Is.EqualTo(0.37f).Within(0.001f));
            Assert.That(PlayerPrefs.GetFloat(key), Is.EqualTo(0.37f).Within(0.001f));
            Assert.That(Reference<Slider>(overlay, "volume").value, Is.EqualTo(0.37f).Within(0.001f));
            Assert.That(Reference<Text>(overlay, "volumeValue").text, Is.EqualTo("37%"));
        }
        // Trả singleton, thời gian, âm lượng và cấu hình đã lưu
        // về trạng thái trước test, kể cả khi Assert thất bại.
        finally
        {
            instanceField.SetValue(null, originalManager);
            Time.timeScale = timeScale;
            AudioListener.volume = audio;
            if (hadVolume) PlayerPrefs.SetFloat(key, savedVolume); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Object.DestroyImmediate(managerObject);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Đặt đế ngoài rồi trong khung nhìn để kiểm tra cả hướng mũi tên lẫn điều kiện ẩn.
    [Test]
    public void Authored_dock_marker_points_to_offscreen_dock_and_hides_onscreen()
    {
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        var cameraObject = new GameObject("Dock marker camera");
        var dock = new GameObject("Dock marker target");
        float volume = AudioListener.volume;
        try
        {
            // Dùng khung HUD 1280 × 720 cố định và camera riêng để chủ động đặt đế trong hoặc ngoài vùng nhìn.
            ((RectTransform)root.transform).sizeDelta = new Vector2(1280, 720);
            var overlay = Overlay(root);
            Call(overlay, "Awake");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0, 0, -10);
            overlay.GetType().GetField("worldCamera", Private).SetValue(overlay, camera);
            var renderer = dock.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Pickups/ChargingDock.prefab").GetComponent<SpriteRenderer>().sprite;
            // Đế ở xa về bên phải. Tọa độ X của chỉ báo phải dương
            // và tối đa 1280/2 − 95 = 545, cho phép sai số 0,01.
            // Ảnh trên chỉ báo phải lấy từ đúng SpriteRenderer của đế.
            dock.transform.position = new Vector3(30, 0, 0);
            Assert.That(Call(overlay, "PlaceMarker", dock.transform), Is.EqualTo(true));
            Assert.That(Reference<RectTransform>(overlay, "marker").anchoredPosition.x, Is.InRange(0.01f, 545.01f));
            Assert.That(Reference<Image>(overlay, "dockIcon").sprite, Is.SameAs(renderer.sprite));
            // Đưa đế về tâm vùng nhìn. PlaceMarker trả false để hàm gọi biết cần ẩn chỉ báo.
            dock.transform.position = Vector3.zero;
            Assert.That(Call(overlay, "PlaceMarker", dock.transform), Is.EqualTo(false));
        }
        finally
        {
            AudioListener.volume = volume;
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(dock);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Ngay sau khi trúng đòn, lớp máu phụ phải còn dài hơn thanh máu chính mà không tạo thêm bản sao.
    [Test]
    public void Authored_boss_damage_trail_shows_recent_damage_without_cloning_UI()
    {
        var root = PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var hud = root.GetComponent<HUD>();
            int count = root.GetComponentsInChildren<Transform>(true).Length;
            Call(hud, "Awake");
            // Máu từ 100 xuống 70. Ngay ở lần nhận sát thương, thanh chính còn 70% còn lớp phía sau giữ 100%.
            // Chênh lệch 30% là phần máu vừa mất. anchorMax.x biểu diễn tỉ lệ chiều rộng của từng lớp.
            Call(hud, "OnBossSpawned", 100f);
            Call(hud, "OnBossHealth", 70f, 100f);
            Assert.That(Reference<Image>(hud, "bossFill").rectTransform.anchorMax.x, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(Reference<Image>(hud, "bossDamageTrail").rectTransform.anchorMax.x, Is.EqualTo(1f));
            Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
            // Khi máu về 0, ẩn cả cụm thanh máu để lớp phụ cũng biến mất.
            Call(hud, "OnBossHealth", 0f, 100f);
            Assert.That(Reference<GameObject>(hud, "bossBar").activeSelf, Is.False);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}

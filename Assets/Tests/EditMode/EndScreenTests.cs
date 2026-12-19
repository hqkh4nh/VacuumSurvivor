using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VacuumSurvivor;

// Dùng prefab kết quả thật với số liệu giả lập để thử cả
// thắng và thua trong EditMode, không cần chơi hết trận.
public class EndScreenTests
{
    // Tìm thành viên không công khai trên một đối tượng cụ thể bằng cách kết hợp hai cờ Instance và NonPublic.
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    // Điểm gốc là 34 × 10 + 14 × 5 + 123 × 2 = 656. Thắng cộng 5.000 nên cùng dữ liệu sẽ hiện 5,656.
    [TestCase(true, "NHÀ SẠCH BONG!", "5,656")]
    [TestCase(false, "HẾT PIN RỒI!", "656")]
    public void Outcome_displays_final_snapshot_while_paused_without_building_UI(bool won, string title, string expectedScore)
    {
        // won chọn nhánh xử lý thắng hoặc thua. title và expectedScore là hai chuỗi mong đợi trên giao diện.
        var prefab = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/EndScreen.prefab");
        var trackerObject = new GameObject("End screen stats test");
        // EventSystem nhận lựa chọn nút.
        // Giữ hệ thống đang dùng để trả lại sau khi thử điều hướng trên màn kết quả.
        var previousEvents = EventSystem.current;
        var eventsObject = new GameObject("End screen input test", typeof(EventSystem));
        // C# sinh trường lưu giá trị cho thuộc tính tự động Instance.
        // Reflection cho phép lấy trường đó theo tên.
        // Instance là static nên GetValue và SetValue dùng null ở vị
        // trí đối tượng, khác với Last và Level của từng tracker.
        var singleton = typeof(RunTracker).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        var originalTracker = singleton.GetValue(null);
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        float originalTimeScale = Time.timeScale;
        try
        {
            // Chốt cách định dạng số theo en-US để dấu phân cách hàng nghìn không phụ thuộc máy chạy test.
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            // Chủ động kích hoạt EventSystem trong EditMode để có thể kiểm tra nút đang nhận lựa chọn.
            typeof(EventSystem).GetMethod("OnEnable", Private).Invoke(eventsObject.GetComponent<EventSystem>(), null);
            EventSystem.current = eventsObject.GetComponent<EventSystem>();
            var tracker = trackerObject.AddComponent<RunTracker>();
            singleton.SetValue(null, tracker);
            // Gán trực tiếp kết quả cuối lượt để kiểm tra phần hiển thị độc lập với việc lưu bảng điểm.
            typeof(RunTracker).GetField("<Last>k__BackingField", Private).SetValue(tracker,
                new RunStats { seconds = 123, kills = 14, dust = 34 });
            typeof(RunTracker).GetField("<Level>k__BackingField", Private).SetValue(tracker, 7);
            var screen = prefab.GetComponent<EndScreen>();
            // Đếm cả đối tượng đang ẩn rồi gọi hàm nhận kết quả khi thời gian đã dừng như trong game.
            int count = prefab.GetComponentsInChildren<Transform>(true).Length;
            Time.timeScale = 0f;
            // Gọi thẳng hàm xử lý mà sự kiện cuối ván sẽ kích hoạt, chọn OnWon hoặc OnLost tùy ca kiểm thử.
            typeof(EndScreen).GetMethod(won ? "OnWon" : "OnLost", Private).Invoke(screen, null);

            // Label tìm Text qua tên trường trên component.
            // 123 giây thành 02:03, còn 34 đơn vị bụi × 12 g thành 408 g.
            var so = new SerializedObject(screen);
            Text Label(string field) => (Text)so.FindProperty(field).objectReferenceValue;
            Assert.That(Label("message").text, Is.EqualTo(title));
            Assert.That(Label("statScore").text, Is.EqualTo(expectedScore));
            Assert.That(Label("statTime").text, Is.EqualTo("02:03"));
            Assert.That(Label("statDust").text, Is.EqualTo("408 g"));
            Assert.That(Label("statKills").text, Is.EqualTo("14"));
            Assert.That(Label("statLevel").text, Is.EqualTo("Cấp 7"));
            var emblem = (Image)so.FindProperty("emblemImage").objectReferenceValue;
            Assert.That(emblem.sprite, Is.Not.Null);
            // Số Transform phải giữ nguyên khi mở bảng.
            // Kiểm tra thêm game vẫn dừng và nút đang được chọn có thể nhìn thấy.
            Assert.That(prefab.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
            Assert.That(Time.timeScale, Is.Zero);
            // Khi mở màn kết quả, nút đầu tiên phải hiện và được chọn để người chơi có thể dùng bàn phím.
            var button = prefab.GetComponentInChildren<Button>();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(button.gameObject));
            Assert.That(button.gameObject.activeInHierarchy, Is.True);
        }
        // finally khôi phục thời gian, định dạng số, EventSystem và tracker ngay cả khi có Assert thất bại.
        finally
        {
            singleton.SetValue(null, originalTracker);
            Time.timeScale = originalTimeScale;
            System.Globalization.CultureInfo.CurrentCulture = originalCulture;
            typeof(EventSystem).GetMethod("OnDisable", Private).Invoke(eventsObject.GetComponent<EventSystem>(), null);
            Object.DestroyImmediate(eventsObject);
            if (previousEvents != null) EventSystem.current = previousEvents;
            Object.DestroyImmediate(trackerObject);
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }
}

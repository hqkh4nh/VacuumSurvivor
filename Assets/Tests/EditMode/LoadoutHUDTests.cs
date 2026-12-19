using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VacuumSurvivor;

// Tách kiểm tra phần hiển thị khỏi thao tác chơi bằng cách gán dữ liệu và gọi hàm cập nhật qua reflection.
public class LoadoutHUDTests
{
    const string PrefabPath = "Assets/Prefabs/UI/HUD.prefab";  // Dùng chung prefab thực cho tất cả các ca.
    // Kết hợp cờ Instance và NonPublic để truy cập các thành viên ẩn của đối tượng thử nghiệm.
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    // Set gán một trường theo tên. Call gọi phương thức không tham số. Hai hàm này dùng reflection để mô
    // phỏng vòng đời Unity trong EditMode mà vẫn giữ nguyên mức truy cập của mã game.
    static void Set(object target, string field, object value) =>
        target.GetType().GetField(field, Private).SetValue(target, value);

    static void Call(object target, string method) =>
        target.GetType().GetMethod(method, Private).Invoke(target, null);

    // Pin rất thấp vẫn hiện 1%. Đúng 45/150 là 30% nên không hiện cảnh báo pin yếu.
    [TestCase(15f, 100f, "PIN YẾU · 15%")]
    [TestCase(0.1f, 100f, "PIN YẾU · 1%")]
    [TestCase(45f, 150f, "PIN 30%")]
    [TestCase(150f, 150f, "PIN 100%")]
    public void HUD_shows_whole_percentages_and_warns_below_thirty(float charge, float max, string expected)
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var hud = root.GetComponent<HUD>();
            // Mô phỏng sự kiện pin với charge là lượng hiện có, max là dung lượng tối đa.
            // Đọc đúng Text mà HUD đã được nối trong prefab rồi đối chiếu cả nhãn lẫn phần trăm.
            typeof(HUD).GetMethod("OnBattery", Private).Invoke(hud, new object[] { charge, max });
            var label = (Text)new SerializedObject(hud).FindProperty("batteryLabel").objectReferenceValue;
            Assert.That(label.text, Is.EqualTo(expected));
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // HUD có ba tham chiếu kỹ năng riêng. Sáu ô trang bị thuộc mảng slots của EquipmentBarView.
    // Kiểm tra luôn bảng cũ WeaponsPlate đã được gỡ để hai cách hiển thị không xuất hiện cùng lúc.
    [Test]
    public void HUD_wires_skill_slots_and_six_equipment_slots()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var hud = root.GetComponent<HUD>();
            Assert.That(hud, Is.Not.Null);
            var so = new SerializedObject(hud);
            Assert.That(so.FindProperty("waterSkillSlot").objectReferenceValue, Is.Not.Null);
            Assert.That(so.FindProperty("dashSkillSlot").objectReferenceValue, Is.Not.Null);
            Assert.That(so.FindProperty("magnetSkillSlot").objectReferenceValue, Is.Not.Null);
            var equip = (EquipmentBarView)so.FindProperty("equipmentBar").objectReferenceValue;
            Assert.That(equip, Is.Not.Null);
            Assert.That(new SerializedObject(equip).FindProperty("slots").arraySize, Is.EqualTo(6));
            Assert.That(equip.gameObject.activeInHierarchy, Is.True);
            Assert.That(root.transform.Find("WeaponsPlate"), Is.Null);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // So sánh cùng một ô trang bị trước khi sở hữu, khi mở khóa và sau khi nâng cấp.
    [Test]
    public void Equipment_bar_updates_when_a_weapon_is_acquired_and_levelled()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var player = new GameObject("Equipment test");
        var data = ScriptableObject.CreateInstance<WeaponData>();
        var hud = root.GetComponent<HUD>();
        try
        {
            // Chọn vệt lau làm mẫu và đặt cấp tối đa là 3 để chỉ cần ba lần gọi là đi hết chuỗi Lv1, Lv2, MAX.
            data.maxLevel = 3;
            player.AddComponent<TrailWeapon>().Data = data;
            var weapons = player.AddComponent<WeaponManager>();
            // Cho WeaponManager thu thập vũ khí trước khi HUD đăng ký sự kiện và đọc trạng thái ban đầu.
            Call(weapons, "Awake");
            Set(hud, "weaponManager", weapons);
            Call(hud, "OnEnable");
            Call(hud, "RefreshEquipment");

            var bar = root.GetComponentInChildren<EquipmentBarView>();
            var slots = (EquipmentBarView.SlotRef[])typeof(EquipmentBarView).GetField("slots", Private).GetValue(bar);
            // Tìm theo WeaponKind để bài kiểm thử vẫn đúng nếu người thiết kế đổi thứ tự các ô trên thanh.
            var slot = System.Array.Find(slots, s => s.kind == WeaponKind.Trail);
            Assert.That(slot.iconImage.enabled, Is.False);
            Assert.That(slot.levelBadge.activeSelf, Is.False);

            // Sau lần vẽ ban đầu, chỉ nâng vũ khí rồi đọc lại UI. Nếu HUD bỏ sót sự kiện thì nhãn sẽ chưa đổi.
            weapons.AcquireOrUpgrade(WeaponKind.Trail);
            Assert.That(slot.iconImage.enabled, Is.True);
            Assert.That(slot.levelBadge.activeSelf, Is.True);
            Assert.That(slot.levelText.text, Is.EqualTo("Lv1"));
            weapons.AcquireOrUpgrade(WeaponKind.Trail);
            Assert.That(slot.levelText.text, Is.EqualTo("Lv2"));
            weapons.AcquireOrUpgrade(WeaponKind.Trail);
            Assert.That(slot.levelText.text, Is.EqualTo("MAX"));
        }
        finally
        {
            // Hủy đăng ký sự kiện trước khi dọn đối tượng để test sau không gọi lại HUD của test này.
            Call(hud, "OnDisable");
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(data);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // Giả lập thời gian kỹ năng để kiểm tra lớp phủ, viền và nhãn khi đang dùng, đang hồi và đã sẵn sàng.
    [Test]
    public void Skill_slots_update_vertical_cooldown_fill_active_and_ready_states()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        var player = new GameObject("HUD cooldown test");
        try
        {
            var hud = root.GetComponent<HUD>();
            // controller cung cấp trạng thái lướt, magnet cung cấp
            // thời gian hút bụi, water đại diện vòi xịt đã sở hữu.
            var controller = player.AddComponent<PlayerController>();
            var magnet = player.AddComponent<PlayerMagnet>();
            var water = player.AddComponent<ProjectileWeapon>();
            water.Owned = true;
            Set(hud, "controller", controller);
            Set(hud, "magnet", magnet);
            Set(hud, "water", water);

            var hudSo = new SerializedObject(hud);
            var dashSlot = (SkillSlotView)hudSo.FindProperty("dashSkillSlot").objectReferenceValue;
            var magnetSlot = (SkillSlotView)hudSo.FindProperty("magnetSkillSlot").objectReferenceValue;
            Call(dashSlot, "Awake");
            Call(magnetSlot, "Awake");

            // Ba hàm cục bộ trả về lớp phủ, chữ đếm ngược và viền của đúng ô đang kiểm tra.
            Image Fill(SkillSlotView slot) => (Image)new SerializedObject(slot).FindProperty("cooldownFill").objectReferenceValue;
            Text Timer(SkillSlotView slot) => (Text)new SerializedObject(slot).FindProperty("timerText").objectReferenceValue;
            Image Border(SkillSlotView slot) => (Image)new SerializedObject(slot).FindProperty("activeBorder").objectReferenceValue;

            // ReadyAt là thời điểm tuyệt đối.
            // Cộng nửa thời lượng vào thời gian hiện tại để giả lập còn 50% hồi chiêu.
            // Within(0.02f) cho phép độ phủ lệch tối đa 0,02 quanh mức 0,5.
            Set(controller, "dashReadyAt", Time.time + controller.DashCooldownDuration * 0.5f);
            Set(magnet, "boostReadyAt", Time.time + magnet.BoostCooldownDuration * 0.5f);
            Call(hud, "UpdateAbilities");

            Assert.That(Fill(dashSlot).type, Is.EqualTo(Image.Type.Filled));
            Assert.That(Fill(dashSlot).fillMethod, Is.EqualTo(Image.FillMethod.Vertical));
            Assert.That(Fill(dashSlot).fillAmount, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(Timer(dashSlot).enabled, Is.True);
            Assert.That(Fill(magnetSlot).fillAmount, Is.EqualTo(0.5f).Within(0.02f));

            // boostUntil nằm trong tương lai nghĩa là lực hút tăng cường vẫn đang chạy.
            // Cả viền và bộ đếm phải hiện.
            Set(magnet, "boostUntil", Time.time + 1f);
            Call(hud, "UpdateAbilities");
            Assert.That(Border(magnetSlot).enabled, Is.True);
            Assert.That(Timer(magnetSlot).enabled, Is.True);

            // Đưa các mốc về 0 để mô phỏng kỹ năng đã hồi xong. Lớp phủ phải rỗng và số giây lướt phải ẩn.
            Set(controller, "dashReadyAt", 0f);
            Set(magnet, "boostUntil", 0f);
            Set(magnet, "boostReadyAt", 0f);
            Call(hud, "UpdateAbilities");
            Assert.That(Fill(dashSlot).fillAmount, Is.EqualTo(0f));
            Assert.That(Timer(dashSlot).enabled, Is.False);
            Assert.That(Fill(magnetSlot).fillAmount, Is.EqualTo(0f));
        }
        finally
        {
            Object.DestroyImmediate(player);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}

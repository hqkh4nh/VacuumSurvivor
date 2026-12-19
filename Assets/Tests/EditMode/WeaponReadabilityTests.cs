using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VacuumSurvivor;

// Kiểm tra vật liệu, dấu vết chuyển động và va chạm của vũ khí khi đối tượng được lấy lại từ pool.
public class WeaponReadabilityTests
{
    // Hai vật liệu chọn hai nhánh của WeaponContrast bằng giá trị _Stroke là 1 hoặc 0.
    [TestCase("WeaponStroke", 1f)]
    [TestCase("WeaponSprite", 0f)]
    public void Contrast_materials_are_available_in_player_builds_and_compile(string name, float stroke)
    {
        // Nạp theo đường dẫn trong Resources để kiểm tra cùng cách truy cập mà game dùng khi chạy.
        // name chọn material, stroke là giá trị dự kiến của tham số bật đường viền.
        var material = Resources.Load<Material>("Materials/" + name);
        Assert.That(material, Is.Not.Null);
        Assert.That(material.shader.isSupported, Is.True);
        Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
        Assert.That(material.GetFloat("_Stroke"), Is.EqualTo(stroke));
    }

    // Viên đạn dùng lại phải xóa vệt bay cũ để không vẽ một đường nối ngang phòng.
    [Test]
    public void Reused_projectile_clears_its_previous_motion_streak()
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/Droplet.prefab"));
        try
        {
            var trail = go.GetComponent<TrailRenderer>();
            Assert.That(trail, Is.Not.Null);
            typeof(Projectile).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(go.GetComponent<Projectile>(), null);
            // Tạo vệt giả gồm hai điểm trước khi bắn lại.
            // Sau Launch chỉ được còn tối đa một điểm ở vị trí viên đạn.
            trail.AddPositions(new[] { Vector3.zero, Vector3.right });
            go.GetComponent<Projectile>().Launch(Vector2.up, 9f, 12f, null);
            Assert.That(trail.positionCount, Is.LessThanOrEqualTo(1));
            var points = new Vector3[trail.positionCount]; trail.GetPositions(points);
            foreach (var point in points) Assert.That(Vector3.Distance(point, go.transform.position), Is.LessThan(0.001f));
            Assert.That(go.GetComponent<CircleCollider2D>().radius, Is.EqualTo(0.15f));
        }
        finally { Object.DestroyImmediate(go); }
    }

    // Đảo vị trí tường và quái. Tường gần hơn thì sát thương bằng 0, quái gần hơn thì nhận 12.
    [TestCase(0.8f, 1.5f, 0f)]
    [TestCase(1.5f, 0.8f, 12f)]
    public void Fast_water_shot_resolves_the_first_surface_on_its_path(float wallX, float enemyX, float damage)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/Droplet.prefab"));
        var wall = new GameObject("Wall");
        var enemy = new GameObject("Target");
        try
        {
            // wallX và enemyX là vị trí trên cùng đường bắn.
            // Gán layer Enemy và mục tiêu giả để đo tổng sát thương thực nhận.
            wall.transform.position = new Vector2(wallX, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(0.1f, 1f);
            enemy.layer = LayerMask.NameToLayer("Enemy");
            enemy.transform.position = new Vector2(enemyX, 0f);
            enemy.AddComponent<CircleCollider2D>().radius = 0.1f;
            var target = enemy.AddComponent<WaterShotTarget>();
            var shot = go.GetComponent<Projectile>();
            const System.Reflection.BindingFlags lifecycle = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(Projectile).GetMethod("Awake", lifecycle).Invoke(shot, null);
            // Với bước 0,02 giây, tốc độ 150 cho quãng đường 3 đơn vị,
            // đủ vượt cả tường và quái trong một bước.
            // SyncTransforms cập nhật collider trước khi gọi FixedUpdate
            // thủ công để kiểm tra vật nào chặn đạn đầu tiên.
            shot.Launch(Vector2.right, 150f, 12f, null);
            Physics2D.SyncTransforms();
            typeof(Projectile).GetMethod("FixedUpdate", lifecycle).Invoke(shot, null);
            // damage là sát thương mong đợi của từng ca.
            // Đạn phải ngừng hoạt động ngay khi chạm tường hoặc mục tiêu.
            Assert.That(target.Damage, Is.EqualTo(damage));
            Assert.That(go.activeSelf, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(enemy);
        }
    }

    // Vệt lau dùng lại phải hiện rõ từ đầu và giữ vùng sát thương đúng với thông số khởi tạo.
    [Test]
    public void Reused_wet_patch_restores_opacity_and_keeps_its_damage_footprint()
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/TrailPatch.prefab"));
        try
        {
            var patch = go.GetComponent<TrailPatch>();
            typeof(TrailPatch).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(patch, null);
            // Lưu màu thật rồi làm vết nước trong suốt như cuối lần dùng trước. Init phải khôi phục màu đó.
            var surface = go.GetComponent<SpriteRenderer>(); var color = surface.color;
            surface.color = Color.clear;
            // Truyền 5 sát thương mỗi giây, thời gian sống 3 giây và bán kính 0,4. Hình có đường kính 0,8.
            // TrailPatch dò vùng bằng OverlapCircleAll nên không cần gắn Collider2D trên chính vết nước.
            patch.Init(5f, 3f, 0.4f, null);
            Assert.That(surface.color, Is.EqualTo(color));
            Assert.That(go.transform.localScale, Is.EqualTo(Vector3.one * 0.8f));
            Assert.That(go.GetComponent<Collider2D>(), Is.Null);
        }
        finally { Object.DestroyImmediate(go); }
    }
}

// Mục tiêu giả chỉ cộng dồn sát thương để đo kết quả đường đạn mà không cần hành vi của một loại quái cụ thể.
public class WaterShotTarget : MonoBehaviour, IDamageable
{
    public float Damage { get; private set; }  // Tổng sát thương của tất cả lần TakeDamage trong ca này.
    public void TakeDamage(float amount) => Damage += amount;
}

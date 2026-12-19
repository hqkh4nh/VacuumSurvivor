using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools.Utils;
using VacuumSurvivor;

// Kiểm tra từ thiết lập nhập ảnh tới cách prefab và scene sử dụng sprite.
public class PngArtTests
{
    const string Art = "Assets/Art/Soft2D/";  // Thư mục chung, name bổ sung tên file ảnh.

    // transparent cho biết file nguồn có kênh alpha hay không.
    // Robot và bụi cần nền trong suốt, sàn mẫu thì không.
    [TestCase("Robot.png", true)]
    [TestCase("DustBunny.png", true)]
    [TestCase("ParquetFloor.png", false)]
    public void Starter_art_imports_as_bilinear_sprites_without_mipmaps(string name, bool transparent)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name);
        Assert.That(sprite, Is.Not.Null, name);
        // Sprite là tài nguyên có thể hiển thị. TextureImporter cho biết Unity đã nhập ảnh với thiết lập nào.
        // Bilinear làm mượt khi co giãn, còn mipmap là các bản thu nhỏ mà bộ ảnh này không sử dụng.
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name);
        Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
        Assert.That(importer.mipmapEnabled, Is.False);
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
        Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.EqualTo(transparent));
    }

    // Nếu còn ProceduralSprite hoặc màu phủ sai thì PNG của bụi bông có thể bị thay thế hoặc biến màu.
    [Test]
    public void Dust_bunny_prefab_uses_painted_art_without_a_procedural_override_or_color_tint()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/BuiBong.prefab");
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "DustBunny.png");
        Assert.That(sprite, Is.Not.Null);
        // Is.SameAs kiểm tra đúng sprite đã nạp. Màu trắng khi nhân với màu ảnh sẽ giữ nguyên màu vẽ gốc.
        Assert.That(prefab.GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
        Assert.That(prefab.GetComponent<ProceduralSprite>(), Is.Null);
        Assert.That(prefab.GetComponent<EnemyBase>().Data.bodyColor, Is.EqualTo(Color.white));
        // Kiểm tra cả bán kính 0,35 để phát hiện thay đổi vùng va chạm khi chỉ muốn thay ảnh bụi bông.
        Assert.That(prefab.GetComponent<CircleCollider2D>().radius, Is.EqualTo(0.35f));
    }

    // Đọc scene để phát hiện trường hợp prefab đúng nhưng phiên bản đặt trong phòng lại bị ghi đè.
    [Test]
    public void Game_scene_uses_robot_and_authored_floor_PNGs_with_the_original_colliders()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Game.unity");
        try
        {
            // Tìm PlayerController và phòng đang bật trong Game.
            // Kiểm tra bán kính robot riêng với kích thước ảnh.
            PlayerController player = null;
            RoomLayout floor = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<PlayerController>() != null) player = root.GetComponent<PlayerController>();
                if (root.GetComponent<RoomBounds>() != null) floor = root.GetComponentInChildren<RoomLayout>();
            }
            Assert.That(player, Is.Not.Null);
            Assert.That(player.GetComponent<SpriteRenderer>().sprite, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Robot.png")));
            Assert.That(player.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
            Assert.That(player.GetComponent<ProceduralSprite>(), Is.Null);
            Assert.That(player.GetComponent<CircleCollider2D>().radius, Is.EqualTo(0.45f));
            Assert.That(player.GetComponent<BatteryLED>(), Is.Not.Null);
            Assert.That(floor, Is.Not.Null);
            // Đọc kích thước thực ngoài thế giới từ renderer.bounds.
            // Ảnh sàn phòng khách phải phủ đúng vùng 32 × 24.
            var renderer = floor.Floor;
            Assert.That(renderer.sprite, Is.SameAs(AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Rooms/LivingFloor.png")));
            Assert.That(renderer.sprite, Is.Not.Null);
            Assert.That(renderer.drawMode, Is.EqualTo(SpriteDrawMode.Simple));
            Assert.That((Vector2)renderer.bounds.size, Is.EqualTo(new Vector2(32f, 24f)).Using(Vector2ComparerWithEqualsOperator.Instance));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    // Thử trúng đòn rồi tái sử dụng để chắc chắn ảnh mới vẫn lóe sáng và trở về màu gốc.
    [Test]
    public void Painted_enemy_flashes_on_damage_and_restores_its_color_when_reused()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/BuiBong.prefab");
        var go = Object.Instantiate(prefab);
        try
        {
            var enemy = go.GetComponent<EnemyBase>();
            // flags dùng để gọi thủ công Awake và OnEnable trên bản sao trong EditMode.
            // Lần OnEnable sau mô phỏng lấy lại quái từ pool, lúc đó phải hết màu báo trúng đòn.
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(EnemyBase).GetMethod("Awake", flags).Invoke(enemy, null);
            typeof(EnemyBase).GetMethod("OnEnable", flags).Invoke(enemy, null);
            var renderer = go.GetComponent<SpriteRenderer>();
            Assert.That(renderer.color, Is.EqualTo(Color.white));
            enemy.TakeDamage(1f);
            Assert.That(renderer.color, Is.Not.EqualTo(Color.white));
            typeof(EnemyBase).GetMethod("OnEnable", flags).Invoke(enemy, null);
            Assert.That(renderer.color, Is.EqualTo(Color.white));
        }
        finally { Object.DestroyImmediate(go); }
    }
}

using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VacuumSurvivor;

// Mở prefab boss thật để kiểm tra ảnh PNG, collider và chỉ số chiến đấu cùng lúc.
public class BossArtTests
{
    const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    const string Art = "Assets/Art/Soft2D/Bosses/";

    // Ba cấu hình lần lượt có 400, 600 và 800 máu. Đổi hình không được làm đổi độ khó.
    [TestCase("ConMeo", 400f, 2f, 10f, 40)]
    [TestCase("ConMeo2", 600f, 2.5f, 10f, 50)]
    [TestCase("MayHutBui", 800f, 1.5f, 12f, 60)]
    public void Boss_prefabs_use_PNGs_with_the_original_size_collider_and_combat_stats(string name, float health, float speed, float damage, int dust)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        Assert.That(sprite, Is.Not.Null, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/" + name + ".prefab");
        Assert.That(prefab.GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
        Assert.That(prefab.GetComponent<ProceduralSprite>(), Is.Null);
        Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one * 2.5f));
        Assert.That(prefab.GetComponent<CircleCollider2D>().radius, Is.EqualTo(0.6f));
        Assert.That(prefab.GetComponent<Rigidbody2D>().freezeRotation, Is.True);
        var data = prefab.GetComponent<EnemyBase>().Data;
        Assert.That(data.maxHealth, Is.EqualTo(health));
        Assert.That(data.moveSpeed, Is.EqualTo(speed));
        Assert.That(data.contactDamage, Is.EqualTo(damage));
        Assert.That(data.dustValue, Is.EqualTo(dust));
        Assert.That(data.bodyColor, Is.EqualTo(Color.white));
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + name + ".png");
        Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
        Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
        Assert.That(importer.DoesSourceTextureHaveAlpha(), Is.True);
        Assert.That(importer.mipmapEnabled, Is.False);
        Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
    }

    // Kiểm tra boss còn đổi màu báo đòn, phản hồi sát thương và thông báo máu cho HUD sau khi gắn ảnh mới.
    [TestCase("ConMeo")]
    [TestCase("ConMeo2")]
    [TestCase("MayHutBui")]
    public void Painted_boss_keeps_red_attack_warning_hit_feedback_and_health_events(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/" + name + ".prefab");
        var go = Object.Instantiate(prefab);
        float spawnedHealth = 0f;
        float reportedHealth = 0f;
        System.Action<float> onSpawn = value => spawnedHealth = value;
        System.Action<float, float> onHealth = (value, max) => reportedHealth = value;
        GameEvents.BossSpawned += onSpawn;
        GameEvents.BossHealthChanged += onHealth;
        try
        {
            var boss = go.GetComponent<EnemyBase>();
            typeof(EnemyBase).GetMethod("Awake", Private).Invoke(boss, null);
            boss.GetType().GetMethod("OnEnable", Private).Invoke(boss, null);
            Assert.That(spawnedHealth, Is.EqualTo(boss.Data.maxHealth));
            var renderer = go.GetComponent<SpriteRenderer>();
            var sprite = renderer.sprite;
            Assert.That(renderer.forceRenderingOff, Is.True);
            var visual = go.transform.Find("Boss Visual").GetComponent<SpriteRenderer>();
            Assert.That(visual.sprite, Is.SameAs(sprite));
            Assert.That(visual.GetComponent<Collider2D>(), Is.Null);
            Assert.That(renderer.color, Is.EqualTo(Color.white));
            var warning = boss.GetType().GetMethod("ApplyTelegraph", Private);
            warning.Invoke(boss, new object[] { true });
            Assert.That(renderer.color.r, Is.GreaterThan(renderer.color.g));
            Assert.That(renderer.color.r, Is.GreaterThan(renderer.color.b));
            boss.GetType().GetMethod("LateUpdate", Private).Invoke(boss, null);
            Assert.That(visual.color, Is.EqualTo(renderer.color));
            Assert.That(go.transform.localScale, Is.EqualTo(Vector3.one * 2.5f));
            Assert.That(go.transform.localRotation, Is.EqualTo(Quaternion.identity));
            warning.Invoke(boss, new object[] { false });
            Assert.That(renderer.color, Is.EqualTo(Color.white));
            boss.TakeDamage(1f);
            Assert.That(renderer.color, Is.Not.EqualTo(Color.white));
            Assert.That(reportedHealth, Is.EqualTo(boss.Data.maxHealth - 1f));
            Assert.That(renderer.sprite, Is.SameAs(sprite));
            if (boss is BossCat cat) Assert.That(cat.HairballData.name, Is.EqualTo("CucTocRoi"));
            if (boss is BossVacuum vacuum) Assert.That(vacuum.BlowData.name, Is.EqualTo("BuiBong"));
        }
        finally
        {
            GameEvents.BossSpawned -= onSpawn;
            GameEvents.BossHealthChanged -= onHealth;
            Object.DestroyImmediate(go);
        }
    }

    // Thử hai lớp bảo vệ khi mèo tát. Lướt có thể né đòn, còn tường giới hạn quãng đường bị đẩy.
    [Test]
    public void Cat_slap_respects_dash_invulnerability_and_stops_at_a_wall()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/ConMeo.prefab");
        var cat = Object.Instantiate(prefab, new Vector3(1000f, 1000f), Quaternion.identity).GetComponent<BossCat>();
        var player = new GameObject("Slap target");
        var wall = new GameObject("Slap obstruction");
        try
        {
            player.layer = LayerMask.NameToLayer("Player");
            player.transform.position = new Vector3(1002f, 1000f);
            var controller = player.AddComponent<PlayerController>();
            var body = player.GetComponent<Rigidbody2D>();
            player.AddComponent<CircleCollider2D>().radius = 0.5f;
            var stats = player.AddComponent<PlayerStats>();
            typeof(PlayerStats).GetMethod("Awake", Private).Invoke(stats, null);
            typeof(EnemyBase).GetMethod("Awake", Private).Invoke(cat, null);
            typeof(EnemyBase).GetField("player", Private).SetValue(cat, player.transform);
            wall.transform.position = new Vector3(1004f, 1000f);
            wall.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();

            var slap = typeof(BossCat).GetMethod("Slap", Private);
            var dash = typeof(PlayerController).GetProperty("IsDashing").GetSetMethod(true);
            dash.Invoke(controller, new object[] { true });
            slap.Invoke(cat, null);
            Assert.That(stats.Battery, Is.EqualTo(stats.MaxBattery));
            Assert.That(body.position.x, Is.EqualTo(1002f));

            dash.Invoke(controller, new object[] { false });
            slap.Invoke(cat, null);
            Assert.That(stats.Battery, Is.LessThan(stats.MaxBattery));
            Assert.That(body.position.x, Is.InRange(1002.9f, 1003f));

            var stopped = body.position;
            slap.Invoke(cat, null);
            Assert.That(body.position, Is.EqualTo(stopped));
        }
        finally
        {
            Object.DestroyImmediate(wall);
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(cat.gameObject);
        }
    }

    // Gọi hàm dựng prefab trong thư mục thử để phát hiện trường hợp tạo lại tài nguyên làm mất ảnh.
    [TestCase("ConMeo", "CreateBossPrefab")]
    [TestCase("ConMeo2", "CreateBossPrefab")]
    [TestCase("MayHutBui", "CreateVacuumBossPrefab")]
    public void Content_builder_recreates_bosses_with_the_imported_sprite(string name, string methodName)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
        Assert.That(sprite, Is.Not.Null);
        string folder = "__BossArtTest_" + System.Guid.NewGuid().ToString("N");
        AssetDatabase.CreateFolder("Assets", folder);
        try
        {
            var builder = System.Type.GetType("VacuumSurvivor.EditorTools.VSBuild, Assembly-CSharp-Editor");
            Assert.That(builder, Is.Not.Null);
            var method = builder.GetMethod(methodName, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/ScriptableObjects/Enemies/" + name + ".asset");
            string drop = name == "MayHutBui" ? "BuiBong" : "CucTocRoi";
            var spawnedEnemy = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/ScriptableObjects/Enemies/" + drop + ".asset");
            var rebuilt = (GameObject)method.Invoke(null, new object[] { "Assets/" + folder + "/" + name + ".prefab", data, spawnedEnemy });
            Assert.That(rebuilt.GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
            Assert.That(rebuilt.GetComponent<ProceduralSprite>(), Is.Null);
            Assert.That(rebuilt.GetComponent<CircleCollider2D>().radius, Is.EqualTo(0.6f));
        }
        finally { AssetDatabase.DeleteAsset("Assets/" + folder); }
    }

    // Đọc scene trong chế độ xem trước để đối chiếu thứ tự boss với ba phòng.
    [Test]
    public void Campaign_scene_still_uses_the_same_three_boss_prefabs_in_order()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Game.unity");
        try
        {
            GameManager manager = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<GameManager>() != null) manager = root.GetComponent<GameManager>();
            Assert.That(manager, Is.Not.Null);
            var levels = new SerializedObject(manager).FindProperty("levels");
            string[] names = { "ConMeo", "ConMeo2", "MayHutBui" };
            Assert.That(levels.arraySize, Is.EqualTo(3));
            for (int i = 0; i < names.Length; i++)
                Assert.That(levels.GetArrayElementAtIndex(i).FindPropertyRelative("bossPrefab").objectReferenceValue,
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/" + names[i] + ".prefab")));
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}

using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VacuumSurvivor;

public class LoadoutHUDTests
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Call(object target, string method) => target.GetType().GetMethod(method, Private).Invoke(target, null);
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);

    [Test]
    public void Icon_view_reads_owned_weapon_levels_and_can_restore_the_legacy_view()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/HUD.prefab");
        var weaponObject = new GameObject("HUD water test");
        var data = ScriptableObject.CreateInstance<WeaponData>();
        try
        {
            var hud = root.GetComponent<LoadoutHUD>();
            var serialized = new SerializedObject(hud);
            var icons = (GameObject)serialized.FindProperty("iconRoot").objectReferenceValue;
            Assert.That(icons.activeSelf, Is.True, "The authored preview must show the same icon HUD as Play Mode.");
            int count = root.GetComponentsInChildren<Transform>(true).Length;
            hud.enabled = false;
            Call(hud, "Awake");
            Assert.That(icons.activeSelf, Is.False, "A disabled controller must still restore the original HUD at startup.");
            hud.enabled = true;
            Call(hud, "Awake");
            Call(hud, "OnEnable");
            Assert.That(icons.activeSelf, Is.True);
            var slots = (System.Array)typeof(LoadoutHUD).GetField("weapons", Private).GetValue(hud);
            var weapon = weaponObject.AddComponent<ProjectileWeapon>();
            data.maxLevel = 5; weapon.Data = data; weapon.Owned = true; weapon.LevelUp();
            var slot = slots.GetValue(2);
            slot.GetType().GetField("weapon").SetValue(slot, weapon);
            GameEvents.RaiseWeapons("This display must not parse a summary string.");
            var group = (CanvasGroup)slot.GetType().GetField("group").GetValue(slot);
            var level = (Text)slot.GetType().GetField("level").GetValue(slot);
            Assert.That(group.alpha, Is.EqualTo(1f));
            Assert.That(level.text, Is.EqualTo("Lv 2"));
            weapon.Owned = false;
            GameEvents.RaiseWeapons("");
            Assert.That(group.alpha, Is.LessThan(0.5f));
            Assert.That(level.text, Is.Empty);
            Call(hud, "OnDisable");
            Assert.That(icons.activeSelf, Is.False);
            var legacy = serialized.FindProperty("legacy");
            for (int i = 0; i < legacy.arraySize; i++)
                Assert.That(((GameObject)legacy.GetArrayElementAtIndex(i).objectReferenceValue).activeSelf, Is.True);
            Assert.That(root.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
        }
        finally { Call(root.GetComponent<LoadoutHUD>(), "OnDisable"); Object.DestroyImmediate(data); Object.DestroyImmediate(weaponObject); PrefabUtility.UnloadPrefabContents(root); }
    }

    [Test]
    public void Game_scene_editor_preview_contains_the_visible_icon_HUD()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/Game.unity");
        try
        {
            LoadoutHUD hud = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<LoadoutHUD>(true) is LoadoutHUD candidate) hud = candidate;
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.enabled, Is.True);
            var data = new SerializedObject(hud);
            Assert.That(((GameObject)data.FindProperty("iconRoot").objectReferenceValue).activeInHierarchy, Is.True);
            var legacy = data.FindProperty("legacy");
            for (int i = 0; i < legacy.arraySize; i++)
                Assert.That(((GameObject)legacy.GetArrayElementAtIndex(i).objectReferenceValue).activeSelf, Is.False);
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void Abilities_distinguish_cooldown_active_and_ready_without_changing_player_state()
    {
        var root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/HUD.prefab");
        var player = new GameObject("HUD cooldown test");
        try
        {
            var hud = root.GetComponent<LoadoutHUD>();
            var controller = player.AddComponent<PlayerController>();
            var magnet = player.AddComponent<PlayerMagnet>();
            Set(hud,"controller",controller); Set(hud,"magnet",magnet);
            Set(controller,"dashReadyAt",Time.time + controller.DashCooldown / 2);
            Set(magnet,"boostReadyAt",Time.time + magnet.BoostCooldown / 2);
            Call(hud,"Update");
            var data = new SerializedObject(hud);
            Image Cover(string field) => (Image)data.FindProperty(field).FindPropertyRelative("cooldown").objectReferenceValue;
            Text Seconds(string field) => (Text)data.FindProperty(field).FindPropertyRelative("seconds").objectReferenceValue;
            Image Icon(string field) => (Image)data.FindProperty(field).FindPropertyRelative("icon").objectReferenceValue;
            Outline Border(string field) => (Outline)data.FindProperty(field).FindPropertyRelative("border").objectReferenceValue;
            Assert.That(Cover("dash").fillAmount, Is.EqualTo(.5f).Within(.001f));
            Assert.That(Cover("dash").enabled, Is.True);
            Assert.That(Seconds("dash").text, Is.EqualTo("2"));
            Assert.That(Icon("dash").color, Is.Not.EqualTo(Color.white));
            Assert.That(Cover("boost").fillAmount, Is.EqualTo(.5f).Within(.001f));
            Set(magnet,"boostUntil",Time.time + 1f);
            Call(hud,"Update");
            Assert.That(Cover("boost").enabled, Is.False);
            Assert.That(Seconds("boost").text, Is.Empty);
            Assert.That(Border("boost").effectColor.r, Is.GreaterThan(Border("boost").effectColor.b));
            Assert.That(Icon("boost").color, Is.EqualTo(Color.white));
            Set(controller,"dashReadyAt",0f); Set(magnet,"boostUntil",0f); Set(magnet,"boostReadyAt",0f);
            Call(hud,"Update");
            Assert.That(Seconds("dash").text, Is.Empty);
            Assert.That(Icon("dash").color, Is.EqualTo(Color.white));
            Assert.That(Cover("dash").enabled, Is.False);
            Assert.That(Seconds("boost").text, Is.Empty);
            Assert.That(Border("boost").effectColor.g, Is.GreaterThan(Border("boost").effectColor.r));
        }
        finally { Object.DestroyImmediate(player); PrefabUtility.UnloadPrefabContents(root); }
    }
}

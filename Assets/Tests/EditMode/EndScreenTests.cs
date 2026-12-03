using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VacuumSurvivor;

public class EndScreenTests
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [TestCase(true, "NHÀ SẠCH BONG!", "5,656")]
    [TestCase(false, "DỌN DẸP CHƯA XONG", "656")]
    public void Outcome_displays_final_snapshot_while_paused_without_building_UI(bool won, string title, string expectedScore)
    {
        var prefab = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/EndScreen.prefab");
        var trackerObject = new GameObject("End screen stats test");
        var previousEvents = EventSystem.current;
        var eventsObject = new GameObject("End screen input test", typeof(EventSystem));
        var singleton = typeof(RunTracker).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
        var originalTracker = singleton.GetValue(null);
        var originalCulture = System.Globalization.CultureInfo.CurrentCulture;
        float originalTimeScale = Time.timeScale;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            typeof(EventSystem).GetMethod("OnEnable", Private).Invoke(eventsObject.GetComponent<EventSystem>(), null);
            EventSystem.current = eventsObject.GetComponent<EventSystem>();
            var tracker = trackerObject.AddComponent<RunTracker>();
            singleton.SetValue(null, tracker);
            typeof(RunTracker).GetField("<Last>k__BackingField", Private).SetValue(tracker,
                new RunStats { seconds = 123, kills = 14, dust = 34 });
            typeof(RunTracker).GetField("<Level>k__BackingField", Private).SetValue(tracker, 7);
            var screen = prefab.GetComponent<EndScreen>();
            int count = prefab.GetComponentsInChildren<Transform>(true).Length;
            Time.timeScale = 0f;
            typeof(EndScreen).GetMethod(won ? "OnWon" : "OnLost", Private).Invoke(screen, null);

            Text Label(string field) => (Text)new SerializedObject(screen).FindProperty(field).objectReferenceValue;
            Assert.That(Label("message").text, Is.EqualTo(title));
            Assert.That(Label("score").text, Is.EqualTo(expectedScore));
            Assert.That(Label("durationValue").text, Is.EqualTo("02:03"));
            Assert.That(Label("dustValue").text, Is.EqualTo("408 g"));
            Assert.That(Label("killsValue").text, Is.EqualTo("14"));
            Assert.That(Label("levelValue").text, Is.EqualTo("7"));
            Assert.That(Label("bonus").text.Contains("5.000"), Is.EqualTo(won));
            Assert.That(prefab.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
            Assert.That(Time.timeScale, Is.Zero);
            var button = (Button)new SerializedObject(screen).FindProperty("playAgain").objectReferenceValue;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(button.gameObject));
            Assert.That(button.gameObject.activeInHierarchy, Is.True);
        }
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

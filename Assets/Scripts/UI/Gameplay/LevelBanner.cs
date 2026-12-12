using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// A centre-screen banner that appears during the between-level transition announcing the room
    /// the robot just cleared.
    public class LevelBanner : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Text label;
        int nextRoom;
        bool showing;

        void Awake() => root.SetActive(false);

        void OnEnable() => GameEvents.LevelChanged += OnLevelChanged;
        void OnDisable() => GameEvents.LevelChanged -= OnLevelChanged;

        void OnLevelChanged(int index, string name)
        {
            nextRoom = index;
        }

        void Update()
        {
            bool shouldShow = GameManager.Instance != null &&
                              GameManager.Instance.Current == GameManager.State.Transition;
            if (shouldShow && !showing)
            {
                label.text = nextRoom == 1 ? "Xong phòng khách rồi!" : "Còn mỗi cái bếp.";
                root.SetActive(true);
                PanelEntrance.Play(root, 0.36f);
                showing = true;
            }
            else if (!shouldShow && showing)
            {
                root.SetActive(false);
                showing = false;
            }
        }
    }
}

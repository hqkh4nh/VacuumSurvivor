using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Thông báo phòng vừa hoàn thành. LevelChanged cung cấp chỉ số phòng sắp vào, nên chỉ số 1 nghĩa là vừa xong phòng khách.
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

        // Chỉ hiển thị trong Transition để lần vào phòng đầu tiên không hiện thông báo vượt màn.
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

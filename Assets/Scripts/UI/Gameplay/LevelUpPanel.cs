using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// Bảng chọn nâng cấp dùng ba thẻ có sẵn trong prefab. UpgradeManager truyền danh sách và hàm xử lý lựa chọn.
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] Text[] titles = new Text[3];
        [SerializeField] Text[] descs = new Text[3];
        [SerializeField] Image[] icons = new Image[3];
        [SerializeField] Button[] buttons = new Button[3];
        Action<int> onPick;

        public bool IsOpen => root != null && root.activeSelf;

        void Awake() => root.SetActive(false);

        // Gắn dữ liệu vào từng ô và ẩn ô thừa khi còn dưới ba nâng cấp hợp lệ.
        public void Show(IReadOnlyList<UpgradeData> options, Action<int> pick)
        {
            onPick = pick;
            for (int i = 0; i < 3; i++)
            {
                bool has = i < options.Count;
                buttons[i].gameObject.SetActive(has);
                if (!has) continue;
                var option = options[i];
                titles[i].text = option.title;
                descs[i].text = option.description;
                if (i < icons.Length && icons[i] != null)
                {
                    icons[i].sprite = option.icon;
                    icons[i].enabled = option.icon != null;
                }
            }
            root.SetActive(true);
            PanelEntrance.Play(root);
            // Dừng mô phỏng nhưng vẫn giữ State.Playing. UpgradeManager sẽ quyết định lúc cho game chạy tiếp.
            Time.timeScale = 0f;
            buttons[0].Select();
        }

        // Kiểm tra thẻ hợp lệ, đóng bảng và xóa hàm đã lưu trước khi gọi để một lần mở chỉ nhận một lựa chọn.
        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= buttons.Length || !buttons[index].gameObject.activeSelf) return;
            root.SetActive(false);
            var callback = onPick;
            onPick = null;
            callback?.Invoke(index);
        }
    }
}

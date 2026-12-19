using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor
{
    /// <summary>
    /// Ba thẻ được tạo sẵn trong prefab.
    /// Show nhận dữ liệu từ UpgradeManager, Choose chuyển chỉ số thẻ được chọn
    /// về cho bên quản lý áp dụng nâng cấp.
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;  // Đối tượng bật/tắt toàn bộ bảng chọn.
        [SerializeField] Text[] titles = new Text[3];  // Tiêu đề của từng thẻ, cùng thứ tự với buttons.
        [SerializeField] Text[] descs = new Text[3];  // Mô tả hiệu ứng của từng lựa chọn.
        [SerializeField] Image[] icons = new Image[3];  // Hình đại diện lấy từ dữ liệu nâng cấp.
        [SerializeField] Button[] buttons = new Button[3];  // Các nút trong prefab gọi Choose với chỉ số 0, 1 hoặc 2.
        Action<int> onPick;  // Lưu hàm nhận một số nguyên và không trả kết quả.

        // UpgradeManager đọc cờ này để không mở hai lượt chọn chồng lên nhau khi tăng nhiều cấp.
        public bool IsOpen => root != null && root.activeSelf;

        void Awake() => root.SetActive(false);

        /// <summary>
        /// options là danh sách chỉ đọc. Cùng chỉ số i được dùng cho tiêu đề, mô tả, ảnh và nút của một thẻ.
        /// pick là hàm sẽ chạy sau khi người chơi xác nhận.
        /// </summary>
        public void Show(IReadOnlyList<UpgradeData> options, Action<int> pick)
        {
            // UpgradeManager truyền vào hàm i => Apply(options[i]). Lưu hàm đó để khi người chơi bấm thẻ
            // sau này, chỉ số vẫn tra đúng danh sách đã được đưa lên màn hình.
            onPick = pick;
            for (int i = 0; i < 3; i++)
            {
                // Nếu còn ít hơn ba lựa chọn, ẩn nút thừa và bỏ qua để không đọc vượt cuối danh sách.
                bool has = i < options.Count;
                buttons[i].gameObject.SetActive(has);
                if (!has) continue;
                var option = options[i];
                titles[i].text = option.title;
                descs[i].text = option.description;
                if (i < icons.Length && icons[i] != null)
                {
                    // Thẻ được tái sử dụng. Tắt Image khi thiếu sprite để không hiện hình cũ hoặc một ô trắng.
                    icons[i].sprite = option.icon;
                    icons[i].enabled = option.icon != null;
                }
            }
            root.SetActive(true);
            PanelEntrance.Play(root);
            // Dừng thời gian trong trận để người chơi đọc thẻ.
            // PanelEntrance dùng unscaledDeltaTime nên hiệu ứng vẫn chạy.
            Time.timeScale = 0f;
            // Bên gọi chỉ mở bảng khi còn lựa chọn, vì vậy nút đầu luôn sẵn sàng cho thao tác bằng bàn phím.
            buttons[0].Select();
        }

        /// <summary>
        /// Nhận chỉ số do Button.OnClick gửi. Bỏ qua yêu cầu nếu bảng đã đóng hoặc nút tương ứng đang bị ẩn.
        /// </summary>
        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= buttons.Length || !buttons[index].gameObject.activeSelf) return;
            root.SetActive(false);
            // Giữ hàm cũ trong biến tạm, xóa onPick trước khi gọi để
            // không xử lý hai lần hoặc xóa nhầm hàm của lượt mới.
            // Toán tử ?. bỏ qua Invoke nếu thiếu hàm. UpgradeManager.Apply đưa thời
            // gian về 1 khi trận còn diễn ra rồi kiểm tra có lượt chọn nào đang chờ.
            var callback = onPick;
            onPick = null;
            callback?.Invoke(index);
        }
    }
}

using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Camera trực giao bám theo robot trong mặt phẳng XY.
    /// RequireComponent đảm bảo đối tượng có Camera để đọc kích thước khung.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] Transform target;  // Đích cần theo dõi, thường là Transform của Player.
        [SerializeField] float smooth = 8f;  // Hệ số bám. Giá trị càng lớn thì camera càng nhanh bắt kịp.

        Camera view;  // Component camera dùng lại giữa các khung hình.
        float preferredSize;  // Nửa chiều cao ban đầu để khôi phục khi trở lại phòng lớn.

        // Thuộc tính công khai cho phép công cụ dựng scene gán đích,
        // còn Inspector lưu tham chiếu ở trường target.
        public Transform Target { get => target; set => target = value; }

        // LateUpdate chạy sau Update.
        // Lúc này camera đọc vị trí mục tiêu sau các thay đổi trong Update của khung này.
        void LateUpdate()
        {
            if (target == null) return;
            // goal là đích camera muốn tới.
            // Làm việc trên bản sao Vector3 để việc đổi Z không làm thay đổi vị trí robot.
            Vector3 goal = target.position;
            goal.z = transform.position.z;  // Chỉ bám theo X, Y để không đưa camera vào mặt phẳng của robot.
            var room = RoomBounds.Instance;
            // Ghi nhớ kích thước gốc một lần.
            // Nếu lấy lại sau khi thu khung ở phòng hẹp thì camera khó mở rộng trở lại.
            if (view == null)
            {
                view = GetComponent<Camera>();
                preferredSize = view.orthographicSize;
            }
            // orthographicSize là nửa chiều cao, aspect = rộng / cao.
            // Để cả khung hình nằm trong OuterArea, lấy giá trị nhỏ nhất trong ba giới hạn bên dưới.
            // Mức do chiều rộng cho phép bằng chiều rộng phòng chia cho (2 × aspect).
            if (room != null)
                view.orthographicSize = Mathf.Min(preferredSize, room.OuterArea.height * 0.5f, room.OuterArea.width / (2f * view.aspect));
            // Ví dụ với cỡ 6 và màn 16:9, nửa khung nhìn rộng 10,67 và cao 6. Nếu phòng tính cả tường rộng
            // 33 và tâm ở gốc thì tâm camera đi xa nhất tới X ≈ 16,5 − 10,67 = 5,83.
            Vector2 halfView = new Vector2(view.orthographicSize * view.aspect, view.orthographicSize);
            if (room != null)
            {
                Vector2 center = RoomGeometry.Clamp(room.OuterArea, goal, halfView);  // Kẹp đích trước khi nội suy.
                goal.x = center.x; goal.y = center.y;
            }
            // Lerp tiến một phần quãng đường từ vị trí cũ tới goal. Hệ số mũ giúp tốc độ bám ít phụ thuộc FPS.
            // Ví dụ ở 60 FPS với smooth = 8, mỗi khung camera đi khoảng 1 − exp(−8/60) ≈ 12,5% đoạn còn lại.
            Vector3 next = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
            // Kẹp lần hai vì vị trí cũ có thể ở ngoài phòng mới. Khi chuyển phòng, deltaTime có thể bằng 0,
            // lúc đó Lerp giữ nguyên vị trí cũ nhưng camera vẫn cần về trong biên ngay.
            if (room != null)
            {
                Vector2 center = RoomGeometry.Clamp(room.OuterArea, next, halfView);
                next.x = center.x; next.y = center.y;
            }
            transform.position = next;
        }
    }
}

using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// LIDAR quay một vòng mỗi lượt. Đường vẽ thể hiện hướng,
    /// còn sát thương dựa vào khoảng cách và góc đến quái.
    /// </summary>
    public class LaserWeapon : WeaponBase
    {
        // Mỗi cột cùng chỉ số ứng với một cấp.
        // Ví dụ cấp 3 mặc định có 2 tia, gây 35 sát thương/giây trong vùng quét và chờ 4 giây.
        [SerializeField] float[] damage = { 25f, 30f, 35f, 40f, 45f };
        [SerializeField] float[] cycle = { 5f, 4.5f, 4f, 3.5f, 3f };  // Thời gian hồi tính bằng giây theo từng cấp.
        [SerializeField] int[] beams = { 1, 1, 2, 2, 3 };  // Số tia tăng ở cấp 3 và cấp 5.
        [SerializeField] float range = 6f;  // Độ dài tia theo đơn vị thế giới.
        [SerializeField] float sweepDuration = 0.5f;  // Thời gian quay trọn 360 độ. 0,5 giây tương ứng 720 độ/giây.
        [SerializeField] float wedge = 18f;  // Nửa góc trúng đòn, tính theo độ về mỗi phía của tia.

        public override WeaponKind Kind => WeaponKind.Laser;  // Dùng mã Laser để liên kết với nâng cấp LIDAR.

        int enemyMask;  // Lọc mục tiêu trước khi so góc.
        float cooldownLeft;  // Thời gian chờ tới lần quét kế tiếp.
        float sweepLeft;  // Số giây còn tiếp tục quét ở lượt hiện tại.
        float angle;  // Góc của tia đầu tính bằng độ.
        LineRenderer[] lines;  // Các đường đã tạo, mỗi tia dùng một phần tử.
        Material material;  // Một vật liệu dùng chung cho các tia của vũ khí này.

        // Chuẩn bị bộ lọc và các thành phần vẽ ngay khi khởi tạo.
        void Awake()
        {
            enemyMask = LayerMask.GetMask("Enemy");
            // Chuẩn bị sẵn ba đường, khi vẽ chỉ bật số tia tương ứng với cấp hiện tại.
            BuildLines(3);
        }

        // Tạo n đường một lần rồi tái sử dụng.
        // Mỗi đường có hai điểm trong tọa độ thế giới, từ robot đến đầu tia.
        void BuildLines(int n)
        {
            if (lines != null) return;
            lines = new LineRenderer[n];
            material = new Material(Resources.Load<Material>("Materials/WeaponStroke"));
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Beam" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = material;
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                // Thu chiều rộng từ 0,18 ở gốc tới 0,075 ở đầu. Sáu đỉnh bổ sung bo tròn đầu nét.
                lr.startWidth = 0.18f;
                lr.endWidth = 0.075f;
                lr.numCapVertices = 6;
                lr.sortingOrder = 15;
                lr.startColor = new Color(0.22f, 1f, 0.67f, 1f);
                lr.endColor = new Color(0.55f, 1f, 0.8f, 0.85f);
                lr.enabled = false;
                lines[i] = lr;
            }
        }

        // Có hai giai đoạn loại trừ nhau. Đang quét thì xoay và xét trúng đòn, khi nghỉ mới giảm cooldownLeft.
        void Update()
        {
            if (!CanFire) { HideBeams(); return; }

            LaserTuning t = LaserStats.For(damage, cycle, beams, range, Level);

            // Tốc độ góc bằng 360 độ chia thời gian quét. Trong lúc quét, hàm thoát trước bước giảm hồi chiêu.
            if (sweepLeft > 0f)
            {
                sweepLeft -= Time.deltaTime;
                angle += (360f / sweepDuration) * Time.deltaTime;
                SweepDamage(t);
                DrawBeams(t);
                if (sweepLeft <= 0f) HideBeams();
                return;
            }

            cooldownLeft -= Time.deltaTime;
            if (cooldownLeft <= 0f)
            {
                sweepLeft = sweepDuration;
                angle = 0f;
                cooldownLeft = t.Cycle;
            }
        }

        // Quét các collider trong tầm, sau đó so hướng của từng mục tiêu với từng tia để giới hạn vùng trúng.
        void SweepDamage(LaserTuning t)
        {
            // Mỗi khung hình chỉ gây phần sát thương tương ứng với deltaTime cho quái nằm trong góc quét.
            float dmg = t.Damage * Time.deltaTime;
            var hits = Physics2D.OverlapCircleAll(transform.position, t.Range, enemyMask);
            foreach (var h in hits)
            {
                Vector2 d = (Vector2)h.transform.position - (Vector2)transform.position;
                float enemyAng = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int b = 0; b < t.Beams; b++)
                {
                    // Chia 360 độ cho số tia. Hai tia cách nhau 180 độ, ba tia cách nhau 120 độ.
                    float beamAng = angle + b * (360f / t.Beams);
                    // DeltaAngle chọn chênh lệch ngắn nhất, ví dụ 359 độ và 1 độ chỉ cách nhau 2 độ.
                    if (Mathf.Abs(Mathf.DeltaAngle(enemyAng, beamAng)) <= wedge)
                    {
                        var target = h.GetComponent<IDamageable>();
                        if (target != null) target.TakeDamage(dmg);
                        // Dừng sau tia đầu tiên trúng để cùng collider
                        // không nhận sát thương lặp trong một khung hình.
                        break;
                    }
                }
            }
        }

        // Chỉ bật số đường cần vẽ. Đổi góc từ độ sang radian để sin và cos xác định đầu mút theo tầm quét.
        void DrawBeams(LaserTuning t)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                bool on = i < t.Beams;
                lines[i].enabled = on;
                if (!on) continue;
                float a = (angle + i * (360f / t.Beams)) * Mathf.Deg2Rad;
                Vector3 origin = transform.position;
                lines[i].SetPosition(0, origin);
                lines[i].SetPosition(1, origin + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * t.Range);
            }
        }

        // Giải phóng bản vật liệu do BuildLines tạo khi vũ khí bị hủy.
        void OnDestroy()
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }

        // Kết thúc lượt chỉ tắt bộ vẽ để lần sau dùng lại mà không tạo thêm GameObject.
        void HideBeams()
        {
            if (lines == null) return;
            foreach (var lr in lines) if (lr != null) lr.enabled = false;
        }
    }
}

using UnityEngine;

namespace VacuumSurvivor
{
    // Cắt ảnh chứa nhiều khung thành chuỗi sprite và tái sử dụng một số SpriteRenderer giới hạn trong scene.
    internal sealed class WorldFeedback : MonoBehaviour
    {
        const int FramesPerSecond = 20;  // Tốc độ cơ sở của chuỗi khung hình. Speed nhân thêm khi phát.
        const float EchoLifetime = 0.15f;  // Thời gian một dư ảnh lướt tồn tại, tính bằng giây.
        static WorldFeedback instance;  // Bộ phát hiệu ứng dùng chung trong scene hiện tại.

        readonly Slot[] slots = new Slot[24];  // Giới hạn 24 vị trí để tái sử dụng các bộ vẽ.
        Sprite[] hitFrames;  // Chuỗi hình lóe khi va chạm.
        Sprite[] pickupFrames;  // Chuỗi hình nhặt vật phẩm.
        Sprite[] splashFrames;  // Chuỗi hình nước bắn khi đạn chạm.

        // Một slot là một chỗ phát hiệu ứng.
        // Vùng đang dùng có Art.enabled bằng true, vùng trống có thể cấp lại.
        sealed class Slot
        {
            public SpriteRenderer Art;  // Bộ vẽ được bật lại mỗi lần mượn.
            public Sprite[] Frames;  // Chuỗi hình đang phát, null dành cho dư ảnh lướt.
            public float Age;  // Thời gian tích lũy kể từ khi bắt đầu phát.
            public float Speed;  // Hệ số nhân tốc độ chuỗi ảnh.
            public int Frame;  // Chỉ số ảnh đã gán, tránh gán lại khi chưa sang khung mới.
        }

        // Lấy góc theo hướng va chạm bằng Atan2, đổi sang độ và phát
        // tia lóe tại position với màu, kích thước do bên gọi chọn.
        public static void Hit(Vector3 position, Vector2 direction, Color color, float scale)
        {
            if (!Application.isPlaying) return;
            var effects = GetInstance();
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            effects.Play(effects.hitFrames, position, color, scale, angle, 1.5f);
        }

        // Phóng hình nhặt đồ lên 1,4 lần và chạy ở 1,9 lần tốc độ cơ sở. Hình luôn giữ góc 0 độ.
        public static void Pickup(Vector3 position, Color color)
        {
            if (!Application.isPlaying) return;
            var effects = GetInstance();
            effects.Play(effects.pickupFrames, position, color, 1.4f, 0f, 1.9f);
        }

        // Dư ảnh lướt giữ lại hình robot ở vị trí cũ rồi mờ dần, không cần tạo thêm robot có va chạm.
        public static void DashEcho(SpriteRenderer source)
        {
            if (!Application.isPlaying || source == null || source.sprite == null) return;
            var slot = GetInstance().RentSlot(4, 12);
            if (slot == null) return;
            slot.Art.sprite = source.sprite;
            slot.Art.flipX = source.flipX;
            slot.Art.flipY = source.flipY;
            slot.Art.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            slot.Art.transform.localScale = source.transform.lossyScale;
            slot.Art.sortingOrder = source.sortingOrder - 1;
            slot.Art.color = new Color(0.4f, 0.9f, 1f, 0.48f);
        }

        // Vẽ tia nước tại điểm va chạm. size thay đổi theo bề mặt và tốc độ phát gấp bốn lần tốc độ cơ sở.
        public static void Splash(Vector2 point, float size)
        {
            if (!Application.isPlaying) return;
            var effects = GetInstance();
            effects.Play(effects.splashFrames, point, Color.white, size, 0f, 4f);
        }

        // Tạo đối tượng quản lý khi có yêu cầu đầu tiên để mọi vũ khí trong scene có thể dùng chung.
        static WorldFeedback GetInstance()
        {
            if (instance == null)
                instance = new GameObject("World Feedback").AddComponent<WorldFeedback>();
            return instance;
        }

        // Mỗi lời gọi mô tả một ảnh ghép bằng chiều rộng và cao của ô,
        // số cột, số khung và pivot. Water splash bỏ sáu ô đầu.
        void Awake()
        {
            hitFrames = LoadFrames("hit-spark", 136, 80, 3, 11, new Vector2(44f / 136f, 16f / 80f));
            // Hiệu ứng nhặt bắt đầu cao hơn điểm gốc dưới sàn 30 pixel nên cần điều chỉnh tâm sprite.
            pickupFrames = LoadFrames("collect-burst", 112, 108, 6, 28, new Vector2(0.5f, 44f / 108f));
            splashFrames = LoadFrames("water-splash", 176, 100, 6, 45, new Vector2(0.5f, 0.22f), 6);
        }

        // Chia dư lấy cột, chia nguyên lấy hàng.
        // Đảo Y vì ảnh được đọc từ hàng trên còn Rect lấy gốc dưới trái.
        static Sprite[] LoadFrames(string name, int width, int height, int columns, int count, Vector2 pivot, int first = 0)
        {
            var atlas = Resources.Load<Texture2D>("Presentation/" + name);
            // Chia lấy trần số hàng cần thiết.
            // Nếu kích thước sai thì bỏ hiệu ứng để không cắt hình vượt biên texture.
            if (atlas == null || atlas.width != columns * width || atlas.height < (first + count + columns - 1) / columns * height)
                return null;

            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                int index = first + i;
                // Chia dư lấy cột, chia nguyên lấy hàng.
                // Trừ từ chiều cao ảnh vì vị trí cắt của Unity lấy gốc ở dưới trái.
                var frame = new Rect(index % columns * width, atlas.height - (index / columns + 1) * height, width, height);
                frames[i] = Sprite.Create(atlas, frame, pivot, 80f, 0, SpriteMeshType.FullRect);
            }
            return frames;
        }

        // speed nhân vào thời gian tích lũy.
        // Vị trí, màu, tỉ lệ, góc xoay và trạng thái lật được đặt lại cho từng lần phát.
        void Play(Sprite[] frames, Vector3 position, Color color, float scale, float angle, float speed)
        {
            if (frames == null) return;

            // Dành bốn chỗ đầu cho hiệu ứng nhặt đồ để tia lửa lúc đông quái không chiếm hết.
            int first = frames == pickupFrames ? 0 : 4;
            int last = first == 0 ? 4 : slots.Length;
            var slot = RentSlot(first, last);
            if (slot == null) return;
            slot.Art.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            slot.Art.transform.localScale = Vector3.one * scale;
            slot.Art.color = color;
            slot.Art.sprite = frames[0];
            slot.Art.flipX = slot.Art.flipY = false;
            slot.Art.sortingOrder = 30;
            slot.Frames = frames;
            slot.Speed = speed;
            slot.Frame = 0;
        }

        // Tìm trong đoạn từ first đến trước last.
        // Chỉ tạo bộ vẽ nếu chưa có, nếu tất cả đang bận thì bỏ qua hiệu ứng mới.
        Slot RentSlot(int first, int last)
        {
            for (int i = first; i < last; i++)
            {
                if (slots[i]?.Art.enabled == true) continue;
                if (slots[i] == null)
                {
                    var art = new GameObject("Effect").AddComponent<SpriteRenderer>();
                    art.transform.SetParent(transform, false);
                    slots[i] = new Slot { Art = art };
                }

                var slot = slots[i];
                slot.Art.enabled = true;
                slot.Frames = null;
                slot.Age = 0f;
                return slot;
            }
            return null;
        }

        // Dư ảnh chỉ giảm độ đục. Với hoạt ảnh, lấy tuổi nhân số khung mỗi giây để tìm sprite hiện tại.
        void Update()
        {
            foreach (var slot in slots)
            {
                if (slot?.Art.enabled != true) continue;
                if (slot.Frames == null)
                {
                    slot.Age += Time.deltaTime;
                    var color = slot.Art.color;
                    color.a = 0.48f * Mathf.Clamp01(1f - slot.Age / EchoLifetime);
                    slot.Art.color = color;
                    if (slot.Age >= EchoLifetime) slot.Art.enabled = false;
                    continue;
                }
                slot.Age += Time.deltaTime * slot.Speed;
                // Nhân thời gian đã điều chỉnh với số khung mỗi
                // giây rồi lấy phần nguyên để chọn ảnh trong dãy.
                int frame = (int)(slot.Age * FramesPerSecond);
                if (frame >= slot.Frames.Length)
                {
                    slot.Art.enabled = false;
                    slot.Frames = null;
                }
                else if (frame != slot.Frame)
                {
                    slot.Art.sprite = slot.Frames[frame];
                    slot.Frame = frame;
                }
            }
        }

        // Hủy các sprite được tạo khi cắt ảnh để giải phóng tài nguyên cùng scene.
        void OnDestroy()
        {
            if (instance == this) instance = null;
            DestroyFrames(hitFrames);
            DestroyFrames(pickupFrames);
            DestroyFrames(splashFrames);
        }

        // Giải phóng các Sprite được cắt bằng Sprite.Create khi rời scene,
        // kể cả lúc chỉ nạp được một số bộ hình.
        static void DestroyFrames(Sprite[] frames)
        {
            if (frames == null) return;
            foreach (var frame in frames) Destroy(frame);
        }
    }
}

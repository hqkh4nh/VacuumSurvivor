using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Tái sử dụng các bản sao của cùng một prefab. Hàng đợi idle chứa những đối tượng đã tắt.
    public class GameObjectPool : MonoBehaviour
    {
        [SerializeField] GameObject prefab;
        [SerializeField] int initialSize = 32;

        readonly Queue<GameObject> idle = new Queue<GameObject>();

        public GameObject Prefab { get => prefab; set => prefab = value; }

        void Awake() => Prewarm();

        // Tạo sẵn đến initialSize để giảm số lần Instantiate trong lúc chơi. Đây chỉ là số dự trữ ban đầu.
        public void Prewarm()
        {
            if (prefab == null) return;
            while (idle.Count < initialSize) idle.Enqueue(CreateNew());
        }

        GameObject CreateNew()
        {
            var obj = Instantiate(prefab, transform);
            obj.SetActive(false);
            return obj;
        }

        // Nếu hết đối tượng rảnh thì tạo thêm. Đặt vị trí trước khi bật vì SetActive(true) có thể gọi OnEnable ngay.
        public GameObject Get(Vector3 position)
        {
            var obj = idle.Count > 0 ? idle.Dequeue() : CreateNew();
            obj.transform.position = position;
            obj.SetActive(true);
            return obj;
        }

        // Tắt và trả về cuối hàng đợi. Bên mượn cần khởi tạo lại máu, màu hoặc bộ đếm ở lần dùng tiếp theo.
        public void Return(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            idle.Enqueue(obj);
        }
    }
}

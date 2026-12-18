using UnityEngine;

namespace VacuumSurvivor
{
    /// Một hạt bụi trên sàn có giá trị tích lũy và tốc độ bay riêng. PlayerMagnet điều khiển lúc kéo và thu.
    public class Dust : MonoBehaviour
    {
        public int Value { get; private set; } = 1;
        public GameObjectPool Pool { get; set; }

        float pullSpeed;

        // Đặt lại tốc độ vì đối tượng được tái sử dụng sau mỗi lần nhặt.
        public void Init(int value)
        {
            Value = value;
            pullSpeed = 0f;
        }

        public void PullToward(Vector3 target)
        {
            pullSpeed += Time.deltaTime * 14f;   // Gia tốc 14 đơn vị/giây² khiến hạt bay nhanh dần.
            transform.position = Vector3.MoveTowards(transform.position, target, pullSpeed * Time.deltaTime);
        }

        public void ReturnToPool()
        {
            if (Pool != null) Pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}

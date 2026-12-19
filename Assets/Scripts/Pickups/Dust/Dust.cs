using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Một hạt bụi trên sàn có giá trị tích lũy và tốc độ bay riêng. PlayerMagnet điều khiển lúc kéo và thu.
    /// </summary>
    public class Dust : MonoBehaviour
    {
        public int Value { get; private set; } = 1;  // Số đơn vị bụi được ghi nhận khi nhặt hạt này.
        public GameObjectPool Pool { get; set; }  // Nơi nhận lại hạt sau khi được hút.

        float pullSpeed;  // Tốc độ bay về robot tại thời điểm hiện tại.

        // Đặt lại tốc độ vì đối tượng được tái sử dụng sau mỗi lần nhặt.
        public void Init(int value)
        {
            Value = value;
            pullSpeed = 0f;
        }

        // target là vị trí robot. MoveTowards giới hạn quãng đường mỗi khung để hạt dừng đúng tại đích.
        public void PullToward(Vector3 target)
        {
            pullSpeed += Time.deltaTime * 14f;  // Gia tốc 14 đơn vị/giây² khiến hạt bay nhanh dần.
            transform.position = Vector3.MoveTowards(transform.position, target, pullSpeed * Time.deltaTime);
        }

        // Khi đã cộng giá trị bụi cho robot, trả hạt về kho hoặc tắt nó nếu được tạo lẻ.
        public void ReturnToPool()
        {
            if (Pool != null) Pool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}

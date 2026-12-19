using UnityEngine;

namespace VacuumSurvivor
{
    // Hàm vẽ đường dùng chung cho luồng hút và sóng còi. Taper quy định độ dày thay đổi dọc đường.
    internal static class EffectLines
    {
        // Đường cong bề rộng theo chiều dài nét.
        // Đầu nét rộng 15%, đạt 100% ở vị trí 65% rồi thu về 30% cuối nét.
        static readonly AnimationCurve Taper = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0.3f));

        // Tạo đường con dưới parent. points là số đỉnh, order là thứ tự vẽ,
        // material dùng chung cho các đường của hiệu ứng.
        internal static LineRenderer Create(Transform parent, string name, Material material, int points, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            // Dùng tọa độ cục bộ để đường di chuyển và đổi kích thước cùng đối tượng cha.
            line.useWorldSpace = false;
            line.positionCount = points;
            line.numCapVertices = 6;
            line.numCornerVertices = 4;
            line.sortingOrder = order;
            line.widthCurve = Taper;
            return line;
        }

        // Chuyển góc tính bằng radian và bán kính thành tọa độ XY quanh tâm.
        internal static Vector3 Polar(float angle, float radius) => new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
    }
}

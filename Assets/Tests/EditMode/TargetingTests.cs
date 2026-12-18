using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VacuumSurvivor;

// Dùng tọa độ và vận tốc giả lập để kiểm tra ngắm đón đầu và tìm mục tiêu gần nhất mà không cần tạo quái.
public class TargetingTests
{
    [Test]
    public void Leads_lateral_motion_and_caps_the_prediction()
    {
        var offset = new Vector2(6f, 0f);
        Assert.That(Targeting.Lead(offset, Vector2.zero, 13f), Is.EqualTo(offset));
        Assert.That(Targeting.Lead(offset, Vector2.up * 4f, 13f), Is.EqualTo(new Vector2(6f, 1.4f)));
    }

    [Test]
    public void Picks_the_closest_point()
    {
        var points = new List<Vector2> { new Vector2(5f, 0f), new Vector2(1f, 0f), new Vector2(3f, 0f) };
        Assert.AreEqual(1, Targeting.Nearest(Vector2.zero, points));
    }

    // Danh sách trống phải trả -1 vì chỉ số 0 đã đại diện cho mục tiêu đầu tiên.
    [Test]
    public void Empty_returns_minus_one()
    {
        Assert.AreEqual(-1, Targeting.Nearest(Vector2.zero, new List<Vector2>()));
    }

    [Test]
    public void Single_point_returns_zero()
    {
        var points = new List<Vector2> { new Vector2(9f, 9f) };
        Assert.AreEqual(0, Targeting.Nearest(Vector2.zero, points));
    }

    // Dời gốc đo khỏi (0, 0) để chắc chắn khoảng cách được tính từ vị trí truyền vào.
    [Test]
    public void Measures_from_the_given_origin()
    {
        var points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(10f, 10f) };
        Assert.AreEqual(1, Targeting.Nearest(new Vector2(11f, 11f), points));
    }
}

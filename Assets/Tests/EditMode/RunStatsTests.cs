using NUnit.Framework;
using VacuumSurvivor;
using UnityEngine;

// Kiểm tra dữ liệu dùng để tính điểm và phần thưởng khi thắng.
public class RunStatsTests
{
    // Khi nhặt 100 bụi và tăng nhiều cấp, sự kiện tính điểm phải báo đủ 100 dù thanh tiến độ chỉ còn phần dư.
    [Test]
    public void DustCollectionReportsFullPickupEvenWhenItSpansLevels()
    {
        var robot = new GameObject("Robot");
        var stats = robot.AddComponent<PlayerStats>();
        int collected = 0;
        void Record(int amount) => collected += amount;

        GameEvents.DustCollected += Record;
        try
        {
            stats.AddDust(100);
            Assert.Greater(stats.Level, 2);
            Assert.AreEqual(100, collected);
        }
        finally
        {
            GameEvents.DustCollected -= Record;
            Object.DestroyImmediate(robot);
        }
    }

    // Với 100 bụi, 50 quái và 300 giây, điểm cơ bản là 1.850. Thắng mới cộng thêm 5.000.
    [Test]
    public void Score_without_win_bonus()
    {
        var s = new RunStats { dust = 100, kills = 50, seconds = 300 };
        Assert.AreEqual(100 * 10 + 50 * 5 + 300 * 2, s.Score(false));
    }

    [Test]
    public void Score_with_win_bonus_adds_5000()
    {
        var s = new RunStats { dust = 100, kills = 50, seconds = 300 };
        Assert.AreEqual(s.Score(false) + 5000, s.Score(true));
    }

    [Test]
    public void All_zero_loss_scores_zero()
    {
        Assert.AreEqual(0, new RunStats().Score(false));
    }
}

namespace VacuumSurvivor
{
    // Mã dùng chung giữa thẻ, WeaponManager và HUD. Theo thứ tự là lực hút, chổi quay, vòi xịt, vệt lau,
    // tia LIDAR và còi. Unity lưu enum theo số nên cần giữ thứ tự khi đã gán trong prefab.
    public enum WeaponKind { Suction, Orbit, Projectile, Trail, Laser, Push }
}

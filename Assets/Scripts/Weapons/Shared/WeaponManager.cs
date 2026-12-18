using UnityEngine;

namespace VacuumSurvivor
{
    /// Keeps the robot's weapons available to upgrades and the equipment bar.
    public class WeaponManager : MonoBehaviour
    {
        WeaponBase[] weapons;

        void Awake() => weapons = GetComponentsInChildren<WeaponBase>(true);

        public WeaponBase GetWeapon(WeaponKind kind)
        {
            foreach (var weapon in weapons)
                if (weapon != null && weapon.Kind == kind) return weapon;
            return null;
        }

        public void AcquireOrUpgrade(WeaponKind kind)
        {
            var weapon = GetWeapon(kind);
            if (weapon == null) return;

            if (weapon.Owned) weapon.LevelUp();
            else weapon.Owned = true;
            GameEvents.RaiseWeapons();
        }
    }
}

using UnityEngine;

namespace NIC2.Prototype
{
    [CreateAssetMenu(fileName = "UnitDefinition", menuName = "NIC-2/Unit Definition")]
    public sealed class SandboxUnitDefinition : ScriptableObject
    {
        public string unitId;
        public string displayName;
        public int cost = 100;
        public int maxHp = 100;
        public int morale = 100;
        public int combatAbility = 100;
        public int moveRange = 3;
        public int attackRange = 2;
        public int damage = 25;
        public int visionRange = 5;
        public bool hasRadar;
        public bool isArtillery;
        public bool isVehicle;
        public bool isAircraft;
        public bool canAttackAir;
        public string modelResourcePath;
        // New NIC mechanics
        public int ammo = 5;
        public int maxAmmo = 5;
        public int fuel = 5;
        public int armor = 0;
        public int ap = 0;
        public int suppression = 0;

        public SandboxSoldierProfile CreateProfile()
        {
            return new SandboxSoldierProfile(displayName, maxHp, morale, combatAbility, moveRange,
                attackRange, damage, true, visionRange, false, hasRadar, isArtillery,
                ammo, maxAmmo, fuel, armor, ap, suppression, isVehicle, isAircraft, canAttackAir);
        }
    }
}

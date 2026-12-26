namespace NIC2.Prototype
{
    /// <summary>Balanced, player-ready soldier definition used by the sandbox roster.</summary>
    public sealed class SandboxSoldierProfile
    {
        public string DisplayName { get; private set; }
        public int MaxHp { get; private set; }
        public int Morale { get; private set; }
        public int CombatAbilityPercent { get; private set; }
        public int MoveRange { get; private set; }
        public int AttackRange { get; private set; }
        public int AttackDamage { get; private set; }
        public int VisionRange { get; private set; }
        public bool HasAmbushPassive { get; private set; }
        public bool HasRadar { get; private set; }
        public bool IsArtillery { get; private set; }
        public bool IsVehicle { get; private set; }
        public bool IsAircraft { get; private set; }
        public bool CanAttackAir { get; private set; }
        public bool IsAvailableToPlayer { get; private set; }
        public int Ammo { get; private set; }
        public int MaxAmmo { get; private set; }
        public int Fuel { get; private set; }
        public int Armor { get; private set; }
        public int AP { get; private set; }
        public int Suppression { get; private set; }

        public static readonly SandboxSoldierProfile AllRounder = new SandboxSoldierProfile(
            "Lính toàn diện", 100, 100, 100, 3, 2, 25, true, 5, false, false, false, 5, 5, 5, 0, 0, 0);

        public static readonly SandboxSoldierProfile GuestAi = new SandboxSoldierProfile(
            "Khách mời", 100, 100, 60, 2, 2, 0, false, 0, false, false, false, 0, 0, 0, 0, 0, 0);

        public static readonly SandboxSoldierProfile Radar = new SandboxSoldierProfile(
            "Lính Radar", 80, 100, 75, 3, 1, 15, true, 5, false, true, false, 10, 0, 0, 0, 0, 0);

        public static readonly SandboxSoldierProfile Artillery = new SandboxSoldierProfile(
            "Lính pháo", 90, 100, 85, 2, 4, 20, true, 4, false, false, true, 5, 0, 2, 0, 0, 0);

        public static readonly SandboxSoldierProfile Tank = new SandboxSoldierProfile(
            "Xe tăng (Tank Test)", 180, 100, 100, 3, 3, 45, true, 5, false, false, false, 8, 8, 6, 20, 0, 0, true);

        public static readonly SandboxSoldierProfile FighterAircraft = new SandboxSoldierProfile(
            "Máy bay chiến đấu", 95, 100, 100, 5, 3, 38, true, 6, false, true, false, 6, 6, 8, 5, 0, 0, false, true, true);

        public static readonly SandboxSoldierProfile AntiAir = new SandboxSoldierProfile(
            "Phòng không (AA)", 95, 100, 95, 2, 4, 35, true, 6, false, true, false, 6, 6, 4, 5, 0, 0, false, false, true);

        public SandboxSoldierProfile(string displayName, int maxHp, int morale, int combatAbilityPercent,
            int moveRange, int attackRange, int attackDamage, bool isAvailableToPlayer, int visionRange = 5,
            bool hasAmbushPassive = false, bool hasRadar = false, bool isArtillery = false,
            int ammo = 0, int maxAmmo = 0, int fuel = 0, int armor = 0, int ap = 0, int suppression = 0,
            bool isVehicle = false, bool isAircraft = false, bool canAttackAir = false)
        {
            DisplayName = displayName;
            MaxHp = maxHp;
            Morale = morale;
            CombatAbilityPercent = combatAbilityPercent;
            MoveRange = moveRange;
            AttackRange = attackRange;
            AttackDamage = attackDamage;
            VisionRange = visionRange;
            HasAmbushPassive = hasAmbushPassive;
            HasRadar = hasRadar;
            IsArtillery = isArtillery;
            IsVehicle = isVehicle;
            IsAircraft = isAircraft;
            CanAttackAir = canAttackAir;
            IsAvailableToPlayer = isAvailableToPlayer;
            Ammo = ammo;
            MaxAmmo = maxAmmo;
            Fuel = fuel;
            Armor = armor;
            AP = ap;
            Suppression = suppression;
        }
    }
}

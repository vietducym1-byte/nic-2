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
        public bool IsAvailableToPlayer { get; private set; }

        public static readonly SandboxSoldierProfile AllRounder = new SandboxSoldierProfile(
            "Lính toàn diện", 100, 100, 100, 3, 2, 25, true);

        public static readonly SandboxSoldierProfile GuestAi = new SandboxSoldierProfile(
            "Khách mời", 100, 100, 60, 2, 2, 0, false);

        public static readonly SandboxSoldierProfile Radar = new SandboxSoldierProfile(
            "Lính Radar", 80, 100, 75, 3, 1, 15, true, 8, false, true, false);

        public static readonly SandboxSoldierProfile Artillery = new SandboxSoldierProfile(
            "Lính pháo", 90, 100, 85, 2, 4, 20, true, 4, false, false, true);

        public SandboxSoldierProfile(string displayName, int maxHp, int morale, int combatAbilityPercent,
            int moveRange, int attackRange, int attackDamage, bool isAvailableToPlayer, int visionRange = 5,
            bool hasAmbushPassive = false, bool hasRadar = false, bool isArtillery = false)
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
            IsAvailableToPlayer = isAvailableToPlayer;
        }
    }
}

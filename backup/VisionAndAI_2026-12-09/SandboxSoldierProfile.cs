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
        public bool IsAvailableToPlayer { get; private set; }

        public static readonly SandboxSoldierProfile AllRounder = new SandboxSoldierProfile(
            "Lính toàn diện", 100, 100, 100, 3, 2, 25, true);

        public static readonly SandboxSoldierProfile GuestAi = new SandboxSoldierProfile(
            "Khách mời", 100, 100, 60, 2, 2, 0, false);

        public SandboxSoldierProfile(string displayName, int maxHp, int morale, int combatAbilityPercent,
            int moveRange, int attackRange, int attackDamage, bool isAvailableToPlayer, int visionRange = 5)
        {
            DisplayName = displayName;
            MaxHp = maxHp;
            Morale = morale;
            CombatAbilityPercent = combatAbilityPercent;
            MoveRange = moveRange;
            AttackRange = attackRange;
            AttackDamage = attackDamage;
            VisionRange = visionRange;
            IsAvailableToPlayer = isAvailableToPlayer;
        }
    }
}

using NUnit.Framework;
using NIC2.Prototype;

namespace NIC2.Prototype.Tests
{
    public class SandboxSoldierProfileTests
    {
        [Test]
        public void AllRounderProfile_HasOfficialNameAndBalancedCombatStats()
        {
            SandboxSoldierProfile profile = SandboxSoldierProfile.AllRounder;

            Assert.AreEqual("Lính toàn diện", profile.DisplayName);
            Assert.AreEqual(100, profile.MaxHp);
            Assert.AreEqual(100, profile.Morale);
            Assert.AreEqual(100, profile.CombatAbilityPercent);
            Assert.AreEqual(3, profile.MoveRange);
            Assert.AreEqual(2, profile.AttackRange);
            Assert.AreEqual(25, profile.AttackDamage);
        }

        [Test]
        public void AllRounderProfile_IsUsableOnPlayerSide()
        {
            Assert.IsTrue(SandboxSoldierProfile.AllRounder.IsAvailableToPlayer);
        }
    }
}

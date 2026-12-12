using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using static EternalWars.Core.Domain.Battles.BattleSide;

namespace EternalWars.Core.Tests.Battles;

/// <summary>The share of its damage a shot keeps, shown beside the shoot cursor (ADR-553).</summary>
public class ShotFactorTests
{
    [Theory]
    [InlineData(0, false, "1/1")]
    [InlineData(1, false, "7/8")]
    [InlineData(2, false, "3/4")]
    [InlineData(4, false, "1/2")]
    [InlineData(6, false, "1/4")]
    [InlineData(7, false, "1/8")]
    [InlineData(0, true, "1/2")]
    [InlineData(1, true, "7/16")]
    [InlineData(4, true, "1/4")]
    [InlineData(7, true, "1/16")]
    public void ThePenaltyAndDarkness_MakeOneFractionInLowestTerms(int penaltyEighths, bool dimmed, string shown)
    {
        Assert.Equal(shown, ShotFactor.FromPenalty(penaltyEighths, dimmed).ToString());
    }

    [Theory]
    [InlineData(6, 8, 3, 4)]
    [InlineData(8, 8, 1, 1)]
    [InlineData(0, 8, 0, 1)]
    [InlineData(10, 32, 5, 16)] // reduces to sixteenths
    [InlineData(7, 32, 1, 4)] // finer than sixteenths: rounded to the nearest, 3.5 up to 4/16
    public void Of_ReducesAndCapsTheDenominator(int numerator, int denominator, int top, int bottom)
    {
        Assert.Equal(new ShotFactor(top, bottom), ShotFactor.Of(numerator, denominator));
    }

    [Fact]
    public void Of_NeverRoundsADamagingShotToNothing_NorShowsAboveOne()
    {
        Assert.Equal(new ShotFactor(1, 16), ShotFactor.Of(1, 100));
        Assert.Equal(ShotFactor.Whole, ShotFactor.Of(9, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() => ShotFactor.Of(1, 0));
        Assert.True(ShotFactor.Of(7, 8).IsPenalty);
        Assert.False(ShotFactor.Whole.IsPenalty);
    }

    [Theory]
    [InlineData(11, 0)] // 9 cells between: no penalty
    [InlineData(12, 1)] // 10 cells: 1/8
    [InlineData(22, 2)] // 20 cells: 2/8
    public void For_AShot_IsWhatTheDamageCalculatorKeeps(int x, int eighths)
    {
        var battle = TestBattle.Create();
        var shooter = battle.Add(Attacker, TestBattle.Fixed("s", 16, shots: 5), 10, 0, 0);
        var target = battle.Add(Defender, TestBattle.Fixed("t", 1, health: 1000), 1, x, 0);

        var factor = ShotFactor.For(battle.State, shooter, target);

        Assert.Equal(ShotFactor.FromPenalty(eighths, dimmed: false), factor);
        Assert.True(BattleGrid.CanShoot(battle.State, shooter, target, out var penalty));
        var whole = DamageCalculator.Damage(battle.State, shooter, target, new HitModifiers(16, IsRanged: true));
        var shot = DamageCalculator.Damage(battle.State, shooter, target, new HitModifiers(16, IsRanged: true, PenaltyEighths: penalty));
        Assert.Equal(whole * factor!.Value.Numerator / factor.Value.Denominator, shot);
    }

    [Fact]
    public void For_CoverAndMarksmanship_CountAsTheShotCountsThem()
    {
        var battle = TestBattle.Create(attackerBonuses: HeroBattleBonuses.None with { MarksmanshipEighths = 2 });
        var shooter = battle.Add(Attacker, TestBattle.Fixed("s", 10, shots: 5), 1, 0, 0);
        var target = battle.Add(Defender, TestBattle.Fixed("t", 1), 1, 22, 0); // 20 cells: 2/8, taken off by Basic Marksmanship

        Assert.Equal(ShotFactor.Whole, ShotFactor.For(battle.State, shooter, target));
        Assert.Equal(
            ShotFactor.FromPenalty(BattleGrid.RangedPenaltyEighths(battle.State, shooter, target), dimmed: false),
            ShotFactor.For(battle.State, shooter, target));
    }

    [Fact]
    public void For_AShotIntoDarkness_IsHalvedAgain_AsTheDamage()
    {
        var spell = SpellCatalog.Default.Get("shadow.darkness");
        var battle = TestBattle.Create(attackerCaster: new BattleCaster(0, 1, [new KnownSpell(spell, 1, spell.Mana)], null, 100));
        var archer = battle.Add(Attacker, TestBattle.Fixed("archer", 16, shots: 10), 10, 0, 10);
        var enemy = battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 1000), 1, 20, 10); // 18 cells between: 1/8
        battle.StartWith(archer);
        var before = DamageCalculator.Damage(battle.State, archer, enemy, new HitModifiers(16, IsRanged: true, PenaltyEighths: 1));
        Assert.Equal(new ShotFactor(7, 8), ShotFactor.For(battle.State, archer, enemy));

        Assert.Null(battle.Engine.Cast(Attacker, "shadow.darkness", null, new CellPosition(20, 10)));

        Assert.Equal(new ShotFactor(7, 16), ShotFactor.For(battle.State, archer, enemy));
        Assert.Equal(before / 2, DamageCalculator.Damage(battle.State, archer, enemy, new HitModifiers(16, IsRanged: true, PenaltyEighths: 1)));
    }

    [Fact]
    public void For_ATargetOutOfReach_HasNone()
    {
        var battle = TestBattle.Create(width: 100);
        var shooter = battle.Add(Attacker, TestBattle.Fixed("s", 10, shots: 5), 1, 0, 0);
        var target = battle.Add(Defender, TestBattle.Fixed("t", 1), 1, 82, 0); // 80 cells: 8/8, cannot be shot

        Assert.Null(ShotFactor.For(battle.State, shooter, target));
    }

    [Fact]
    public void TheShootCursor_CarriesTheFactor_AndItsBadgeShowsItOnlyBelowOne()
    {
        var battle = TestBattle.Create();
        var archer = battle.Add(Attacker, TestBattle.Fixed("archer", 1, shots: 5), 1, 0, 0);
        var near = battle.Add(Defender, TestBattle.Fixed("near", 1), 1, 6, 6);
        var far = battle.Add(Defender, TestBattle.Fixed("far", 1), 1, 22, 0); // 20 cells between: 2/8, nothing on the line
        battle.StartWith(archer);

        var nearChoice = BattleCursors.Choice(battle.State, acting: true, armedSpell: null, new ShootAction(near.Id));
        var farChoice = BattleCursors.Choice(battle.State, acting: true, armedSpell: null, new ShootAction(far.Id));

        Assert.Equal(new CursorChoice(GameCursor.Shoot, Shot: ShotFactor.Whole), nearChoice);
        Assert.Null(CursorBadge.Text(nearChoice));
        Assert.Equal(GameCursor.Shoot, farChoice.Cursor);
        Assert.Equal("3/4", CursorBadge.Text(farChoice));
        Assert.Equal(new CursorChoice(GameCursor.Walk), BattleCursors.Choice(battle.State, true, null, BattleTargeting.ActionAt(battle.State, new CellPosition(4, 4))));
        Assert.Equal(new CursorChoice(GameCursor.Busy), BattleCursors.Choice(battle.State, acting: false, null, new ShootAction(far.Id)));
    }

    [Fact]
    public void TheFractionsBadge_DrawsItsSlash()
    {
        var badge = CursorBadge.Layout("1/2");

        Assert.Equal(CursorBadge.Layout("123").GetLength(1), badge.GetLength(1)); // three glyphs wide, as three digits
        Assert.Equal(BadgePixel.Digit, badge[3, 23]); // the slash's top right: the second glyph starts at 3 + 12, its fifth column at + 8
        Assert.Equal(BadgePixel.Plate, badge[3, 15]); // its top left is empty
        Assert.Equal(BadgePixel.Digit, badge[3 + 13, 15]); // its foot, the font's last row
    }
}

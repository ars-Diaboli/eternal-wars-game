using System.Collections.ObjectModel;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// A stack's buffs and curses (<see cref="BattleUnit.Spells"/>) with their sum (<see cref="Modifiers"/>) and the side controlling the stack
/// (<see cref="Controller"/>) kept until the list changes: both are read under every damage roll, AI estimate and side check, so they are not
/// worked out again each time.
/// </summary>
internal sealed class ActiveSpellList : Collection<ActiveSpell>
{
    private SpellModifiers? _modifiers;

    private BattleSide? _controller;

    private bool _controllerKnown;

    /// <summary>What the spells change, all added up.</summary>
    public SpellModifiers Modifiers => _modifiers ??= Count == 0 ? SpellModifiers.None : this.Aggregate(SpellModifiers.None, (total, s) => total + s.Modifiers);

    /// <summary>
    /// The caster of the newest spell that controls the stack (<see cref="SpellStatus.Controlled"/>, ADR-150), or null when none does
    /// (<see cref="BattleUnit.Side"/>).
    /// </summary>
    public BattleSide? Controller
    {
        get
        {
            if (!_controllerKnown)
            {
                _controller = null;
                for (var i = Count - 1; i >= 0; i--)
                {
                    if (this[i].Modifiers.Has(SpellStatus.Controlled))
                    {
                        _controller = this[i].Caster;
                        break;
                    }
                }

                _controllerKnown = true;
            }

            return _controller;
        }
    }

    public void AddRange(IEnumerable<ActiveSpell> spells)
    {
        foreach (var spell in spells.ToList())
        {
            Add(spell);
        }
    }

    public int RemoveAll(Func<ActiveSpell, bool> match)
    {
        var removed = 0;
        for (var i = Count - 1; i >= 0; i--)
        {
            if (match(this[i]))
            {
                RemoveAt(i);
                removed++;
            }
        }

        return removed;
    }

    protected override void InsertItem(int index, ActiveSpell item)
    {
        base.InsertItem(index, item);
        Changed();
    }

    protected override void SetItem(int index, ActiveSpell item)
    {
        base.SetItem(index, item);
        Changed();
    }

    protected override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        Changed();
    }

    protected override void ClearItems()
    {
        base.ClearItems();
        Changed();
    }

    /// <summary>Forgets what was worked out from the spells.</summary>
    private void Changed()
    {
        _modifiers = null;
        _controllerKnown = false;
    }
}

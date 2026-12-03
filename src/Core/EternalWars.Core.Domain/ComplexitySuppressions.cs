// The complexity ratchet (ADR-469): the methods of this project above CodeMetricsConfig.txt's CA1502 threshold, each by name with why it stays.
// A method leaves this list once it is split; nothing new joins it without an ADR.
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.Game.GameStateDigest.Describe(EternalWars.Core.Domain.Game.GameState,System.Int32)~System.String",
    Justification = "A flat list of every digested field with its version gates; splitting it risks changing a pinned digest (ADR-469).")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.Editing.Checks.ObjectCheck.Check(EternalWars.Core.Domain.Game.GameState)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.AI.DecisionResponder.ResolvePending(EternalWars.Core.Domain.Common.PlayerId)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.Objects.MapObjectDefinition.Validate",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.Cursors.AdventureCursors.For(EternalWars.Core.Domain.Game.GameState,EternalWars.Core.Domain.Common.PlayerId,System.Nullable{EternalWars.Core.Domain.Common.HeroId},EternalWars.Core.Domain.Common.MapPosition,EternalWars.Core.Domain.Pathfinding.HeroPath,System.Boolean)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.MapEvents.MapEventEvaluator.Read(EternalWars.Core.Domain.Game.GameState,EternalWars.Core.Domain.MapEvents.EventScope,EternalWars.Core.Domain.MapEvents.QuantityExpr)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

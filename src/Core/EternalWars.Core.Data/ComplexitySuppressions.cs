// The complexity ratchet (ADR-469): the methods of this project above CodeMetricsConfig.txt's CA1502 threshold, each by name with why it stays.
// A method leaves this list once it is split; nothing new joins it without an ADR.
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Data.Maps.MapFileSummary.Peek(System.ReadOnlySpan{System.Byte})",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Data.Stamps.StampSerializer.ToFragment(EternalWars.Core.Data.Stamps.StampDocument,EternalWars.Core.Domain.Game.GameState)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

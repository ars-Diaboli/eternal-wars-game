// The complexity ratchet (ADR-469): the methods of this project above CodeMetricsConfig.txt's CA1502 threshold, each by name with why it stays.
// A method leaves this list once it is split; nothing new joins it without an ADR.
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Godot.UI.Hud.AdventureInputController.Handle(Godot.InputEvent)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Godot.UI.Hud.TownScreen.TownScreenPanel.DetailCard(EternalWars.Core.Domain.Towns.Town,System.Collections.Generic.IReadOnlyDictionary{System.String,EternalWars.Core.Domain.Towns.BuildingNode},EternalWars.Core.Domain.Towns.DwellingChoice)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Godot.UI.Widgets.BevelFrame.Refresh",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

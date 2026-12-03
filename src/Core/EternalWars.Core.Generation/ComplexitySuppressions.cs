// The complexity ratchet (ADR-469): the methods of this project above CodeMetricsConfig.txt's CA1502 threshold, each by name with why it stays.
// A method leaves this list once it is split; nothing new joins it without an ADR.
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Generation.TemplateValidator.ValidateZone(EternalWars.Core.Generation.MapTemplate,EternalWars.Core.Generation.TemplateZone,EternalWars.Core.Domain.Game.ContentCatalogs,System.Action{System.String},System.Action{System.String})",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Generation.ConnectionPlacer.CutPassages(EternalWars.Core.Generation.GeneratedMap,EternalWars.Core.Generation.TemplateConnection,EternalWars.Core.Generation.ConnectionGuard,EternalWars.Core.Domain.Objects.ObjectColour,System.Int32,System.Int32,System.Int32,EternalWars.Core.Domain.Common.GameRandom,EternalWars.Core.Domain.Creatures.CreatureCatalog,System.Boolean,System.Collections.Generic.List{EternalWars.Core.Domain.Common.MapPosition},System.Int32)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Generation.TreasurePlacer.TryPocket(EternalWars.Core.Generation.GeneratedMap,EternalWars.Core.Generation.TreasurePlacer.ZoneContext,System.Collections.Generic.List{EternalWars.Core.Generation.TreasurePlacer.Part},System.Boolean,System.Boolean,EternalWars.Core.Domain.Common.MapPosition)",
    Justification = "Above the threshold when it went from 40 to 30 (ADR-472); split when it is next changed, then removed from this list.")]

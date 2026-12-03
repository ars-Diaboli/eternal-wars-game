// The complexity ratchet (ADR-469): the methods of this project above CodeMetricsConfig.txt's CA1502 threshold, each by name with why it stays.
// A method leaves this list once it is split; nothing new joins it without an ADR.
using System.Diagnostics.CodeAnalysis;

[assembly: SuppressMessage(
    "Maintainability", "CA1502:Avoid excessive complexity",
    Scope = "member", Target = "~M:EternalWars.Core.Domain.Game.GameStateDigest.Describe(EternalWars.Core.Domain.Game.GameState,System.Int32)~System.String",
    Justification = "A flat list of every digested field with its version gates; splitting it risks changing a pinned digest (ADR-469).")]

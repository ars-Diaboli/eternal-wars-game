namespace EternalWars.Godot.Shared.Towns;

/// <summary>What <see cref="TownScene3D.Open"/> did (ADR-558).</summary>
public enum TownSceneShow
{
    /// <summary>The town's type has no layout (or the town is gone): the scene is closed, the screen shows the painting.</summary>
    None,

    /// <summary>The town shows in its layout.</summary>
    Shown,

    /// <summary>The layout loads first: a town already shown stays under it, the screen shows a loading panel until <see cref="TownScene3D.LayoutLoaded"/>.</summary>
    Loading,
}

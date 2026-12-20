using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// A stack has a plate in its side’s colour and a guard model where available. The fallback uses the creature’s
/// <see cref="PlaceholderFigure"/> (its kind and weapons, its colour from the creature id, its shield in the side's colour; flyers hover) facing
/// the enemy side, the stack count, the top creature's health bar (ADR-145) and an active-unit ring. The ballista has a wheeled stock and drawn bow.
/// Other machines use a barrel, tent roof or cart wheels. A machine's footprint is one
/// column (1 × 3 or 1 × 2, ADR-073); its model is sized by the footprint's length and overhangs the grid's edge.
/// <see cref="BattleView3D"/> moves and animates it; the view never reads the core state itself.
/// </summary>
public partial class BattleUnitView : Node3D
{
    private readonly MeshInstance3D _ring = new() { Visible = false };
    private readonly Label3D _count = new();
    private MeshInstance3D? _figure;
    private StandardMaterial3D _bodyMaterial = null!;

    internal SceneryModel? Guard { private get; set; }
    private readonly List<MeshInstance3D> _guards = [];

    public int Unit { get; private set; }

    public BattleSide Side { get; private set; }

    public CreatureDefinition Creature { get; private set; } = null!;

    /// <summary>Footprint in cells (creatures are square).</summary>
    public int Width { get; private set; }

    public int Height { get; private set; }

    /// <summary>The body, which attacks lunge and hits flash.</summary>
    public Node3D Body { get; } = new() { Name = "Body" };

    /// <summary>Height of the body's centre: where projectiles start and land.</summary>
    public float BodyHeight { get; private set; }

    public Color BaseColor { get; private set; }

    public WarMachineKind? Machine { get; private set; }

    public void Bind(int unit, BattleSide side, CreatureDefinition creature, int count, int width, int height, Color sideColor, WarMachineKind? machine = null)
    {
        Machine = machine;
        Unit = unit;
        Side = side;
        Creature = creature;
        Width = width;
        Height = height;
        Name = $"Unit_{unit}";

        var extent = Math.Max(width, height) * BattleSpace.CellSize;
        var plateMaterial = _plateMaterial;
        plateMaterial.AlbedoColor = sideColor;
        AddChild(new MeshInstance3D
        {
            Mesh = width == height
                ? new CylinderMesh { TopRadius = extent * 0.45f, BottomRadius = extent * 0.45f, Height = 0.04f, Material = plateMaterial }
                : new BoxMesh { Size = new Vector3(width * BattleSpace.CellSize * 0.9f, 0.04f, height * BattleSpace.CellSize * 0.9f), Material = plateMaterial },
            Position = new Vector3(0, 0.02f, 0),
        });

        BaseColor = machine is null ? PlaceholderFigure.ColourOf(creature.Id.Value) : new Color(0.50f, 0.36f, 0.22f);
        var scale = extent / (2 * BattleSpace.CellSize); // 1 for small, 1.5 medium, 2 large
        AddChild(Body);

        // Attackers face +X, defenders −X.
        var facing = side == BattleSide.Attacker ? 1 : -1;
        float bodyHeight;
        if (Guard is { } guard)
        {
            // The painted relief faces +Z. Mirror it across the field so both sides retain a full silhouette.
            BaseColor = Colors.White;
            var bounds = guard.Bounds;
            var fit = extent / Math.Max(bounds.Size.X, bounds.Size.Y * 0.92f);
            var hover = creature.IsFlying ? Hover * scale : 0;
            var foot = bounds.GetCenter() with { Y = bounds.Position.Y };
            var place = new Transform3D(Basis.FromScale(Vector3.One * fit), (Vector3.Up * (hover + 0.04f)) - (foot * fit));
            foreach (var (mesh, part) in guard.Parts)
            {
                var node = new MeshInstance3D { Mesh = mesh, Transform = place * part };
                _guards.Add(node);
                Body.AddChild(node);
            }

            Body.Scale = new Vector3(facing, 1, 1);
            bodyHeight = (hover + (bounds.Size.Y * fit)) * 0.50f;
        }
        else if (machine is null)
        {
            var parts = PlaceholderFigure.Of(creature);
            var size = FigureScale * scale;
            var hover = creature.IsFlying ? Hover * scale : 0;
            var figure = _figure = FigureMesh.Build(parts, size, BaseColor, sideColor);
            figure.Position = new Vector3(0, hover, 0);
            figure.RotationDegrees = new Vector3(0, facing > 0 ? 0 : 180, 0);
            Body.AddChild(figure);
            bodyHeight = hover + (PlaceholderFigure.Height(parts) * size / 2);
        }
        else if (machine == WarMachineKind.Ballista)
        {
            _figure = FigureMesh.Build(Ballista, scale, BaseColor, sideColor);
            _figure.RotationDegrees = new Vector3(0, facing > 0 ? 0 : 180, 0);
            Body.AddChild(_figure);
            bodyHeight = 0.30f * scale;
        }
        else
        {
            _bodyMaterial = new StandardMaterial3D { AlbedoColor = BaseColor, Roughness = 0.8f };
            bodyHeight = 0.2f * scale;
            Body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.4f, 0.55f) * scale, Material = _bodyMaterial }, Position = new Vector3(0, bodyHeight, 0) });
        }

        BodyHeight = bodyHeight;

        // A machine's model is as long as its footprint and sticks out over its side's edge (ADR-073).
        Body.Position = new Vector3(-facing * (Math.Max(width, height) - width) * 0.5f * BattleSpace.CellSize, 0, 0);
        if (machine is { } kind && kind != WarMachineKind.Ballista)
        {
            Body.AddChild(MachinePart(kind, scale, facing, bodyHeight));
            Body.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.18f, 0.08f, 0.08f) * scale, Material = plateMaterial },
                Position = new Vector3(facing * 0.24f * scale, bodyHeight + (0.12f * scale), 0),
            });
        }

        _ring.Mesh = new TorusMesh
        {
            InnerRadius = extent * 0.46f,
            OuterRadius = extent * 0.52f,
            Material = new StandardMaterial3D { AlbedoColor = Colors.White, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
        };
        _ring.Position = new Vector3(0, 0.05f, 0);
        AddChild(_ring);

        _count.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        _count.PixelSize = 0.007f;
        _count.FontSize = 40;
        _count.OutlineSize = 10;
        _count.NoDepthTest = true;
        // Keep the labels centred over the visible figure even at the near corners of the perspective view.
        var up = Guard is null ? Vector3.Up : BattleView3D.ScreenUp;
        // A flyer's wings rise into the next rank. Put its label beside the shoulder, clear of the plate behind.
        var offset = Guard is not null && creature.IsFlying ? (Vector3.Left * facing * extent * 0.54f) - (up * 0.48f) : Vector3.Zero;
        _count.Position = offset + (up * ((bodyHeight * 2) + 0.36f));
        AddChild(_count);
        SetCount(count);

        // The health bar under the count (ADR-145): a dark back and a fill that shrinks towards its left end.
        var barY = (bodyHeight * 2) + 0.14f;
        AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(BarWidth + 0.03f, BarHeight + 0.03f), Material = BarMaterial(new Color(0.05f, 0.05f, 0.05f, 0.85f), 0) },
            Position = offset + (up * barY),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _barFill.Material = _barMaterial;
        _bar.Mesh = _barFill;
        _bar.Position = offset + (up * barY);
        _bar.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(_bar);
        SetHealth(creature.Health);
    }

    /// <summary>A small creature's figure (about one unit high) on its 2 × 2 cells.</summary>
    private const float FigureScale = 0.95f;

    /// <summary>How high a small flyer's figure floats over its plate.</summary>
    private const float Hover = 0.18f;

    private readonly StandardMaterial3D _plateMaterial = new();

    /// <summary>
    /// The stack fights for another side now (a control spell, ADR-150): the plate, shield and nose take that side's colour and the body turns to face
    /// that side's enemy. Only creature stacks change sides.
    /// </summary>
    public void SetSide(BattleSide side, Color sideColor)
    {
        if (side == Side)
        {
            return;
        }

        Side = side;
        _plateMaterial.AlbedoColor = sideColor;
        if (Guard is not null)
        {
            Body.Scale = new Vector3(side == BattleSide.Attacker ? 1 : -1, 1, 1);
            return;
        }

        FigureMesh.Side(_figure!, sideColor);
        Body.RotationDegrees = Body.RotationDegrees with { Y = Body.RotationDegrees.Y + 180 };
    }

    internal void ChangeGuard(SceneryModel model)
    {
        // Texture tiers share geometry, pivots and part order. Leave the live pose and flash alone.
        if (model.Parts.Count == _guards.Count)
        {
            Guard = model;
            for (var i = 0; i < _guards.Count; i++)
            {
                _guards[i].Mesh = model.Parts[i].Mesh;
            }
        }
    }

    private const float BarWidth = 0.6f;
    private const float BarHeight = 0.09f;
    private readonly MeshInstance3D _bar = new() { Name = "HealthBar" };
    private readonly QuadMesh _barFill = new();
    private readonly StandardMaterial3D _barMaterial = BarMaterial(Colors.Green, 1);

    /// <summary>The top creature's hit points (ADR-145): the bar's length, and green, yellow or red.</summary>
    public void SetHealth(int topHealth)
    {
        var fraction = StackHealth.Fraction(topHealth, Creature.Health);
        var width = BarWidth * fraction;
        _barFill.Size = new Vector2(Math.Max(width, 0.001f), BarHeight);
        _barFill.CenterOffset = new Vector3(-(BarWidth - width) / 2, 0, 0);
        _barMaterial.AlbedoColor = StackHealth.Band(topHealth, Creature.Health) switch
        {
            HealthBand.Green => new Color(0.30f, 0.80f, 0.25f),
            HealthBand.Yellow => new Color(0.95f, 0.80f, 0.20f),
            _ => new Color(0.90f, 0.20f, 0.15f),
        };
    }

    /// <summary>An unlit quad that faces the camera and draws over the field; <paramref name="priority"/> puts the fill over the back.</summary>
    private static StandardMaterial3D BarMaterial(Color color, int priority) => new()
    {
        AlbedoColor = color,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        NoDepthTest = true,
        RenderPriority = priority,
    };

    public bool Active
    {
        get => _ring.Visible;
        set => _ring.Visible = value;
    }

    public void SetCount(int count) => _count.Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Flash the body paint alone, leaving team colours and equipment intact.</summary>
    public void TintBody(Color colour)
    {
        if (Guard is not null)
        {
            foreach (var part in _guards)
            {
                part.SetInstanceShaderParameter("battle_flash", 1f - colour.G);
            }
        }
        else if (_figure is not null)
        {
            FigureMesh.Body(_figure, colour);
        }
        else
        {
            _bodyMaterial.AlbedoColor = colour;
        }
    }

    /// <summary>Barrel (offensive machines), roof (tent) or wheels (cart) on top of the machine's box.</summary>
    // A single coloured surface. The two arms pull back to the cord at the tail of the bolt.
    private static readonly FigurePart[] Ballista =
    [
        new(FigureShape.Box, new(0.68f, 0.12f, 0.30f), new(0, 0.18f, 0), default, FigurePaint.Body),
        new(FigureShape.Box, new(0.16f, 0.30f, 0.16f), new(0, 0.30f, 0), default, FigurePaint.Metal),
        new(FigureShape.Box, new(0.81f, 0.12f, 0.14f), new(0, 0.46f, 0), default, FigurePaint.Body),
        new(FigureShape.Box, new(0.25f, 0.13f, 0.15f), new(-0.25f, 0.46f, 0), default, FigurePaint.Side),
        new(FigureShape.Box, new(0.83f, 0.035f, 0.035f), new(0.07f, 0.55f, 0), default, FigurePaint.Bone),
        new(FigureShape.Cylinder, new(0, 0.08f, 0.17f), new(0.54f, 0.55f, 0), new(0, 0, -90), FigurePaint.Metal),
        .. new[] { -1, 1 }.SelectMany(Arm),
    ];

    private static FigurePart[] Arm(int side) =>
    [
        new(FigureShape.Cylinder, new(0.18f, 0.18f, 0.08f), new(0.10f, 0.18f, side * 0.20f), new(90, 0, 0), FigurePaint.Trim),
        new(FigureShape.Cylinder, new(0.12f, 0.12f, 0.09f), new(0.10f, 0.18f, side * 0.21f), new(90, 0, 0), FigurePaint.Gold),
        new(FigureShape.Box, new(0.085f, 0.095f, 0.48f), new(0.17f, 0.46f, side * 0.22f), new(0, -side * 26, 0), FigurePaint.Wood),
        new(FigureShape.Box, new(0.025f, 0.025f, 0.61f), new(-0.13f, 0.47f, side * 0.22f), new(0, side * 42, 0), FigurePaint.Bone),
        new(FigureShape.Box, new(0.12f, 0.12f, 0.09f), new(0.07f, 0.46f, side * 0.43f), default, FigurePaint.Gold),
    ];

    private static MeshInstance3D MachinePart(WarMachineKind kind, float scale, int facing, float height) => kind switch
    {
        WarMachineKind.HealingTent => new MeshInstance3D
        {
            Mesh = new PrismMesh { Size = new Vector3(0.75f, 0.45f, 0.6f) * scale, Material = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.88f, 0.8f) } },
            Position = new Vector3(0, (height * 2) + (0.22f * scale), 0),
        },
        WarMachineKind.AmmoCart => new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.16f * scale, BottomRadius = 0.16f * scale, Height = 0.66f * scale, Material = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.16f, 0.12f) } },
            Position = new Vector3(0, 0.16f * scale, 0),
            RotationDegrees = new Vector3(90, 0, 0),
        },
        _ => new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.07f * scale, BottomRadius = 0.1f * scale, Height = 0.8f * scale, Material = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.25f, 0.28f), Metallic = 0.6f } },
            Position = new Vector3(facing * 0.3f * scale, (height * 2) + (0.1f * scale), 0),
            RotationDegrees = new Vector3(0, 0, -facing * 75),
        },
    };
}

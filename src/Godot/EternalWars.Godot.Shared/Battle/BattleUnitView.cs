using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// A stack has a plate in its side’s colour and a jointed creature or painted guard where available. The fallback uses the creature’s
/// <see cref="PlaceholderFigure"/> (its kind and weapons, its colour from the creature id, its shield in the side's colour; flyers hover) facing
/// the enemy side, the stack count, the top creature's health bar (ADR-145) and an active-unit ring. A machine's footprint is one
/// column (1 × 3 or 1 × 2, ADR-073); its model is sized by the footprint's length and overhangs the grid's edge.
/// <see cref="BattleView3D"/> moves and animates it; the view never reads the core state itself.
/// </summary>
public partial class BattleUnitView : Node3D
{
    private readonly MeshInstance3D _plate = new();
    private static ShaderMaterial? _basePaint;
    private BattleMachine? _engine;
    private Vector3 _rest;
    private Basis _standing = Basis.Identity;
    private readonly Node3D _labels = new() { Name = "Readout" };
    private readonly Label3D _count = new();
    private MeshInstance3D? _figure;

    internal SceneryModel? Guard { private get; set; }
    internal CreatureRig Rig { get; init; }
    private BattleCreature? _rig;
    internal bool HasModel => _rig is not null || _guards.Count > 0;
    internal string ModelKind => _rig is not null ? "rig" : HasModel ? "guard" : "fallback";
    internal RankSpacing Spacing { get; init; }
    internal bool CloseRanks => Spacing != RankSpacing.Open;
    private bool _overPlate;
    private readonly List<MeshInstance3D> _guards = [];
    private SceneryDetail? _detail;

    public override void _EnterTree()
    {
        if (_guards.Count > 0) SceneryBatch.Track(GetViewport(), SelectDetail);
    }

    public override void _ExitTree()
    {
        if (_guards.Count > 0) SceneryBatch.Untrack(GetViewport(), SelectDetail);
    }

    private void SelectDetail(Vector3 eye, float projection, float scale, SceneryLodQuality quality)
    {
        // The renderer applies the individual mesh's transform scale itself. Measure at
        // rest so the wing stroke, hit flash and teleport never drive a detail change.
        var distance = Math.Max(0.01f, eye.DistanceTo(GlobalPosition + CenterOffset));
        var priority = SceneryDetailBands.ScalePixels(1.35f, quality);
        var pixels = Width * BattleSpace.CellSize * projection * priority / distance;
        var detail = SceneryDetailBands.Select(pixels, _detail);
        foreach (var node in _guards)
        {
            var bias = SceneryLod.BiasOf(node.Mesh);
            if (bias <= 0) continue;
            node.LodBias = bias * scale * priority * SceneryDetailBands.NativeBias(detail, pixels);
        }
        _detail = detail;
    }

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
        _plate.Mesh = width == height
            ? new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1, RadialSegments = 36, Rings = 0 }
            : new BoxMesh();
        _plate.MaterialOverride = _basePaint ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_base.gdshader") };
        // Leave ground visible between adjacent creatures. Machines still mark their full column.
        var span = BattleSpace.CellSize * (width == height ? 0.78f : 0.96f);
        _plate.Scale = new Vector3(width * span, 0.048f, height * span);
        _plate.Position = Vector3.Up * 0.024f;
        _plate.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _plate.SetInstanceShaderParameter("rectangular", width != height);
        PaintPlate(sideColor);
        AddChild(_plate);

        BaseColor = machine is null ? PlaceholderFigure.ColourOf(creature.Id.Value) : new Color(0.50f, 0.36f, 0.22f);
        var scale = extent / (2 * BattleSpace.CellSize); // 1 for small, 1.5 medium, 2 large
        AddChild(Body);

        // Attackers face +X, defenders −X.
        var facing = side == BattleSide.Attacker ? 1 : -1;
        float bodyHeight;
        if (Rig != CreatureRig.None)
        {
            BaseColor = Colors.White;
            _rig = new BattleCreature(Body, creature.Id.Value, Rig, extent, Spacing, sideColor, creature.IsFlying, unit);
            FaceGuard(facing);
            bodyHeight = _rig.Height / 2;
        }
        else if (Guard is { } guard)
        {
            // The painted relief faces +Z. Mirror it across the field so both sides retain a full silhouette.
            BaseColor = Colors.White;
            var bounds = guard.Bounds;
            var fit = BattleMotion.GuardScale(Spacing, creature.IsFlying, extent, bounds.Size.X, bounds.Size.Y);
            var hover = creature.IsFlying ? (CloseRanks ? 0.07f : Hover) * scale : 0;
            var foot = bounds.GetCenter() with { Y = bounds.Position.Y };
            var place = new Transform3D(Basis.FromScale(Vector3.One * fit), (Vector3.Up * (hover + 0.049f)) - (foot * fit));
            foreach (var (mesh, part) in guard.Parts)
            {
                var node = new MeshInstance3D { Mesh = mesh, Transform = place * part };
                node.ExtraCullMargin = extent;
                if (creature.HasTag(CreatureTags.Dragon)) node.SetInstanceShaderParameter("battle_dragon", true);
                _guards.Add(node);
                Body.AddChild(node);
            }

            FaceGuard(facing);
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
        else
        {
            _engine = new BattleMachine(Body, machine.Value, scale, BaseColor, sideColor);
            Body.RotationDegrees = new Vector3(0, facing > 0 ? 0 : 180, 0);
            bodyHeight = 0.35f * scale;
        }

        BodyHeight = bodyHeight;
        _standing = Body.Basis;
        // The camera looks down from +Z. Seat tall wings nearer the front of their own plate
        // so their projected tips clear the feet of the previous rank. Keep the plate centred.
        var front = CloseRanks && HasModel ? extent * (creature.IsFlying ? 0.23f : 0.10f) : 0;
        if (Spacing == RankSpacing.Packed && HasModel && !creature.IsFlying) front = extent * 0.17f;
        _rest = new Vector3(-facing * (Math.Max(width, height) - width) * 0.5f * BattleSpace.CellSize, 0, front);
        ResetPose();
        AddChild(_labels);
        PositionLabels(facing);
        _count.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        _count.PixelSize = 0.0076f;
        _count.FontSize = 40;
        _count.OutlineSize = 10;
        _count.NoDepthTest = true;
        _count.Position = BattleView3D.ScreenUp * 0.22f;
        _labels.AddChild(_count);
        SetCount(count);

        // The health bar under the count (ADR-145): a dark back and a fill that shrinks towards its left end.
        _labels.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(BarWidth + 0.03f, BarHeight + 0.03f), Material = BarMaterial(new Color(0.05f, 0.05f, 0.05f, 0.85f), 0) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _barFill.Material = _barMaterial;
        _bar.Mesh = _barFill;
        _bar.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _labels.AddChild(_bar);
        SetHealth(creature.Health);
    }

    /// <summary>A small creature's figure (about one unit high) on its 2 × 2 cells.</summary>
    private const float FigureScale = 0.95f;

    /// <summary>How high a small flyer's figure floats over its plate.</summary>
    private const float Hover = 0.18f;

    internal void SetKeepProtection(bool value) => _plate.SetInstanceShaderParameter("keep_guard", value);

    private void PaintPlate(Color colour)
    {
        var tint = colour.SrgbToLinear();
        _plate.SetInstanceShaderParameter("owner_tint", new Vector3(tint.R, tint.G, tint.B));
    }

    private void PositionLabels(int facing)
    {
        var size = Height * BattleSpace.CellSize;
        if (CloseRanks && HasModel)
        {
            // The outside edge belongs to the machines. Keep each count beside its own rank.
            _labels.Position = _overPlate ? -BattleView3D.ScreenUp * (size * 0.24f)
                : (BattleView3D.ScreenUp * (size * 0.26f)) + (Vector3.Right * (facing * size * 0.56f));
            return;
        }

        // A spread wing can reach past the edge of a loose formation's plate. Keep
        // the bar beside the feet, clear of the sweep even with a four-digit count.
        if (_rig is not null && Creature.IsFlying)
        {
            _labels.Position = _rest + BattleView3D.ScreenUp * (size * 0.12f)
                + Vector3.Left * (facing * (size * 0.62f + BarWidth / 2));
            return;
        }
        _labels.Position = HasModel && Creature.IsFlying
            ? _rest + (BattleView3D.ScreenUp * (size * 0.29f)) + (Vector3.Left * (facing * ((size * 0.56f) + (BarWidth / 2))))
            : _rest + (BattleView3D.ScreenUp * ((2 * BodyHeight) + (HasModel ? 0.25f : 0.14f)));
    }

    internal void KeepReadoutOnPlate(bool blocked)
    {
        if (_overPlate == blocked) return;
        _overPlate = blocked;
        PositionLabels(Side == BattleSide.Attacker ? 1 : -1);
    }

    private void FaceGuard(int facing)
    {
        Body.Basis = Basis.FromScale(new Vector3(facing, 1, 1));
    }

    internal MotionStyle Style => _rig?.Style ?? default;
    internal float TravelScale => _rig?.TravelScale ?? 1;
    internal float TurnFraction(Vector3 direction) =>
        Mathf.Abs(Mathf.Atan2(-direction.Z, direction.X * _standing.X.X)) / Mathf.Pi;

    public override void _Process(double delta)
    {
        if (Visible) _rig?.Tick(delta);
    }

    internal void Animate<T>(in T movement, float strength) where T : struct, ICreatureMovement =>
        _rig?.Play(movement, strength);

    internal Vector3 CenterOffset => _rest + (Vector3.Up * BodyHeight);
    internal Vector3 Launch(Vector3 direction)
    {
        if (_engine is not null) return _rest + (Body.Basis * _engine.Muzzle);
        if (_rig is not null) return _rest + _rig.Muzzle(direction, _standing.X.X);
        return CenterOffset + (Vector3.Up * BodyHeight * 0.28f) + (direction * Width * 0.16f);
    }

    internal void AimShot(Vector3 direction, float brace, float draw, bool releasing)
    {
        if (_rig is not null)
        {
            FaceTravel(direction, draw);
            Body.Position = _rest + direction * (0.055f * brace);
            var shot = new CreatureAttack(_rig.Style, default, releasing ? 1 - draw : draw, releasing, true);
            _rig.Play(shot, draw * 3, shot.Pull);
        }
        else
            PoseAlong(direction, 0.055f * brace, 0.35f * brace);
    }

    // The articulated body can turn through a full half-circle. Its rest basis mirrors local X.
    internal void FaceTravel(Vector3 direction, float amount)
    {
        if (_rig is null) return;
        var bearing = Mathf.Atan2(-direction.Z, direction.X * _standing.X.X);
        Body.Basis = _standing * new Basis(Vector3.Up, bearing * amount);
    }

    // The guard's local X is mirrored for defenders. Turn toward the actual opponent,
    // including blows from behind and shots along the depth of the field.
    internal void PoseAlong(Vector3 direction, float reach, float turn, float lift = 0, float beat = 0,
        float aim = 0)
    {
        var facing = Side == BattleSide.Attacker ? 1 : -1;
        var twist = turn * ((direction.X * facing) - (direction.Z * 0.65f));
        FaceTravel(direction, aim);
        Pose((direction * reach) + (Vector3.Up * lift), twist, beat: beat);
    }

    internal void Pose(Vector3 offset, float turn, float stride = 0, float beat = 0)
    {
        Body.Position = _rest + offset;
        foreach (var mesh in _guards)
        {
            mesh.SetInstanceShaderParameter("battle_pose", new Vector4(turn, stride, beat, 1));
        }
    }

    internal void Recoil(float force) => _engine?.Recoil(force);

    internal void Fall(float progress)
    {
        if (_rig is not null)
        {
            var fall = new CreatureReaction(_rig.Style, progress, true);
            Body.Position = _rest + _standing * new Vector3(fall.Reach, fall.Lift, 0);
            _rig.Play(fall, progress * 5);
            return;
        }
        progress *= progress;
        var sign = Side == BattleSide.Attacker ? 1 : -1;
        Body.Basis = new Basis(Vector3.Back, sign * progress * 1.24f) * _standing;
        Scale = Vector3.One * (1f - (0.69f * progress * progress));
    }

    internal void ResetPose()
    {
        Body.Basis = _standing;
        Pose(Vector3.Zero, 0);
        _rig?.Reset();
        Recoil(0);
        TintBody(BaseColor);
        Scale = Vector3.One;
        _labels.Visible = true;
    }

    internal void HideReadout() => _labels.Visible = false;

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
        PaintPlate(sideColor);
        var facing = side == BattleSide.Attacker ? 1 : -1;
        PositionLabels(facing);
        if (HasModel)
        {
            _rig?.SetSide(sideColor);
            FaceGuard(facing);
            _standing = Body.Basis;
            return;
        }

        FigureMesh.Side(_figure!, sideColor);
        Body.RotationDegrees = Body.RotationDegrees with { Y = Body.RotationDegrees.Y + 180 };
        _standing = Body.Basis;
    }

    internal void ChangeGuard(SceneryModel model)
    {
        // Texture tiers share geometry, pivots and part order. Leave the live pose and flash alone.
        if (model.Parts.Count == _guards.Count)
        {
            Guard = model;
            _detail = null;
            SceneryBatch.Refresh(GetViewport());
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
        get;
        set
        {
            if (field == value) return;
            field = value;
            _plate.SetInstanceShaderParameter("active_turn", value);
        }
    }

    public void SetCount(int count) => _count.Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Flash the body paint alone, leaving team colours and equipment intact.</summary>
    public void TintBody(Color colour)
    {
        if (_rig is not null)
        {
            _rig.Flash(1f - colour.G);
        }
        else if (Guard is not null)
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
            _engine?.Tint(colour);
        }
    }
}

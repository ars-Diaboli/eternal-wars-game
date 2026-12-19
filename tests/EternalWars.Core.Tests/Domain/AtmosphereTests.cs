using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Domain;

public class AtmosphereTests
{
    [Fact]
    public void WeatherRespectsUnseenBanksRoadsAndZoneSettings()
    {
        var map = TestWorld.Create("A..", "...", "..B").Map;
        var p = new MapPosition(1, 1);
        map.SetTerrain(p, TerrainType.Water);
        map.SetTerrain(new(1, 0), TerrainType.Snow);
        Assert.Equal(LocalWeather.None, WeatherSites.At(map, p, tile => tile == p));
        Assert.Equal(LocalWeather.Mist, WeatherSites.At(map, p, _ => true));
        map.SetTerrain(p, TerrainType.Sand);
        Assert.Equal(LocalWeather.Dust, WeatherSites.At(map, p, _ => true));
        Assert.Equal(LocalWeather.None, WeatherSites.At(map, p, _ => false));
        map.SetTerrain(p, TerrainType.ForestFloor);
        Assert.Equal(LocalWeather.Sunbeam, WeatherSites.At(map, p, _ => true));
        map.SetRiver(p, RiverType.Lava);
        Assert.Equal(LocalWeather.Heat, WeatherSites.At(map, p, _ => true));
        map.SetRiver(p, RiverType.Icy);
        Assert.Equal(LocalWeather.Mist, WeatherSites.At(map, p, _ => true));
        map.SetRoad(p, RoadType.Dirt);
        Assert.Equal(LocalWeather.None, WeatherSites.At(map, p, _ => true));
        map.SetRoad(p, RoadType.None);
        map.SetAtmosphere(p, new ZoneAtmosphere(Particles: false));
        Assert.Equal(LocalWeather.None, WeatherSites.At(map, p, _ => true));
    }

    [Fact]
    public void SurfaceLight_FillsLongShadowsAndKeepsThePlainAndUndergroundViews()
    {
        var day = MapLighting.For(WeekLight.Day, Atmospheres.Neutral, true);
        foreach (var light in new[] { WeekLight.OfDay(1), WeekLight.OfDay(7) })
        {
            var sky = MapLighting.For(light, Atmospheres.Neutral, true);
            Assert.True(sky.Sky.B > sky.Sky.R && sky.Sun.R > sky.Sun.B);
            Assert.True(sky.SkyEnergy > day.SkyEnergy);
            Assert.True(sky.HazeStrength > day.HazeStrength);
            Assert.True(sky.SunDiameter > day.SunDiameter);
        }

        foreach (var light in new[] { WeekLight.Underground, WeekLight.OfDay(7) })
        {
            Assert.Equal(new MapLighting(light.Sun, light.SunEnergy, light.Ambient, light.AmbientEnergy, 0, default, 0),
                MapLighting.For(light, Atmospheres.Neutral, false));
        }
    }

    [Fact]
    public void SurfaceLight_RespectsFixedWeatherAndBoundsTheHazeAcrossAllPresets()
    {
        foreach (var preset in Enum.GetValues<AtmospherePreset>())
        {
            var air = Atmospheres.For(TerrainType.Grass, new ZoneAtmosphere(preset, FollowWeek: false));
            MapLighting Fixed(int day) => MapLighting.For(air.Illuminate(WeekLight.OfDay(day), 0), air, true);
            Assert.Equal(Fixed(4), Fixed(7));
            var weekly = air with { Weekly = 1f };
            foreach (var day in Enumerable.Range(1, 7))
            {
                var lighting = MapLighting.For(weekly.Illuminate(WeekLight.OfDay(day), 0), weekly, true);
                Assert.InRange(lighting.HazeStrength, 0f, 0.05f);
                Assert.InRange(lighting.SunDiameter, 0.5f, 3f);
            }
        }
    }

    [Fact]
    public void Fill_RespectsTerrainAndUndoAndReframesWithTheMap()
    {
        var editor = new MapEditorSession(TestWorld.Create("A.....B", "......."));
        var map = editor.Scenario.Map;
        var left = new MapPosition(1, 0);
        var right = new MapPosition(5, 0);
        editor.Terrain.Paint([new MapPosition(3, 0), new MapPosition(3, 1)], TerrainType.Snow);
        var sky = new ZoneAtmosphere(AtmospherePreset.Overcast, 87, 5, false, 35, 18, false, false);
        var events = new List<AtmospherePainted>();
        editor.Events.Subscribe<AtmospherePainted>(events.Add);
        Assert.Equal(6, editor.Terrain.FillAtmosphere(left, sky));
        Assert.Single(events);
        Assert.Equal(sky, map.GetAtmosphere(left));
        Assert.Null(map.GetAtmosphere(right));
        Assert.True(editor.Undo());
        Assert.False(map.HasAtmospheres);
        Assert.True(editor.Redo());
        Assert.Equal(sky, map.Reframed(10, 4, 2, 1).GetAtmosphere(left.Offset(2, 1)));
        var doc = MapConverter.ToDocument(map);
        Assert.Equal(2, doc.Atmospheres!.Count);
        var saved = MapSerializer.Deserialize(MapSerializer.Serialize(doc));
        Assert.Equal(sky, MapConverter.ToMap(saved).GetAtmosphere(left));
        Assert.Throws<FormatException>(() => MapConverter.ToMap(doc with { Atmospheres = [new(0, 0, 0, int.MaxValue, sky)] }));
        Assert.Throws<FormatException>(() => MapConverter.ToMap(doc with { Atmospheres = [new(0, 0, 0, 3, sky with { Blend = 0 })] }));
        Assert.Throws<FormatException>(() => MapConverter.ToMap(doc with { Atmospheres = [doc.Atmospheres[0], doc.Atmospheres[0]] }));
    }

    [Fact]
    public void TheBoundary_IsSmoothAndOnlyKnownGroundAffectsTheViewer()
    {
        var map = new AdventureMap(20, 10);
        foreach (var p in map.Positions(0))
        {
            map.SetAtmosphere(p, new ZoneAtmosphere(p.X < 10 ? AtmospherePreset.Midday : AtmospherePreset.EternalEclipse));
        }

        AirMix Look(float x) => Atmospheres.Around(map, 0, x, 5, _ => true);
        Assert.True(Look(6).Brightness > Look(9.5f).Brightness);
        Assert.True(Look(9.5f).Brightness > Look(13).Brightness);
        Assert.InRange(Math.Abs(Look(9.49f).Brightness - Look(9.51f).Brightness), 0.0001f, 0.01f);
        Assert.Equal(Look(4).Brightness, Atmospheres.Around(map, 0, 10, 5, p => p.X < 10).Brightness, 4);
        Assert.Equal(Atmospheres.Neutral, Atmospheres.Around(map, 0, 10, 5, _ => false));
        Assert.Equal(WeekLight.Day, Atmospheres.For(TerrainType.Grass, null).Illuminate(WeekLight.Day, 0));
    }

    [Fact]
    public void Presets_RespectStrengthParticlesAndSound()
    {
        foreach (var preset in Enum.GetValues<AtmospherePreset>())
        {
            var zone = new ZoneAtmosphere(preset, Particles: false, Sound: false);
            var air = Atmospheres.For(TerrainType.Grass, zone);
            Assert.Equal(0f, air.Fire + air.Rain + air.Specks + air.Flakes + air.Sound);
            Assert.Equal(Atmospheres.Neutral, Atmospheres.For(TerrainType.Grass, zone with { Intensity = 0 }));
        }

        Assert.True(Atmospheres.For(TerrainType.Lava, null).Fire > 0);
        Assert.Equal(Atmospheres.Palette(TerrainType.Ice), Atmospheres.Palette(TerrainType.Snow));
    }

    [Fact]
    public void GeneratedWeather_UsesItsOwnStreamAndSurvivesTemplateRoundTrip()
    {
        var original = BuiltInTemplates.Find("duel")!;
        var template = original with { Zones = [.. original.Zones.Select(z => z with { RandomAtmosphere = true, Atmosphere = new ZoneAtmosphere(Blend: 9) })] };
        template = TemplateSerializer.Deserialize(TemplateSerializer.Serialize(template));
        var layout = ZoneLayouter.Layout(template, 72, 81);
        var plain = TerrainPainter.Paint(original, layout, 81).Map;
        var first = TerrainPainter.Paint(template, layout, 81).Map;
        var second = TerrainPainter.Paint(template, layout, 81).Map;
        Assert.False(plain.HasAtmospheres);
        foreach (var p in first.Positions(0))
        {
            Assert.Equal(plain.GetTerrain(p), first.GetTerrain(p));
            Assert.Equal(9, first.GetAtmosphere(p)!.Blend);
            Assert.Equal(first.GetAtmosphere(p), second.GetAtmosphere(p));
        }
    }
}

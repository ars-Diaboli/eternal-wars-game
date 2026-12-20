using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests;

[Trait("Category", "Guard")]
public class DomainBoundaryTests
{
    [Fact]
    public void ConsumersCannotCallRuleMutatorsOrUseGameRandom()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var consumers = typeof(GameState).Assembly.GetTypes().Where(Consumer);
        var violations = from type in consumers
                         from method in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags))
                         from call in Calls(method)
                         let target = call.DeclaringType!
                         where target.Assembly == typeof(GameState).Assembly && !Consumer(target)
                         where call.Name == "get_Random" || call.Name == "MoveTo" ||
                               (!call.IsPublic && (call.Name.StartsWith("set_", StringComparison.Ordinal) ||
                               ((target.Name.EndsWith("Service", StringComparison.Ordinal) ||
                                target.Name is "Hero" or "GameState" or "Town" or "MapObject" or "Player" or "Army") && call.ReturnType == typeof(void))))
                         select $"{type.Name}.{method.Name} calls {target.Name}.{call.Name}";
        var errors = violations.Distinct().ToArray();
        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors));
    }

    private static bool Consumer(Type type) => type.Namespace?.Split('.').ElementAtOrDefault(3) is "AI" or "Presentation" or "Cursors" or "Settings";

    private static readonly Dictionary<ushort, OpCode> Codes = typeof(OpCodes).GetFields()
        .Select(field => (OpCode)field.GetValue(null)!).ToDictionary(code => unchecked((ushort)code.Value));

    // Inspect compiled calls (including delegates, lambdas and iterator bodies), independent of local variable names.
    private static IEnumerable<MethodInfo> Calls(MethodBase method)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        for (int i = 0; i < il.Length;)
        {
            var first = il[i++];
            var code = Codes[first == 0xfe ? (ushort)(0xfe00 | il[i++]) : first];
            if (code.OperandType == OperandType.InlineMethod &&
                method.Module.ResolveMethod(BitConverter.ToInt32(il, i), method.DeclaringType!.GetGenericArguments(),
                    method.IsGenericMethod ? method.GetGenericArguments() : null) is MethodInfo called)
            {
                yield return called;
            }

            i += code.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(il, i)),
                _ => 4,
            };
        }
    }

    [Fact]
    public void TerrainShaderUsesEnumIndices()
    {
        var shader = File.ReadAllText(Path.Combine(SourceTree.Root, "src/Godot/EternalWars.Godot.Assets/shaders/terrain_splat.gdshaderinc"));
        Assert.Contains("const int MAX_TERRAINS = 32;", shader);
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            Assert.InRange((int)terrain, 0, 31);
            if (terrain is not (TerrainType.Grass or TerrainType.Water or TerrainType.ShallowWater))
            {
                var name = JsonNamingPolicy.SnakeCaseUpper.ConvertName(terrain.ToString());
                Assert.Contains($"const int {name} = {(int)terrain};", shader);
            }
        }
    }
}

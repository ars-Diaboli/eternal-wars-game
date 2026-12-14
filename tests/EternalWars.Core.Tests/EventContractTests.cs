using EternalWars.Core.Domain.Events;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests;

[Trait("Category", "Guard")]
public class EventContractTests
{
    [Fact]
    public void Events_AreSealedRecords_CarryingValuesOrSnapshots()
    {
        var events = new[] { typeof(IEvent).Assembly, typeof(ArmyChanged).Assembly, typeof(TemplateChanged).Assembly }
            .SelectMany(a => a.GetTypes()).Where(t => typeof(IEvent).IsAssignableFrom(t) && !t.IsAbstract);
        Assert.All(events, type =>
        {
            Assert.True(type.IsSealed && IsRecord(type), $"{type} must be a sealed record.");
            foreach (var property in type.GetProperties())
            {
                Assert.True(IsSnapshot(property.PropertyType), $"{type}.{property.Name} carries {property.PropertyType}. Use IDs or snapshots.");
            }
        });
    }

    [Fact]
    public void LiveHeroesAndTheirCollections_AreNotSnapshots()
    {
        Assert.False(IsSnapshot(typeof(Core.Domain.Heroes.Hero)));
        Assert.False(IsSnapshot(typeof(IReadOnlyList<Core.Domain.Heroes.Hero>)));
        Assert.False(IsSnapshot(typeof(IReadOnlyDictionary<int, Core.Domain.Heroes.Hero>)));
    }

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;

    private static bool IsSnapshot(Type type)
    {
        if (type.IsArray)
        {
            return IsSnapshot(type.GetElementType()!);
        }

        if (type.IsGenericType && !type.GetGenericArguments().All(IsSnapshot))
        {
            return false;
        }

        return type == typeof(string) || type.IsValueType || IsRecord(type)
            || (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)
                || type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>)));
    }
}

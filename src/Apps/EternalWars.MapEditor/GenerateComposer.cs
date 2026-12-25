using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Generation;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI.Editor;
using EternalWars.Godot.UI.Editor.Template;
using Godot;

namespace EternalWars.MapEditor;

/// <summary>
/// Maps from templates (ADR-288): the templates the Generate tab and the new-map wizard offer (the shipped ones and the user's valid
/// ones), "Generate from template" (ADR-087) and the template editor's "Open in map editor" (ADR-274), each opening a new map.
/// </summary>
internal sealed class GenerateComposer(EditorParts parts)
{
    /// <summary>The templates offered, read again with every map's UI.</summary>
    public IReadOnlyList<MapTemplate> Offered { get; private set; } = [];

    /// <summary>The Generate tab's last request, which the next map's tab shows again.</summary>
    public GenerateRequest? LastRequest { get; private set; }

    /// <summary>Reads the templates offered again: the shipped ones, then the user's valid ones.</summary>
    public void Reload() =>
        Offered = [.. BuiltInTemplates.All, .. UserTemplates().Select(u => u.Template).Where(t => TemplateValidator.IsValid(t))];

    /// <summary>The templates the Generate tab and the new-map wizard offer, as the panels show them.</summary>
    public List<GeneratorTemplate> GeneratorTemplates() =>
        [.. Offered.Select(t => new GeneratorTemplate(t.Name, t.Description, t.Sizes, t.MinPlayers, t.MaxHeroes, StartSlots.Of(t).Select(s => s.Name).ToList()))];

    /// <summary>
    /// "Generate from template" (ADR-087): the work that makes the request's map with <see cref="EditorMapGenerator"/>, taken here on the main
    /// thread with the template and the content tables it reads, then run on the Generate tab's task (ADR-540). A refused request throws
    /// <see cref="ArgumentException"/> there, with its reason.
    /// </summary>
    public Func<EditorMap> Prepare(GenerateRequest request)
    {
        var template = Offered[request.Template];
        var content = GameContent.All;
        return () => EditorMapGenerator.Generate(
            template, request.Size, request.Seed, request.Players, request.Towns, content, request.MaxHeroes, request.Humans, request.Monsters);
    }

    /// <summary>
    /// The map made for <paramref name="request"/> as a new map like "New", after the question over unsaved work; a message tells how it was
    /// made, the generator's problems if every attempt had some, and how many validator issues there are.
    /// </summary>
    public void Open(GenerateRequest request, EditorMap map)
    {
        var template = Offered[request.Template];
        LastRequest = request;
        parts.Files.OpenNew(map.Scenario, () => Describe(template, request.Size, request.Seed, map));
    }

    /// <summary>"Open in map editor" in the template editor's preview (ADR-274): the generated map as a new map, like the Generate tab's.</summary>
    public void OpenGenerated(MapTemplate template, int size, ulong seed, EditorMap map) =>
        parts.Files.OpenNew(map.Scenario, () => Describe(template, size, seed, map));

    private void Describe(MapTemplate template, int size, ulong seed, EditorMap map)
    {
        var problems = map.Problems.Count == 0 ? "" : " " + Texts.Line("editor.generate.problems", ("problems", string.Join(" ", map.Problems)));
        var issues = map.Issues.Count == 0 ? "" : " " + Texts.Plural("editor.generate.issues", map.Issues.Count);
        parts.Say(Texts.Line(map.Generation.Attempt == 0 ? Texts.Key("editor.generate.done")
            : Texts.Key("editor.generate.done-attempt"), ("template", template.Name), ("size", $"{size}×{size}"), ("seed", seed),
                ("attempt", map.Generation.Attempt)) + problems + GenerationNotes.Of(map) + issues);
    }

    /// <summary>The readable template files in the user's templates folder.</summary>
    private static List<(string Path, MapTemplate Template)> UserTemplates()
    {
        var directory = EditorFolders.Templates;
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var found = new List<(string, MapTemplate)>();
        foreach (var file in Directory.GetFiles(directory, "*" + TemplateSerializer.FileExtension).Order(StringComparer.Ordinal))
        {
            try
            {
                found.Add((file, TemplateSerializer.Load(file)));
            }
            catch (Exception e) when (e is FormatException or NotSupportedException or IOException or UnauthorizedAccessException)
            {
                GD.PushWarning($"Skipping template {file}: {e.Message}");
            }
        }

        return found;
    }
}

using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// The coloured objects, colour by colour: Eyes of the Magi (ADR-070) at most four a colour, and a window needs an eye to show; border posts need a
/// Keymaster's Tent of their colour (ADR-071).
/// </summary>
internal sealed class ColourCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Objects;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        foreach (var colour in Enum.GetValues<ObjectColour>())
        {
            var eyes = scenario.ObjectsOf<MagiEye>().Count(e => e.Colour == colour);
            if (eyes > MagiWindow.MaxEyes)
            {
                yield return new(IssueSeverity.Error, Texts.Plural("check.colour.too-many-eyes", eyes, ("colour", colour.NameInSentence()),
                    ("max", MagiWindow.MaxEyes)));
            }

            foreach (var window in scenario.ObjectsOf<MagiWindow>().Where(w => w.Colour == colour && eyes == 0))
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.colour.window-without-eye", ("window", window.Definition.Name)), window.Position);
            }

            if (!scenario.ObjectsOf<KeymasterTent>().Any(t => t.Colour == colour))
            {
                foreach (var post in scenario.ObjectsOf<BorderPost>().Where(p => p.Colour == colour))
                {
                    yield return new(IssueSeverity.Warning, Texts.Line("check.colour.post-without-tent", ("post", post.Definition.Name)), post.Position);
                }
            }
        }
    }
}

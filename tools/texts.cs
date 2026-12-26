#:property PublishAot=false
#:project ../src/Core/EternalWars.Core.Data/EternalWars.Core.Data.csproj
using System.Text;
using EternalWars.Core.Data.Content;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

// What the translations lack (ADR-773). Run from anywhere:
//   dotnet run --file tools/texts.cs                    how much each language lacks, and rows of content that is gone
//   dotnet run --file tools/texts.cs -- --missing de    the lacking rows of both tables, ready to be translated and put into them
//   dotnet run --file tools/texts.cs -- --list          every English text of the shipped content, with where it is
Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
var catalog = TextCatalog.BuiltIn;
var english = catalog.Table(TextCatalog.English);
var shipped = ShippedTexts.List();

switch (args)
{
    case []:
        foreach (var language in catalog.Languages.Where(l => l is not (TextCatalog.English or TextCatalog.Pseudo)))
        {
            var (lines, content, gone) = (Lines(language), Content(language), Gone(language));
            Console.WriteLine($"{language} ({catalog.Line(language, "language.name", null, [])}): lacks {lines.Count} of {english.Count} lines and {content.Count} of {shipped.Count} content texts;"
                              + $" {gone.Count} content rows match nothing");
            gone.ForEach(text => Console.WriteLine($"  gone: {OneLine(text)}"));
        }

        return 0;
    case ["--missing", var language]:
        Console.Write(CsvTable.Format(["key", "other"], Lines(language).Select(key => new[] { key, english.Forms(key)![PluralForm.Other] })));
        Console.WriteLine();
        Console.Write(CsvTable.Format(["english", "text"], Content(language).Select(text => new[] { text.English, "" })));
        return 0;
    case ["--list"]:
        foreach (var text in shipped)
        {
            Console.WriteLine($"{text.Where}\t{OneLine(text.English)}");
        }

        return 0;
    default:
        Console.Error.WriteLine("dotnet run --file tools/texts.cs [-- --missing <language> | --list]");
        return 2;
}

List<string> Lines(string language) => [.. english.Keys.Where(key => !catalog.Table(language).Has(key))];

List<ShippedText> Content(string language) => [.. shipped.Where(text => catalog.ContentOf(language)?.Row(text.English) is null)];

List<string> Gone(string language) => [.. (catalog.ContentOf(language)?.English ?? []).Except(shipped.Select(text => text.English))];

static string OneLine(string text) => text.Replace("\n", "\\n");

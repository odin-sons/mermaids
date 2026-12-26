using System;
using System.IO;
using System.Linq;
using LocalizationManager;

static class TranslationTests
{
    internal static void Run(Action<bool, string> check)
    {
        var english = Localizer.English;
        var russian = Localizer.LoadTranslationFromAssembly("Russian");
        check(english.Keys.Order().SequenceEqual(russian.Keys.Order()), "translation key parity");
        var settings = english.Keys.Where(k =>
            k.StartsWith("mermaids_config_") && !k.EndsWith("_desc")
        );
        check(settings.All(k => english.ContainsKey(k + "_desc")), "setting descriptions");

        var dir = Directory.CreateTempSubdirectory("Mermaids");
        try
        {
            var warnings = new System.Collections.Generic.List<string>();
            var path = Path.Combine(dir.FullName, "Mermaids.Russian.yml");
            File.WriteAllText(path, "mermaids_siren: Custom\nother_mod: Invalid");
            var texts = Localizer.ReadTranslations("Russian", dir.FullName, warnings.Add);
            const string radius = "mermaids_config_song_radius_desc";
            check(
                texts["mermaids_siren"] == "Custom" && !texts.ContainsKey("other_mod"),
                "scoped override"
            );
            check(
                texts[radius] == russian[radius] && texts[radius] != english[radius],
                "partial override"
            );
            File.WriteAllText(
                Path.Combine(dir.FullName, "Mermaids.German.yml"),
                "mermaids_siren: Sirene"
            );
            texts = Localizer.ReadTranslations("German", dir.FullName, warnings.Add);
            check(
                texts["mermaids_siren"] == "Sirene" && texts[radius] == english[radius],
                "new language"
            );
            check(warnings.Count == 0, "valid overrides");
            foreach (
                var bad in new[]
                {
                    "mermaids_siren: [",
                    "mermaids_siren: A\nmermaids_siren: B",
                    "mermaids_siren: ''",
                }
            )
            {
                warnings.Clear();
                File.WriteAllText(path, bad);
                texts = Localizer.ReadTranslations("Russian", dir.FullName, warnings.Add);
                check(
                    warnings.Count == 1 && texts["mermaids_siren"] == russian["mermaids_siren"],
                    "invalid override"
                );
            }
        }
        finally
        {
            dir.Delete(true);
        }
    }
}

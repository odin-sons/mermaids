// Adapted from blaxxun-boop/LocalizationManager v1.3. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using YamlDotNet.Serialization;

namespace LocalizationManager;

internal static partial class Localizer
{
    static readonly IDeserializer Reader = new DeserializerBuilder()
        .IgnoreFields()
        .WithDuplicateKeyChecking()
        .Build();

    internal static readonly Dictionary<string, string> English =
        LoadTranslationFromAssembly("English")
        ?? throw new InvalidDataException("Missing translations.English.yml");

    internal static Dictionary<string, string> ReadTranslations(
        string language,
        string configPath,
        Action<string> warn
    )
    {
        var localizationTexts = new Dictionary<string, string>(English);
        if (language != "English" && LoadTranslationFromAssembly(language) is { } embedded)
            foreach (var kv in embedded)
                localizationTexts[kv.Key] = kv.Value;

        string file = Path.Combine(configPath, $"Mermaids.{language}.yml");
        if (Path.GetFileName(file) != $"Mermaids.{language}.yml" || !File.Exists(file))
            return localizationTexts;

        try
        {
            foreach (var kv in Parse(File.ReadAllText(file)))
                if (English.ContainsKey(kv.Key))
                    localizationTexts[kv.Key] = kv.Value;
        }
        catch (Exception error)
        {
            warn($"Ignoring translation file {file}. {error.Message}");
        }

        return localizationTexts;
    }

    static Dictionary<string, string> Parse(string data)
    {
        var texts = Reader.Deserialize<Dictionary<string, string>>(data);
        if (texts == null || texts.Count == 0 || texts.Values.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("Translations must contain nonempty strings.");
        return texts;
    }

    internal static Dictionary<string, string> LoadTranslationFromAssembly(string language)
    {
        var data = ReadEmbeddedFileBytes("translations." + language + ".yml");
        return data == null ? null : Parse(Encoding.UTF8.GetString(data));
    }

    static byte[] ReadEmbeddedFileBytes(string resourceFileName)
    {
        using MemoryStream stream = new();
        var containingAssembly = Assembly.GetExecutingAssembly();
        if (
            containingAssembly
                .GetManifestResourceNames()
                .FirstOrDefault(str => str.EndsWith(resourceFileName, StringComparison.Ordinal)) is
            { } name
        )
        {
            containingAssembly.GetManifestResourceStream(name)?.CopyTo(stream);
        }
        return stream.Length == 0 ? null : stream.ToArray();
    }
}

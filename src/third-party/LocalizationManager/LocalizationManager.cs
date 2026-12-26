// Adapted from blaxxun-boop/LocalizationManager v1.3. See LICENSE.txt.
#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace LocalizationManager;

internal static partial class Localizer
{
    private static readonly Dictionary<
        string,
        Dictionary<string, Func<string>>
    > PlaceholderProcessors = new();

    private static readonly Dictionary<string, Dictionary<string, string>> loadedTexts = new();

    private static readonly ConditionalWeakTable<Localization, string> localizationLanguage = new();

    private static readonly Action<Localization, string, string> AddWord =
        AccessTools.MethodDelegate<Action<Localization, string, string>>(
            AccessTools.Method(typeof(Localization), "AddWord")
        );

    private static void UpdatePlaceholderText(Localization localization, string key)
    {
        localizationLanguage.TryGetValue(localization, out string language);
        string text = loadedTexts[language][key];
        if (
            PlaceholderProcessors.TryGetValue(
                key,
                out Dictionary<string, Func<string>> textProcessors
            )
        )
        {
            text = textProcessors.Aggregate(
                text,
                (current, kv) => current.Replace("{" + kv.Key + "}", kv.Value())
            );
        }
        AddWord(localization, key, text);
    }

    public static void AddPlaceholder<T>(
        string key,
        string placeholder,
        ConfigEntry<T> config,
        Func<T, string>? convertConfigValue = null
    )
        where T : notnull
    {
        convertConfigValue ??= val => val.ToString();
        if (!PlaceholderProcessors.ContainsKey(key))
        {
            PlaceholderProcessors[key] = new Dictionary<string, Func<string>>();
        }
        void UpdatePlaceholder()
        {
            PlaceholderProcessors[key][placeholder] = () => convertConfigValue(config.Value);
            UpdatePlaceholderText(Localization.instance, key);
        }
        config.SettingChanged += (_, _) => UpdatePlaceholder();
        if (loadedTexts.ContainsKey(Localization.instance.GetSelectedLanguage()))
        {
            UpdatePlaceholder();
        }
    }

    public static void Load() =>
        LoadLocalization(Localization.instance, Localization.instance.GetSelectedLanguage());

    private static void LoadLocalization(Localization __instance, string language)
    {
        localizationLanguage.Remove(__instance);
        localizationLanguage.Add(__instance, language);

        var localizationTexts = ReadTranslations(
            language,
            Paths.ConfigPath,
            UnityEngine.Debug.LogWarning
        );
        loadedTexts[language] = localizationTexts;
        foreach (KeyValuePair<string, string> s in localizationTexts)
        {
            UpdatePlaceholderText(__instance, s.Key);
        }
    }
}

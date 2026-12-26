using BepInEx.Configuration;
using LocalizationManager;

namespace Siren
{
    internal static partial class Settings
    {
        static ConfigDescription Describe(
            string group,
            string key,
            AcceptableValueBase range = null,
            int? order = null
        )
        {
            var token =
                "mermaids_config_" + (group + "_" + key).Replace(' ', '_').ToLowerInvariant();
            return new ConfigDescription(
                Localizer.English[token + "_desc"],
                range,
                new ConfigurationManagerAttributes(group, token, order)
            );
        }

        sealed class ConfigurationManagerAttributes
        {
            readonly string category;
            readonly string token;
            public int? Order { get; }
            public bool? ReadOnly { get; set; }

            public ConfigurationManagerAttributes(string group, string token, int? order)
            {
                category =
                    "mermaids_category_"
                    + (
                        group == "Logging" || group == "General"
                            ? group.ToLowerInvariant()
                            : "siren"
                    );
                this.token = token;
                Order = order;
            }

            public string Category => Translate(category);
            public string DispName => Translate(token);
            public string Description => Translate(token + "_desc");

            static string Translate(string key) => Localization.instance.Localize("$" + key);
        }
    }
}

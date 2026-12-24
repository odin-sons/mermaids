using UnityEngine;

namespace Siren
{
    internal static class SirenLocalization
    {
        private static readonly TextAsset Names = new TextAsset(
            "key,English,Russian\nmermaids_siren,Siren,Сирена\n"
                + "mermaids_trophysirentail,Siren Tail,Хвост сирены\n"
                + "mermaids_trophysirentail_desc,A Siren trophy for an item stand.,Трофей для размещения на стойке.\n"
                + "mermaids_trophysirentail_lore,One sweep could throw a sailor overboard.,Одним взмахом она могла сбить моряка за борт.\n"
                + "mermaids_sirennecklace,Siren Necklace,Ожерелье сирены\n"
                + "mermaids_sirennecklace_desc,A turquoise pendant on a strand of gold beads.,Бирюзовая подвеска на нити золотых бусин.\n"
                + "mermaids_secondwind,Second Wind,Второе дыхание\n"
                + "mermaids_secondwind_desc,Second Wind restores 35 stamina while Wet.,Второе дыхание восстанавливает 35 выносливости в состоянии «Мокрый».\n"
                + "mermaids_drying_name,Quick Drying,Быстрое высыхание\n"
                + "mermaids_drying,Doubles your base drying rate.,Удваивает базовую скорость высыхания.\n"
        );

        internal static void Refresh()
        {
            var localization = Localization.instance;
            localization.LoadCSV(
                Names,
                localization.GetSelectedLanguage() == "Russian" ? "Russian" : "English"
            );
        }
    }
}

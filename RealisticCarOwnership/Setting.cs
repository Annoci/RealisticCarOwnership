using Colossal;
using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.Settings;
using Game.UI;
using Game.UI.InGame;
using Game.UI.Widgets;
using System.Collections.Generic;
using Unity.Entities;

namespace RealisticCarOwnership
{

    [FileLocation("ModsSettings\\" + nameof(RealisticCarOwnership) + "\\" + nameof(RealisticCarOwnership))]
    [SettingsUIGroupOrder(mainGroup)]
    [SettingsUIShowGroupName(mainGroup)]
    public class Setting : ModSetting
    {
        public const string mainSektion = "Main";

        public const string mainGroup = "Main";
        public const string kToggleGroup = "Toggle";
        public const string extraGroup = "Extra";

        public Setting(IMod mod) : base(mod)
        {

        }



        [SettingsUISection(mainSektion, kToggleGroup)]
        public bool EnableExtendedLogging { get; set; }



        [SettingsUISlider(min = 8, max = 1024, step = 2, scalarMultiplier = 1, unit = Unit.kInteger)]
        [SettingsUISection(mainSektion, mainGroup)]
        public int Batchsize { get; set; }

        [SettingsUISlider(min = 0.95f, max = 2.15f, step = 0.05f, scalarMultiplier = 1, unit = Unit.kFloatTwoFractions)]
        [SettingsUISection(mainSektion, mainGroup)]
        public float TargetOwnershiprate { get; set; }


        [SettingsUISection(mainSektion, extraGroup)]
        [SettingsUIMultilineText]
        public string RestartRequired => string.Empty;

        public override void Apply()
        {
            base.Apply();

        }

        public override void SetDefaults()
        {
            Batchsize = 128;
            TargetOwnershiprate = 1.61f;
            EnableExtendedLogging = false;
        }
    }

    public class LocaleEN : IDictionarySource
    {
        private readonly Setting m_Setting;
        public LocaleEN(Setting setting)
        {
            m_Setting = setting;
        }
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { m_Setting.GetSettingsLocaleID(), "Realistic Car Ownership" },
                { m_Setting.GetOptionTabLocaleID(Setting.mainSektion), "Main" },

                { m_Setting.GetOptionGroupLocaleID(Setting.mainGroup), "Realistic Car Ownership Settings" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.Batchsize)), "Batchsize" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.Batchsize)), $"Each Update of the Mod it will check this Amount of Households. \n A higher Rate means more Cims going shopping and more load on your PC. However it will make achiving the target Ownership-Rate faster. \n\n Default: 128" },
                
                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.TargetOwnershiprate)), "Target Ownershiprate" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.TargetOwnershiprate)), $"This determines how many Cars per Household the Mod tries to achive. \n Comparisson:\n Vanilla: ~0.95 \n EU: ~1.3 \n US: ~2 \n\n\n Be advised that a high Rate may not be achievable due to Game Limitations, thus it is reccomended to keep it around the \nDefault 1.6." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableExtendedLogging)), "Extended Logging" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableExtendedLogging)), $"For Nerds and Debugging \n Will enable extended logging Information. \n Path: C:/Users/<User>/AppData/LocalLow/Colossal Order/Cities Skylines II/Logs \n Format: [{{Cycle Slowdown Factor}}]\n {{Households that qualified last Cycle}}\n ({{Needed Salary to Qualify}})\n |  {{total cars}};\n{{total households}};\n{{householdsWithNoCar}};\n{{total Households with [1,2,3,...] cars}};\n{{carOwnershipRate}};\n{{OwnershipRate / TargetOwnershipRate}}\n " },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RestartRequired)), "⚠️  Changing these settings requires a reload to apply your changes.  ⚠️" },

                { m_Setting.GetBindingMapLocaleID(), "UwU" },
            };
        }

        public void Unload()
        {

        }
    }

    public class LocaleDE : IDictionarySource
    {
        private readonly Setting m_Setting;
        public LocaleDE(Setting setting)
        {
            m_Setting = setting;
        }
        public IEnumerable<KeyValuePair<string, string>> ReadEntries(IList<IDictionaryEntryError> errors, Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                { m_Setting.GetSettingsLocaleID(), "Realistic Car Ownership" },
                { m_Setting.GetOptionTabLocaleID(Setting.mainSektion), "Main" },

                { m_Setting.GetOptionGroupLocaleID(Setting.mainGroup), "Realistic Car Ownership Settings" },


                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.Batchsize)), "Batchsize" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.Batchsize)), $"In jeder Updatephase prüft die Mod *diese* Anzahl an Haushalten." +
                                                                                $"\n Je gr\u00F6\u00DFer die Batchsize, desto mehr Cims gehn einkaufen und es erhöht die Ladung auf deinem PC. " +
                                                                                $"Jedoch wird die Zielrate schneller erreicht. \n\n Default: 128" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.TargetOwnershiprate)), "Ziel Fahrzeugeigentumsrate" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.TargetOwnershiprate)), $"Welche Zielsetzung die Mod haben soll, was Autos pro Haushalt angeht." +
                                                                                        $"\n Vergleich:\n Vanilla: ~0,95 \n EU: ~1,3 \n US: ~2 " +
                                                                                        $"\n\n\n Beachte, dass h\u00F6here Raten eventuell durch Spiel-Limitationen nich erreichbar sind. Deswegen empfehle ich die Rate relativ nah beim \n Default 1,6 zu lassen." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.EnableExtendedLogging)), "Erweiterte Logs" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.EnableExtendedLogging)), $"F\u00FCr Nerds und Debugging \n Schreibt ausf\u00FChrlichere Infos in den Log. " +
                                                                                        $"\n Speicherort: C:/Users/<User>/AppData/LocalLow/Colossal Order/Cities Skylines II/Logs " +
                                                                                        $"\n Format: [{{Mod-Verlangsamungsfaktor}}]\n {{Haushalte die sich letzten Zyklus qualifizierten}}\n ({{Ben\u00F6tigtes Einkommen zum qualifizieren}})\n |  {{gesamte Autozahl}};\n{{gesamte Haushaltszahl}};\n{{Haushalte ohne Auto}};\n{{Haushalte mit [0,1,2,3,...] Autos}};\n{{Autos pro Haushalt}};\n{{Quotient: Aktuell / Ziel  [-Autos pro Haushalt]}}\n " },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RestartRequired)), "              uwu" },

                { m_Setting.GetBindingMapLocaleID(), "UwU" },
            };
        }

        public void Unload()
        {

        }
    }
}

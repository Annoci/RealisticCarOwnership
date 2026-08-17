using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Citizens;
using Game.Debug;
using Game.Economy;
using Game.Input;
using Game.Modding;
using Game.SceneFlow;
using Game.Simulation;
using Game.UI.InGame;
using System;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.UniversalDelegates;
using UnityEngine;

namespace RealisticCarOwnership
{
    public class RealisticCarOwnershipMod : IMod
    {
        private ConsoleWindow console;

        public static ILog log = LogManager.GetLogger($"{nameof(RealisticCarOwnership)}").SetShowsErrorsInUI(false);


        public static Setting m_Setting { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
                log.Info($"Current mod asset at {asset.path}");

            m_Setting = new Setting(this);
            m_Setting.RegisterInOptionsUI();
            GameManager.instance.localizationManager.AddSource("en-US", new LocaleEN(m_Setting));
            GameManager.instance.localizationManager.AddSource("de-DE", new LocaleDE(m_Setting));


            m_Setting.RegisterKeyBindings();


            AssetDatabase.global.LoadSettings("ModsSettings\\" + nameof(RealisticCarOwnership) + "\\" + nameof(RealisticCarOwnership), m_Setting, new Setting(this));

            updateSystem.UpdateAt<RealisticCarOwnershipSystem>(SystemUpdatePhase.GameSimulation);

        }
        
        public void OnDispose()
        {
            log.Info(nameof(OnDispose));
            if (m_Setting != null)
            {
                m_Setting.UnregisterInOptionsUI();
                m_Setting = null;
            }
        }
    }

}

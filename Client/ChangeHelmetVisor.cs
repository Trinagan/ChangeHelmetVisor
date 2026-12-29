using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using ChangeHelmetVisor.Patches;
using Il2CppInterop.Runtime.Injection;

namespace ChangeHelmetVisor
{
    [BepInPlugin("com.trinagan.ChangeHelmetVisor", "ChangeHelmetVisor", "4.0.0")]
    [BepInDependency("com.sptushonka.core")]
    public class ChangeHelmetVisor : BasePlugin
    {
        public static ManualLogSource LogSource;

        private const string MainSectionName = "Main";
        internal static ConfigEntry<bool> ModEnabled;
        internal static ConfigEntry<float> zoomScaleWide;
        internal static ConfigEntry<float> zoomScaleNarrow;

        public override void Load()
        {
            LogSource = Log;
            LogSource.LogInfo("plugin loading!");
            InitConfiguration();

            new VisorTexturePatch().Enable();

            LogSource.LogInfo("plugin loaded!");
        }

        private void InitConfiguration()
        {
            ModEnabled = Config.Bind(
                MainSectionName,
                "Enabled",
                true,
                "Enables the mod.");

            zoomScaleNarrow = Config.Bind(
                MainSectionName,
                "Narrow Visor Zoom Slider",
                1.0f,
                new ConfigDescription(
                    "The narrow masks zoom slider",
                    new AcceptableValueRange<float>(1.0f, 4.0f)));

            zoomScaleWide = Config.Bind(
                MainSectionName,
                "Wide Visor Zoom Slider",
                1.0f,
                new ConfigDescription(
                    "The wide masks zoom slider",
                    new AcceptableValueRange<float>(1.0f, 1.5f)));
        }
    }
}

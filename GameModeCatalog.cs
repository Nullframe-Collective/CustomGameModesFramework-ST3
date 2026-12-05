using Il2Cpp;
using Il2CppFishNet.Transporting.Relay;

namespace CustomGameModesFramework;

public static class GameModeCatalog
{
    private static bool _enabled = true;

    public static int ApiVersion => 1;
    public static bool IsReady => Core.IsInitialized;

    internal static bool Available => Enabled && IsNullFrame(NetBootstrap.KDJGMPKBLCC?.DMEPNGDPGAC);

    internal static bool IsNullFrame(RelayTransport relay) =>
        relay != null && !relay.OfflineMode && relay.GameVersion == "S3-NC";

    internal static string UnavailableMessage => IsNullFrame(NetBootstrap.KDJGMPKBLCC?.DMEPNGDPGAC)
        ? "Enable CustomGameModesFramework in ADDONS before using a custom mode."
        : "Custom game modes are available on NullFrame servers only.";

    public static bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value)
            {
                return;
            }

            _enabled = value;
            if (!value)
            {
                GameModeRuntime.Leave();
            }

            GameModeMenu.Invalidate();
        }
    }
}

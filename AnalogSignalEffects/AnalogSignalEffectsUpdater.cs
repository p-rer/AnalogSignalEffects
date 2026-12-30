using YukkuriMovieMaker.Plugin;
using YukkuriMovieMaker.Plugin.Update;

namespace AnalogSignalEffects;

public sealed class AnalogSignalEffectsUpdater : IPlugin
{
    public string Name => "Analog Signal Effects";

    public IPluginUpdater? Updater { get; } =
        new GitHubReleasesPluginUpdater<AnalogSignalEffectsUpdater>("p-rer", "AnalogSignalEffects");
}

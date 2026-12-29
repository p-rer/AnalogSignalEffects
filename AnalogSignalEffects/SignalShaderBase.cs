using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace AnalogSignalEffects;

/// <summary>
/// 共通のDirect2Dカスタムシェーダー実装を、各エフェクトから利用する薄いアダプターです。
/// </summary>
internal abstract class SignalShaderBase : ISignalShader
{
    private readonly D2D1CustomShaderEffectBase effect;

    protected SignalShaderBase(D2D1CustomShaderEffectBase effect)
    {
        this.effect = effect ?? throw new ArgumentNullException(nameof(effect));
    }

    public bool IsEnabled => effect.IsEnabled;

    public ID2D1Image Output => effect.Output;

    public void SetInput(ID2D1Image? input)
    {
        effect.SetInput(0, input, true);
    }

    public void SetConstants(float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        for (var index = 0; index < values.Length; index++)
        {
            effect.SetValue(index, values[index]);
        }
    }

    public void Dispose()
    {
        effect.Dispose();
    }
}

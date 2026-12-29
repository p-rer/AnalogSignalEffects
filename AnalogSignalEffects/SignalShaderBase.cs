using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace AnalogSignalEffects;

/// <summary>
/// 各エフェクト固有のEffectImplをDirect2Dカスタムシェーダーとして生成し、
/// 共通の定数バッファ設定インターフェースを提供します。
/// </summary>
internal abstract class SignalShaderBase<T> : D2D1CustomShaderEffectBase, ISignalShader
    where T : D2D1CustomShaderEffectImplBase<T>, new()
{
    protected SignalShaderBase(IGraphicsDevicesAndContext devices)
        : base(Create<T>(devices))
    {
    }

    public void SetInput(ID2D1Image? input)
    {
        base.SetInput(0, input, true);
    }

    public void SetConstants(float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        for (var index = 0; index < values.Length; index++)
        {
            SetValue(index, values[index]);
        }
    }
}

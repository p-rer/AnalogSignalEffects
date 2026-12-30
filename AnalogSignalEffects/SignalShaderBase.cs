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
    private readonly IGraphicsDevicesAndContext devices;
    private readonly int sceneBoundsPropertyIndex;
    private SignalSceneBounds sceneBounds = new() { Width = 1f, Height = 1f };

    protected SignalShaderBase(IGraphicsDevicesAndContext devices, int sceneBoundsPropertyIndex = -1)
        : base(Create<T>(devices))
    {
        this.devices = devices;
        this.sceneBoundsPropertyIndex = sceneBoundsPropertyIndex;
    }

    public void SetInput(ID2D1Image? input)
    {
        base.SetInput(0, input, true);

        if (input is null || sceneBoundsPropertyIndex < 0)
            return;

        var context = devices.DeviceContext;
        context.GetImageLocalBounds(input, out var imageBounds);
        context.GetDpi(out var dpiX, out var dpiY);
        sceneBounds = SignalSceneBounds.From(imageBounds, dpiX / 96f, dpiY / 96f);
    }

    public void SetConstants(float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);

        for (var index = 0; index < values.Length; index++)
        {
            SetValue(index, values[index]);
        }

        if (sceneBoundsPropertyIndex >= 0)
        {
            SetValue(sceneBoundsPropertyIndex, sceneBounds.Left);
            SetValue(sceneBoundsPropertyIndex + 1, sceneBounds.Top);
            SetValue(sceneBoundsPropertyIndex + 2, sceneBounds.Width);
            SetValue(sceneBoundsPropertyIndex + 3, sceneBounds.Height);
        }
    }
}

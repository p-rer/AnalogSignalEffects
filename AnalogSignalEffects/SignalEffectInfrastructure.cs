using System.IO;
using System.Windows;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace AnalogSignalEffects;

internal interface ISignalShader : IDisposable
{
    ID2D1Image Output { get; }
    void SetInput(ID2D1Image? input);
    void SetConstants(float[] values);
}

internal sealed class SignalEffectProcessor : IVideoEffectProcessor
{
    private readonly ISignalShader shader;
    private readonly Func<long, long, double, float[]> evaluate;

    public SignalEffectProcessor(IGraphicsDevicesAndContext devices, ISignalShader shader,
        Func<long, long, double, float[]> evaluate)
    {
        this.shader = shader;
        this.evaluate = evaluate;
    }

    public ID2D1Image Output => shader.Output;
    public void SetInput(ID2D1Image? input) => shader.SetInput(input);
    public void ClearInput() => shader.SetInput(null);

    public DrawDescription Update(EffectDescription description)
    {
        shader.SetConstants(evaluate(
            description.ItemPosition.Frame,
            description.ItemDuration.Frame,
            description.FPS));
        return description.DrawDescription;
    }

    public void Dispose()
    {
        shader.SetInput(null);
        shader.Output.Dispose();
        shader.Dispose();
    }
}

internal abstract class SignalShaderBase : D2D1CustomShaderEffectBase, ISignalShader
{
    private float[]? previousValues;

    protected SignalShaderBase(ID2D1Effect effect) : base(effect) { }

    public void SetInput(ID2D1Image? input) => base.SetInput(0, input, true);

    public void SetConstants(float[] values)
    {
        if (previousValues is null || previousValues.Length != values.Length)
        {
            previousValues = new float[values.Length];
            Array.Fill(previousValues, float.NaN);
        }

        for (var i = 0; i < values.Length; i++)
        {
            var value = float.IsFinite(values[i]) ? values[i] : 0f;
            if (previousValues[i].Equals(value))
                continue;

            previousValues[i] = value;
            SetValue(i, value);
        }
    }
}

internal static class SignalShaderResources
{
    public static byte[] Load(string name)
    {
        var uri = new Uri($"pack://application:,,,/AnalogSignalEffects;component/Resources/Shader/{name}.cso", UriKind.Absolute);
        var resource = Application.GetResourceStream(uri)
            ?? throw new FileNotFoundException($"Shader resource '{name}.cso' was not found.");
        using var stream = resource.Stream;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}

internal static class SignalRect
{
    public static RawRect Expand(RawRect rect, float horizontal, float vertical)
    {
        static int Margin(float value)
        {
            var finite = float.IsFinite(value) ? MathF.Abs(value) : 0f;
            return (int)MathF.Ceiling(Math.Clamp(finite, 0f, 8192f));
        }

        var x = Margin(horizontal);
        var y = Margin(vertical);
        return new RawRect(rect.Left - x, rect.Top - y, rect.Right + x, rect.Bottom + y);
    }
}

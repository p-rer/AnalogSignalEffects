using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Player.Video;

namespace AnalogSignalEffects;

internal interface ISignalShader : IDisposable
{
    bool IsEnabled { get; }
    ID2D1Image Output { get; }
    void SetInput(ID2D1Image? input);
    void SetConstants(float[] values);
}

internal sealed class AnimationMotionIntegrator
{
    private const long CheckpointInterval = 256;
    private readonly Func<Animation> getAnimation;
    private readonly SortedDictionary<long, double> checkpoints = new() { [0] = 0.0 };
    private readonly object gate = new();
    private Animation? currentAnimation;
    private long currentDuration = long.MinValue;
    private int currentFps = -1;
    private long lastFrame;
    private double lastDisplacement;

    public AnimationMotionIntegrator(Func<Animation> getAnimation)
    {
        this.getAnimation = getAnimation;
    }

    public float GetDisplacement(long frame, long duration, int fps)
    {
        lock (gate)
        {
            var animation = getAnimation();
            if (!ReferenceEquals(animation, currentAnimation) || duration != currentDuration || fps != currentFps)
            {
                currentAnimation = animation;
                currentDuration = duration;
                currentFps = fps;
                checkpoints.Clear();
                checkpoints.Add(0, 0.0);
                lastFrame = 0;
                lastDisplacement = 0.0;
            }

            if (frame == lastFrame)
                return (float)lastDisplacement;

            long start;
            double displacement;
            if (frame < 0)
            {
                if (lastFrame < 0 && frame > lastFrame)
                {
                    start = lastFrame;
                    displacement = lastDisplacement;
                    for (var current = start; current < frame; current++)
                        displacement += animation.GetValue(current, duration, fps);
                }
                else
                {
                    displacement = 0.0;
                    for (var current = frame; current < 0; current++)
                        displacement -= animation.GetValue(current, duration, fps);
                }
            }
            else if (lastFrame >= 0 && frame > lastFrame)
            {
                start = lastFrame;
                displacement = lastDisplacement;
                for (var current = start; current < frame; current++)
                {
                    displacement += animation.GetValue(current, duration, fps);
                    var next = current + 1;
                    if (next % CheckpointInterval == 0)
                        checkpoints[next] = displacement;
                }
            }
            else
            {
                var checkpointFrame = frame / CheckpointInterval * CheckpointInterval;
                while (!checkpoints.TryGetValue(checkpointFrame, out displacement))
                    checkpointFrame -= CheckpointInterval;

                start = checkpointFrame;
                for (var current = start; current < frame; current++)
                {
                    displacement += animation.GetValue(current, duration, fps);
                    var next = current + 1;
                    if (next % CheckpointInterval == 0)
                        checkpoints[next] = displacement;
                }
            }

            lastFrame = frame;
            lastDisplacement = displacement;
            return (float)displacement;
        }
    }
}

internal sealed class SignalEffectProcessor : IVideoEffectProcessor
{
    private ISignalShader? shader;
    private readonly Func<long, long, int, float[]> evaluate;
    private ID2D1Image? filteredOutput;
    private ID2D1Image? input;

    public SignalEffectProcessor(ISignalShader shader, Func<long, long, int, float[]> evaluate)
    {
        this.shader = shader;
        this.evaluate = evaluate;

        if (!shader.IsEnabled)
        {
            shader.Dispose();
            this.shader = null;
            return;
        }

        filteredOutput = shader.Output;
    }

    public ID2D1Image Output => filteredOutput ?? input ?? throw new InvalidOperationException("The effect processor has no input image yet.");

    public void SetInput(ID2D1Image? inputImage)
    {
        input = inputImage;
        shader?.SetInput(inputImage);
    }

    public void ClearInput()
    {
        input = null;
        shader?.SetInput(null);
    }

    public DrawDescription Update(EffectDescription description)
    {
        if (shader is not null)
        {
            var frame = description.ItemPosition.Frame;
            var duration = description.ItemDuration.Frame;
            var fps = (int)Math.Round((double)description.FPS);
            shader.SetConstants(evaluate(frame, duration, fps));
        }

        return description.DrawDescription;
    }

    public void Dispose()
    {
        shader?.SetInput(null);
        filteredOutput?.Dispose();
        shader?.Dispose();
        shader = null;
        filteredOutput = null;
        input = null;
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

[StructLayout(LayoutKind.Sequential)]
internal struct SignalSceneBounds
{
    public float Left;
    public float Top;
    public float Width;
    public float Height;

    public static SignalSceneBounds From(RawRectF rect, float scaleX, float scaleY) => new()
    {
        Left = rect.Left * scaleX,
        Top = rect.Top * scaleY,
        Width = Math.Max((rect.Right - rect.Left) * scaleX, 1f),
        Height = Math.Max((rect.Bottom - rect.Top) * scaleY, 1f)
    };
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

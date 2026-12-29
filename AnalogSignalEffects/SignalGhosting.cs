using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace AnalogSignalEffects;

[VideoEffect("Signal Ghosting", [VideoEffectCategories.Filtering], [])]
public sealed class SignalGhosting : VideoEffectBase
{
    public override string Label => "Signal Ghosting";

    [Display(Name = "反射像1の水平ずれ", Description = "主映像から反射像までの水平距離です。")]
    [AnimationSlider("F0", "px", 0, 80)]
    public Animation Echo1X { get; set; } = new(8, -1000, 1000);

    [Display(Name = "反射像1の垂直ずれ", Description = "反射像の垂直方向のずれです。")]
    [AnimationSlider("F0", "px", -20, 20)]
    public Animation Echo1Y { get; set; } = new(0, -1000, 1000);

    [Display(Name = "反射像1の強さ", Description = "遅延した複製信号の混ざり具合です。")]
    [AnimationSlider("F0", "%", 0, 75)]
    public Animation Echo1Gain { get; set; } = new(18, 0, 75);

    [Display(Name = "反射像1の色相ずれ", Description = "反射像の色差成分に加える位相回転です。")]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation Echo1Phase { get; set; } = new(0, -180, 180);

    [Display(Name = "反射像2の水平ずれ", Description = "2つ目の反射像の水平距離です。")]
    [AnimationSlider("F0", "px", 0, 80)]
    public Animation Echo2X { get; set; } = new(16, -1000, 1000);

    [Display(Name = "反射像2の垂直ずれ", Description = "2つ目の反射像の垂直方向のずれです。")]
    [AnimationSlider("F0", "px", -20, 20)]
    public Animation Echo2Y { get; set; } = new(0, -1000, 1000);

    [Display(Name = "反射像2の強さ", Description = "2つ目の遅延複製信号の混ざり具合です。")]
    [AnimationSlider("F0", "%", 0, 40)]
    public Animation Echo2Gain { get; set; } = new(0, 0, 40);

    [Display(Name = "反射像2の色相ずれ", Description = "2つ目の反射像の色差成分に加える位相回転です。")]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation Echo2Phase { get; set; } = new(0, -180, 180);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) => new Processor(devices, this);

    protected override IEnumerable<IAnimatable> GetAnimatables() =>
        [Echo1X, Echo1Y, Echo1Gain, Echo1Phase, Echo2X, Echo2Y, Echo2Gain, Echo2Phase];

    private sealed class Processor : IVideoEffectProcessor
    {
        private readonly SignalGhostingShader shader;
        private readonly SignalGhosting item;
        private ID2D1Image? input;

        public Processor(IGraphicsDevicesAndContext devices, SignalGhosting item)
        {
            this.item = item;
            shader = new SignalGhostingShader(devices);
        }

        public ID2D1Image Output => shader.Output;

        public void SetInput(ID2D1Image? input)
        {
            this.input = input;
            shader.SetInput(input);
        }

        public void ClearInput()
        {
            input = null;
            shader.SetInput(null);
        }

        public DrawDescription Update(EffectDescription description)
        {
            var frame = description.ItemPosition.Frame;
            var duration = description.ItemDuration.Frame;
            var fps = description.FPS;
            shader.SetConstants(
                Value(item.Echo1X), Value(item.Echo1Y), Value(item.Echo1Gain) / 100f, Degrees(item.Echo1Phase),
                Value(item.Echo2X), Value(item.Echo2Y), Value(item.Echo2Gain) / 100f, Degrees(item.Echo2Phase));

            float Value(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            static float Degrees(Animation animation) => 0f;
            return description.DrawDescription;
        }

        public void Dispose()
        {
            shader.SetInput(null);
            shader.Output.Dispose();
            shader.Dispose();
        }
    }

    private sealed class SignalGhostingShader : D2D1CustomShaderEffectBase
    {
        public SignalGhostingShader(IGraphicsDevicesAndContext devices) : base(Create<EffectImpl>(devices)) { }
        public void SetInput(ID2D1Image? input) => SetInput(0, input, true);
        public void SetConstants(float x1, float y1, float gain1, float phase1, float x2, float y2, float gain2, float phase2)
        {
            SetValue(0, x1); SetValue(1, y1); SetValue(2, gain1); SetValue(3, phase1);
            SetValue(4, x2); SetValue(5, y2); SetValue(6, gain2); SetValue(7, phase2);
        }

        [CustomEffect(1)]
        private sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
        {
            private Constants constants;

            public EffectImpl() : base(LoadShader()) { }

            private static byte[] LoadShader()
            {
                var uri = new Uri("pack://application:,,,/AnalogSignalEffects;component/Resources/Shader/SignalGhosting.cso", UriKind.Absolute);
                var resource = Application.GetResourceStream(uri) ?? throw new FileNotFoundException("SignalGhosting shader not found.");
                using var stream = resource.Stream;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                return memory.ToArray();
            }

            [CustomEffectProperty(PropertyType.Float, 0)] public float Echo1X { get => constants.Echo1X; set { constants.Echo1X = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)] public float Echo1Y { get => constants.Echo1Y; set { constants.Echo1Y = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)] public float Echo1Gain { get => constants.Echo1Gain; set { constants.Echo1Gain = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)] public float Echo1Phase { get => constants.Echo1Phase; set { constants.Echo1Phase = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)] public float Echo2X { get => constants.Echo2X; set { constants.Echo2X = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)] public float Echo2Y { get => constants.Echo2Y; set { constants.Echo2Y = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 6)] public float Echo2Gain { get => constants.Echo2Gain; set { constants.Echo2Gain = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 7)] public float Echo2Phase { get => constants.Echo2Phase; set { constants.Echo2Phase = value; UpdateConstants(); } }

            public override void MapInputRectsToOutputRect(RawRect[] inputRects, RawRect[] inputOpaqueSubRects, out RawRect outputRect, out RawRect outputOpaqueSubRect)
            {
                outputRect = inputRects[0];
                outputOpaqueSubRect = default;
            }

            public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
            {
                var x = MathF.Max(MathF.Abs(constants.Echo1X), MathF.Abs(constants.Echo2X));
                var y = MathF.Max(MathF.Abs(constants.Echo1Y), MathF.Abs(constants.Echo2Y));
                inputRects[0] = new RawRect(
                    outputRect.Left - (int)MathF.Ceiling(x),
                    outputRect.Top - (int)MathF.Ceiling(y),
                    outputRect.Right + (int)MathF.Ceiling(x),
                    outputRect.Bottom + (int)MathF.Ceiling(y));
            }

            protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

            [StructLayout(LayoutKind.Sequential)]
            private struct Constants
            {
                public float Echo1X, Echo1Y, Echo1Gain, Echo1Phase;
                public float Echo2X, Echo2Y, Echo2Gain, Echo2Phase;
            }
        }
    }
}

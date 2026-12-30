using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace AnalogSignalEffects;

[VideoEffect(nameof(Localize.TapeDropout), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class TapeDropout : VideoEffectBase
{
    public override string Label => Localize.TapeDropout;

    [Display(Name = nameof(Localize.TapeDropoutCount), Description = nameof(Localize.TapeDropoutCountDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "本", 0, 16)]
    public Animation Count { get; set; } = new(5, 0, 16);

    [Display(Name = nameof(Localize.TapeDropoutLengthPixels), Description = nameof(Localize.TapeDropoutLengthPixelsDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 2, 800)]
    public Animation LengthPixels { get; set; } = new(110, 2, 800);

    [Display(Name = nameof(Localize.TapeDropoutThicknessPixels), Description = nameof(Localize.TapeDropoutThicknessPixelsDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0.5, 8)]
    public Animation ThicknessPixels { get; set; } = new(1.5, 0.5, 8);

    [Display(Name = nameof(Localize.TapeDropoutContrast), Description = nameof(Localize.TapeDropoutContrastDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Contrast { get; set; } = new(90, 0, 100);

    [Display(Name = nameof(Localize.TapeDropoutWhiteBias), Description = nameof(Localize.TapeDropoutWhiteBiasDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation WhiteBias { get; set; } = new(50, 0, 100);

    [Display(Name = nameof(Localize.TapeDropoutHoldTime), Description = nameof(Localize.TapeDropoutHoldTimeDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "秒", 0.05, 2)]
    public Animation HoldTime { get; set; } = new(0.25, 0.05, 2);

    [Display(Name = nameof(Localize.TapeDropoutSpeed), Description = nameof(Localize.TapeDropoutSpeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "x", 0, 5)]
    public Animation Speed { get; set; } = new(1, 0, 5);

    [Display(Name = nameof(Localize.TapeDropoutSeed), Description = nameof(Localize.TapeDropoutSeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(41, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) =>
        new SignalEffectProcessor(new TapeDropoutShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(Count), V(LengthPixels), V(ThicknessPixels), V(Contrast) / 100f, V(WhiteBias) / 100f, V(HoldTime), V(Speed), V(Seed), (float)(frame / Math.Max(fps, 1.0))];
        });

    protected override IEnumerable<IAnimatable> GetAnimatables() => [Count, LengthPixels, ThicknessPixels, Contrast, WhiteBias, HoldTime, Speed, Seed];
}

internal sealed class TapeDropoutShader : SignalShaderBase<TapeDropoutShader.EffectImpl>
{
    public TapeDropoutShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 9) { }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("TapeDropout")) { }

            [CustomEffectProperty(PropertyType.Float, 0)]
            public float Count { get => constants.Count; set { constants.Count = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)]
            public float LengthPixels { get => constants.LengthPixels; set { constants.LengthPixels = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)]
            public float ThicknessPixels { get => constants.ThicknessPixels; set { constants.ThicknessPixels = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)]
            public float Contrast { get => constants.Contrast; set { constants.Contrast = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)]
            public float WhiteBias { get => constants.WhiteBias; set { constants.WhiteBias = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)]
            public float HoldTime { get => constants.HoldTime; set { constants.HoldTime = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 6)]
            public float Speed { get => constants.Speed; set { constants.Speed = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 7)]
            public float Seed { get => constants.Seed; set { constants.Seed = value; UpdateConstants(); } }

        [CustomEffectProperty(PropertyType.Float, 8)]
        public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }

            [CustomEffectProperty(PropertyType.Float, 9)]
            public float SceneLeft { get => constants.SceneBounds.Left; set { constants.SceneBounds.Left = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 10)]
            public float SceneTop { get => constants.SceneBounds.Top; set { constants.SceneBounds.Top = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 11)]
            public float SceneWidth { get => constants.SceneBounds.Width; set { constants.SceneBounds.Width = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 12)]
            public float SceneHeight { get => constants.SceneBounds.Height; set { constants.SceneBounds.Height = value; UpdateConstants(); } }

        public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
        {
                base.MapOutputRectToInputRects(outputRect, inputRects);
            inputRects[0] = outputRect;
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
                public float Count;
                public float LengthPixels;
                public float ThicknessPixels;
                public float Contrast;
                public float WhiteBias;
                public float HoldTime;
                public float Speed;
                public float Seed;
            public float TimeSeconds;
            
            public SignalSceneBounds SceneBounds;
            public float Padding0, Padding1, Padding2;
        }
    }
}

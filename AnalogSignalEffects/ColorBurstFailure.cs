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

[VideoEffect(nameof(Localize.ColorBurstFailure), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class ColorBurstFailure : VideoEffectBase
{
    public override string Label => Localize.ColorBurstFailure;

    [Display(Name = nameof(Localize.ColorBurstFailurePhaseOffset), Description = nameof(Localize.ColorBurstFailurePhaseOffsetDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation PhaseOffset { get; set; } = new(12, -180, 180);

    [Display(Name = nameof(Localize.ColorBurstFailurePhaseWobble), Description = nameof(Localize.ColorBurstFailurePhaseWobbleDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", 0, 180)]
    public Animation PhaseWobble { get; set; } = new(18, 0, 180);

    [Display(Name = nameof(Localize.ColorBurstFailureChromaGain), Description = nameof(Localize.ColorBurstFailureChromaGainDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 150)]
    public Animation ChromaGain { get; set; } = new(90, 0, 150);

    [Display(Name = nameof(Localize.ColorBurstFailureAmplitudeInstability), Description = nameof(Localize.ColorBurstFailureAmplitudeInstabilityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation AmplitudeInstability { get; set; } = new(20, 0, 100);

    [Display(Name = nameof(Localize.ColorBurstFailureBurstDropout), Description = nameof(Localize.ColorBurstFailureBurstDropoutDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation BurstDropout { get; set; } = new(12, 0, 100);

    [Display(Name = nameof(Localize.ColorBurstFailureSpeed), Description = nameof(Localize.ColorBurstFailureSpeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "x", 0, 5)]
    public Animation Speed { get; set; } = new(1, 0, 5);

    [Display(Name = nameof(Localize.ColorBurstFailureSeed), Description = nameof(Localize.ColorBurstFailureSeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(29, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) =>
        new SignalEffectProcessor(new ColorBurstFailureShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(PhaseOffset), V(PhaseWobble), V(ChromaGain) / 100f, V(BurstDropout) / 100f, V(AmplitudeInstability) / 100f, V(Speed), V(Seed), (float)(frame / Math.Max(fps, 1.0))];
        });

    protected override IEnumerable<IAnimatable> GetAnimatables() => [PhaseOffset, PhaseWobble, ChromaGain, AmplitudeInstability, BurstDropout, Speed, Seed];
}

internal sealed class ColorBurstFailureShader : SignalShaderBase<ColorBurstFailureShader.EffectImpl>
{
    public ColorBurstFailureShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 8) { }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("ColorBurstFailure")) { }

            [CustomEffectProperty(PropertyType.Float, 0)]
            public float PhaseOffset { get => constants.PhaseOffset; set { constants.PhaseOffset = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)]
            public float PhaseWobble { get => constants.PhaseWobble; set { constants.PhaseWobble = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)]
            public float ChromaGain { get => constants.ChromaGain; set { constants.ChromaGain = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)]
            public float BurstDropout { get => constants.BurstDropout; set { constants.BurstDropout = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)]
            public float AmplitudeInstability { get => constants.AmplitudeInstability; set { constants.AmplitudeInstability = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)]
            public float Speed { get => constants.Speed; set { constants.Speed = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 6)]
            public float Seed { get => constants.Seed; set { constants.Seed = value; UpdateConstants(); } }

        [CustomEffectProperty(PropertyType.Float, 7)]
        public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }

            [CustomEffectProperty(PropertyType.Float, 8)]
            public float SceneLeft { get => constants.SceneBounds.Left; set { constants.SceneBounds.Left = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 9)]
            public float SceneTop { get => constants.SceneBounds.Top; set { constants.SceneBounds.Top = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 10)]
            public float SceneWidth { get => constants.SceneBounds.Width; set { constants.SceneBounds.Width = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 11)]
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
                public float PhaseOffset;
                public float PhaseWobble;
                public float ChromaGain;
                public float BurstDropout;
                public float AmplitudeInstability;
                public float Speed;
                public float Seed;
            public float TimeSeconds;
            public SignalSceneBounds SceneBounds;
        }
    }
}

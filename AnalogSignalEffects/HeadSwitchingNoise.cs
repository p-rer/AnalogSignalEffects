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

[VideoEffect(nameof(Localize.HeadSwitchingNoise), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class HeadSwitchingNoise : VideoEffectBase
{
    public override string Label => Localize.HeadSwitchingNoise;

    [Display(Name = nameof(Localize.HeadSwitchingNoiseBandHeight), Description = nameof(Localize.HeadSwitchingNoiseBandHeightDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 1, 500)]
    public Animation BandHeight { get; set; } = new(12, 1, 500);

    [Display(Name = nameof(Localize.HeadSwitchingNoiseHorizontalJitter), Description = nameof(Localize.HeadSwitchingNoiseHorizontalJitterDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0, 80)]
    public Animation HorizontalJitter { get; set; } = new(8, 0, 80);

    [Display(Name = nameof(Localize.HeadSwitchingNoiseNoiseAmount), Description = nameof(Localize.HeadSwitchingNoiseNoiseAmountDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation NoiseAmount { get; set; } = new(55, 0, 100);

    [Display(Name = nameof(Localize.HeadSwitchingNoiseEdgeIrregularity), Description = nameof(Localize.HeadSwitchingNoiseEdgeIrregularityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation EdgeIrregularity { get; set; } = new(35, 0, 100);


    [Display(Name = nameof(Localize.HeadSwitchingNoiseSeed), Description = nameof(Localize.HeadSwitchingNoiseSeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(53, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        return new SignalEffectProcessor(new HeadSwitchingNoiseShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(BandHeight), V(HorizontalJitter), V(NoiseAmount) / 100f, V(EdgeIrregularity) / 100f, V(Seed), (float)(frame / Math.Max(fps, 1.0))];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [BandHeight, HorizontalJitter, NoiseAmount, EdgeIrregularity, Seed];
}

internal sealed class HeadSwitchingNoiseShader : SignalShaderBase<HeadSwitchingNoiseShader.EffectImpl>
{
    public HeadSwitchingNoiseShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 6) { }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("HeadSwitchingNoise")) { }

            [CustomEffectProperty(PropertyType.Float, 0)]
            public float BandHeight { get => constants.BandHeight; set { constants.BandHeight = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)]
            public float HorizontalJitter { get => constants.HorizontalJitter; set { constants.HorizontalJitter = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)]
            public float NoiseAmount { get => constants.NoiseAmount; set { constants.NoiseAmount = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)]
            public float EdgeIrregularity { get => constants.EdgeIrregularity; set { constants.EdgeIrregularity = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)]
            public float Seed { get => constants.Seed; set { constants.Seed = value; UpdateConstants(); } }

        [CustomEffectProperty(PropertyType.Float, 5)]
        public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }

            [CustomEffectProperty(PropertyType.Float, 6)]
            public float SceneLeft { get => constants.SceneBounds.Left; set { constants.SceneBounds.Left = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 7)]
            public float SceneTop { get => constants.SceneBounds.Top; set { constants.SceneBounds.Top = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 8)]
            public float SceneWidth { get => constants.SceneBounds.Width; set { constants.SceneBounds.Width = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 9)]
            public float SceneHeight { get => constants.SceneBounds.Height; set { constants.SceneBounds.Height = value; UpdateConstants(); } }

        public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
        {
                base.MapOutputRectToInputRects(outputRect, inputRects);
            inputRects[0] = SignalRect.Expand(outputRect, constants.HorizontalJitter, 2f);
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
                public float BandHeight;
                public float HorizontalJitter;
                public float NoiseAmount;
                public float EdgeIrregularity;
                public float Seed;
            public float TimeSeconds;
            
            public SignalSceneBounds SceneBounds;
            public float Padding0, Padding1;
        }
    }
}

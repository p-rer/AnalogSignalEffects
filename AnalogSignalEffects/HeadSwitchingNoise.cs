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

[VideoEffect("Head Switching Noise", [VideoEffectCategories.Filtering], [], isAviUtlSupported: false)]
public sealed class HeadSwitchingNoise : VideoEffectBase
{
    public override string Label => "Head Switching Noise";

    [Display(Name = "画面下部の帯の高さ", Description = "ヘッド切替の影響が出る下端領域の高さです。")]
    [AnimationSlider("F0", "%", 1, 30)]
    public Animation BandHeight { get; set; } = new(8, 1, 30);

    [Display(Name = "横方向のずれ", Description = "下端領域の走査線が横にずれる量です。")]
    [AnimationSlider("F0", "px", 0, 80)]
    public Animation HorizontalJitter { get; set; } = new(18, 0, 80);

    [Display(Name = "信号の乱れ", Description = "下端領域の輝度・色信号の乱れです。")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation NoiseAmount { get; set; } = new(55, 0, 100);

    [Display(Name = "境界の不規則さ", Description = "乱れが始まる境界の揺らぎです。")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation EdgeIrregularity { get; set; } = new(35, 0, 100);

    [Display(Name = "ノイズパターンの移動速度", Description = "正値で右方向、負値で左方向へヘッド切替領域のノイズが移動します。")]
    [AnimationSlider("F1", "px/frame", -20, 20)]
    public Animation Speed { get; set; } = new(1, -20, 20);

    [Display(Name = "シード", Description = "走査線ごとの乱れ方を決める値です。")]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(53, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        var motion = new AnimationMotionIntegrator(() => Speed);
        return new SignalEffectProcessor(new HeadSwitchingNoiseShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(BandHeight) / 100f, V(HorizontalJitter), V(NoiseAmount) / 100f, V(EdgeIrregularity) / 100f, motion.GetDisplacement(frame, duration, fps), V(Seed), (float)(frame / Math.Max(fps, 1.0))];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [BandHeight, HorizontalJitter, NoiseAmount, EdgeIrregularity, Speed, Seed];
}

internal sealed class HeadSwitchingNoiseShader : SignalShaderBase<HeadSwitchingNoiseShader.EffectImpl>
{
    public HeadSwitchingNoiseShader(IGraphicsDevicesAndContext devices) : base(devices) { }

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
            public float MotionOffset { get => constants.MotionOffset; set { constants.MotionOffset = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)]
            public float Seed { get => constants.Seed; set { constants.Seed = value; UpdateConstants(); } }

        [CustomEffectProperty(PropertyType.Float, 6)]
        public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }

        public override void MapInputRectsToOutputRect(RawRect[] inputRects, RawRect[] inputOpaqueSubRects, out RawRect outputRect, out RawRect outputOpaqueSubRect)
        {
            base.MapInputRectsToOutputRect(inputRects, inputOpaqueSubRects, out outputRect, out outputOpaqueSubRect);
        }

        public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
        {
                base.MapOutputRectToInputRects(outputRect, inputRects);
            inputRects[0] = SignalRect.Expand(outputRect, constants.HorizontalJitter, 0f);
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
                public float BandHeight;
                public float HorizontalJitter;
                public float NoiseAmount;
                public float EdgeIrregularity;
                public float MotionOffset;
                public float Seed;
            public float TimeSeconds;
            public float Padding0;
        }
    }
}

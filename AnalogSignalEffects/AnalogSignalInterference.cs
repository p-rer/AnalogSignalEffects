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

[VideoEffect("Analog Signal Interference", [VideoEffectCategories.Filtering], [], isAviUtlSupported: false)]
public sealed class AnalogSignalInterference : VideoEffectBase
{
    public override string Label => "Analog Signal Interference";

    [Display(Name = "干渉の強さ", Description = "映像信号に混入する干渉成分の強さです。")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Strength { get; set; } = new(25, 0, 100);

    [Display(Name = "干渉の細かさ", Description = "水平方向に現れる干渉波形の細かさです。")]
    [AnimationSlider("F0", "", 1, 100)]
    public Animation Frequency { get; set; } = new(24, 1, 100);

    [Display(Name = "走査線方向の変化", Description = "走査線ごとに干渉パターンが変化する度合いです。")]
    [AnimationSlider("F0", "", 0, 20)]
    public Animation VerticalDrift { get; set; } = new(3, 0, 20);

    [Display(Name = "ノイズの帯域", Description = "干渉ノイズに含まれる周波数成分の広がりです。")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation Bandwidth { get; set; } = new(45, 0, 100);

    [Display(Name = "色信号への干渉", Description = "明るさだけでなく色にも干渉が現れる度合いです。")]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ChromaInterference { get; set; } = new(30, 0, 100);

    [Display(Name = "干渉パターンの移動速度", Description = "正値で右方向、負値で左方向へ干渉波形が移動します。")]
    [AnimationSlider("F1", "px/frame", -20, 20)]
    public Animation Speed { get; set; } = new(1, -20, 20);

    [Display(Name = "シード", Description = "走査線ごとのノイズパターンを決める値です。")]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(97, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        var motion = new AnimationMotionIntegrator(() => Speed);
        return new SignalEffectProcessor(new AnalogSignalInterferenceShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(Strength) / 100f, V(Frequency), V(VerticalDrift), V(Bandwidth) / 100f, V(ChromaInterference) / 100f, motion.GetDisplacement(frame, duration, fps), V(Seed), (float)(frame / Math.Max(fps, 1.0))];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables() => [Strength, Frequency, VerticalDrift, Bandwidth, ChromaInterference, Speed, Seed];
}

internal sealed class AnalogSignalInterferenceShader : SignalShaderBase<AnalogSignalInterferenceShader.EffectImpl>
{
    public AnalogSignalInterferenceShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 8) { }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("AnalogSignalInterference")) { }

            [CustomEffectProperty(PropertyType.Float, 0)]
            public float Strength { get => constants.Strength; set { constants.Strength = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)]
            public float Frequency { get => constants.Frequency; set { constants.Frequency = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)]
            public float VerticalDrift { get => constants.VerticalDrift; set { constants.VerticalDrift = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)]
            public float Bandwidth { get => constants.Bandwidth; set { constants.Bandwidth = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)]
            public float ChromaInterference { get => constants.ChromaInterference; set { constants.ChromaInterference = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)]
            public float MotionOffset { get => constants.MotionOffset; set { constants.MotionOffset = value; UpdateConstants(); } }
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
                public float Strength;
                public float Frequency;
                public float VerticalDrift;
                public float Bandwidth;
                public float ChromaInterference;
                public float MotionOffset;
                public float Seed;
            public float TimeSeconds;
            public SignalSceneBounds SceneBounds;
        }
    }
}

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

[VideoEffect(nameof(Localize.CrossColor), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class CrossColor : VideoEffectBase
{
    public override string Label => Localize.CrossColor;

    [Display(Name = nameof(Localize.CrossColorSensitivity), Description = nameof(Localize.CrossColorSensitivityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 200)]
    public Animation Sensitivity { get; set; } = new(80, 0, 200);

    [Display(Name = nameof(Localize.CrossColorHue), Description = nameof(Localize.CrossColorHueDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation Hue { get; set; } = new(0, -180, 180);

    [Display(Name = nameof(Localize.CrossColorSaturation), Description = nameof(Localize.CrossColorSaturationDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 200)]
    public Animation Saturation { get; set; } = new(100, 0, 200);

    [Display(Name = nameof(Localize.CrossColorSpatialScale), Description = nameof(Localize.CrossColorSpatialScaleDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 1, 12)]
    public Animation SpatialScale { get; set; } = new(2, 1, 12);

    [Display(Name = nameof(Localize.CrossColorLinePhase), Description = nameof(Localize.CrossColorLinePhaseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation LinePhase { get; set; } = new(0, -180, 180);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) =>
        new SignalEffectProcessor(new CrossColorShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return [V(Sensitivity) / 100f, V(Hue), V(Saturation) / 100f, V(SpatialScale), V(LinePhase), (float)(frame / Math.Max(fps, 1.0))];
        });

    protected override IEnumerable<IAnimatable> GetAnimatables() => [Sensitivity, Hue, Saturation, SpatialScale, LinePhase];
}

internal sealed class CrossColorShader : SignalShaderBase<CrossColorShader.EffectImpl>
{
    public CrossColorShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 6) { }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("CrossColor")) { }

            [CustomEffectProperty(PropertyType.Float, 0)]
            public float Sensitivity { get => constants.Sensitivity; set { constants.Sensitivity = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)]
            public float Hue { get => constants.Hue; set { constants.Hue = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)]
            public float Saturation { get => constants.Saturation; set { constants.Saturation = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)]
            public float SpatialScale { get => constants.SpatialScale; set { constants.SpatialScale = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)]
            public float LinePhase { get => constants.LinePhase; set { constants.LinePhase = value; UpdateConstants(); } }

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
            inputRects[0] = SignalRect.Expand(outputRect, constants.SpatialScale + 1f, 0f);
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
            {
                public float Sensitivity;
                public float Hue;
                public float Saturation;
                public float SpatialScale;
                public float LinePhase;
            public float TimeSeconds;
            
                public SignalSceneBounds SceneBounds;
                public float Padding0, Padding1;
            }
    }
}

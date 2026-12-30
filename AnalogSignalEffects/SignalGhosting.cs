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

[VideoEffect(nameof(Localize.SignalGhosting), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class SignalGhosting : VideoEffectBase
{
    public override string Label => Localize.SignalGhosting;

    [Display(Name = nameof(Localize.SignalGhostingEcho1X), Description = nameof(Localize.SignalGhostingEcho1XDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", -80, 80)]
    public Animation Echo1X { get; set; } = new(8, -80, 80);

    [Display(Name = nameof(Localize.SignalGhostingEcho1Y), Description = nameof(Localize.SignalGhostingEcho1YDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", -20, 20)]
    public Animation Echo1Y { get; set; } = new(0, -20, 20);

    [Display(Name = nameof(Localize.SignalGhostingEcho1Gain), Description = nameof(Localize.SignalGhostingEcho1GainDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 75)]
    public Animation Echo1Gain { get; set; } = new(18, 0, 75);

    [Display(Name = nameof(Localize.SignalGhostingEcho1Phase), Description = nameof(Localize.SignalGhostingEcho1PhaseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation Echo1Phase { get; set; } = new(0, -180, 180);

    [Display(Name = nameof(Localize.SignalGhostingEcho2X), Description = nameof(Localize.SignalGhostingEcho2XDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", -80, 80)]
    public Animation Echo2X { get; set; } = new(16, -80, 80);

    [Display(Name = nameof(Localize.SignalGhostingEcho2Y), Description = nameof(Localize.SignalGhostingEcho2YDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", -20, 20)]
    public Animation Echo2Y { get; set; } = new(0, -20, 20);

    [Display(Name = nameof(Localize.SignalGhostingEcho2Gain), Description = nameof(Localize.SignalGhostingEcho2GainDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 40)]
    public Animation Echo2Gain { get; set; } = new(0, 0, 40);

    [Display(Name = nameof(Localize.SignalGhostingEcho2Phase), Description = nameof(Localize.SignalGhostingEcho2PhaseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation Echo2Phase { get; set; } = new(0, -180, 180);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) =>
        new SignalEffectProcessor(new SignalGhostingShader(devices), (frame, duration, fps) =>
        [
            (float)Echo1X.GetValue(frame, duration, fps),
            (float)Echo1Y.GetValue(frame, duration, fps),
            (float)Echo1Gain.GetValue(frame, duration, fps) / 100f,
            (float)Echo1Phase.GetValue(frame, duration, fps) * (MathF.PI / 180f),
            (float)Echo2X.GetValue(frame, duration, fps),
            (float)Echo2Y.GetValue(frame, duration, fps),
            (float)Echo2Gain.GetValue(frame, duration, fps) / 100f,
            (float)Echo2Phase.GetValue(frame, duration, fps) * (MathF.PI / 180f)
        ]);

    protected override IEnumerable<IAnimatable> GetAnimatables() =>
        [Echo1X, Echo1Y, Echo1Gain, Echo1Phase, Echo2X, Echo2Y, Echo2Gain, Echo2Phase];

    private sealed class SignalGhostingShader : SignalShaderBase<SignalGhostingShader.EffectImpl>
    {
        public SignalGhostingShader(IGraphicsDevicesAndContext devices) : base(devices) { }
        [CustomEffect(1)]
        public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
        {
            private Constants constants;

            public EffectImpl() : base(SignalShaderResources.Load("SignalGhosting")) { }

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
                base.MapInputRectsToOutputRect(inputRects, inputOpaqueSubRects, out outputRect, out outputOpaqueSubRect);
            }

            public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
            {
                base.MapOutputRectToInputRects(outputRect, inputRects);
                var x = MathF.Max(MathF.Abs(constants.Echo1X), MathF.Abs(constants.Echo2X));
                var y = MathF.Max(MathF.Abs(constants.Echo1Y), MathF.Abs(constants.Echo2Y));
                inputRects[0] = SignalRect.Expand(outputRect, x, y);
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

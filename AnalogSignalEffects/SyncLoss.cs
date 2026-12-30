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

[VideoEffect(nameof(Localize.SyncLoss), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false, ResourceType = typeof(Localize))]
public sealed class SyncLoss : VideoEffectBase
{
    public override string Label => Localize.SyncLoss;

    [Display(Name = nameof(Localize.SyncLossHorizontalInstability), Description = nameof(Localize.SyncLossHorizontalInstabilityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px", 0, 40)]
    public Animation HorizontalInstability { get; set; } = new(4, 0, 40);

    [Display(Name = nameof(Localize.SyncLossVerticalHold), Description = nameof(Localize.SyncLossVerticalHoldDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px", -30, 30)]
    public Animation VerticalHold { get; set; } = new(0, -30, 30);

    [Display(Name = nameof(Localize.SyncLossVerticalInstability), Description = nameof(Localize.SyncLossVerticalInstabilityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation VerticalInstability { get; set; } = new(3, 0, 30);

    [Display(Name = nameof(Localize.SyncLossRecoveryWobble), Description = nameof(Localize.SyncLossRecoveryWobbleDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation RecoveryWobble { get; set; } = new(4, 0, 30);

    [Display(Name = nameof(Localize.SyncLossTearStrength), Description = nameof(Localize.SyncLossTearStrengthDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation TearStrength { get; set; } = new(12, 0, 100);

    [Display(Name = nameof(Localize.SyncLossSpeed), Description = nameof(Localize.SyncLossSpeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F2", "x", 0, 4)]
    public Animation Speed { get; set; } = new(1, 0, 4);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];
    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) =>
        new SignalEffectProcessor(new SyncLossShader(devices), (frame, duration, fps) =>
        [
            (float)HorizontalInstability.GetValue(frame, duration, fps),
            (float)VerticalHold.GetValue(frame, duration, fps),
            (float)TearStrength.GetValue(frame, duration, fps),
            (float)(frame / Math.Max(fps, 1.0) * Speed.GetValue(frame, duration, fps)),
            (float)VerticalInstability.GetValue(frame, duration, fps),
            (float)RecoveryWobble.GetValue(frame, duration, fps)
        ]);
    protected override IEnumerable<IAnimatable> GetAnimatables() => [HorizontalInstability, VerticalHold, VerticalInstability, RecoveryWobble, TearStrength, Speed];

    private sealed class SyncLossShader : SignalShaderBase<SyncLossShader.EffectImpl>
    {
        public SyncLossShader(IGraphicsDevicesAndContext devices) : base(devices, sceneBoundsPropertyIndex: 6) { }
        [CustomEffect(1)]
        public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
        {
            private Constants constants;
            public EffectImpl() : base(SignalShaderResources.Load("SyncLoss")) { }

            [CustomEffectProperty(PropertyType.Float, 0)] public float HorizontalInstability { get => constants.HorizontalInstability; set { constants.HorizontalInstability = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)] public float VerticalHold { get => constants.VerticalHold; set { constants.VerticalHold = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)] public float TearStrength { get => constants.TearStrength; set { constants.TearStrength = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)] public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)] public float VerticalInstability { get => constants.VerticalInstability; set { constants.VerticalInstability = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)] public float RecoveryWobble { get => constants.RecoveryWobble; set { constants.RecoveryWobble = value; UpdateConstants(); } }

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
                var x = MathF.Abs(constants.HorizontalInstability) * 1.2f + MathF.Abs(constants.TearStrength);
                var y = MathF.Abs(constants.VerticalHold) + MathF.Abs(constants.VerticalInstability) + MathF.Abs(constants.RecoveryWobble);
                inputRects[0] = SignalRect.Expand(outputRect, x, y);
            }

            protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

            [StructLayout(LayoutKind.Sequential)]
            private struct Constants
            {
                public float HorizontalInstability, VerticalHold, TearStrength, TimeSeconds, VerticalInstability, RecoveryWobble;
                public SignalSceneBounds SceneBounds;
                public float Padding0, Padding1;
            }
        }
    }
}

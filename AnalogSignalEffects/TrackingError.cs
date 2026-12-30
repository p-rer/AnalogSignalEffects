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

[VideoEffect(nameof(Localize.TrackingError), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false,
    ResourceType = typeof(Localize))]
public sealed class TrackingError : VideoEffectBase
{
    public override string Label => Localize.TrackingError;

    [Display(Name = nameof(Localize.TrackingErrorBandPosition),
        Description = nameof(Localize.TrackingErrorBandPositionDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation BandPosition { get; set; } = new(64, 0, 100);

    [Display(Name = nameof(Localize.TrackingErrorBandHeight),
        Description = nameof(Localize.TrackingErrorBandHeightDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 1, 40)]
    public Animation BandHeight { get; set; } = new(12, 1, 40);

    [Display(Name = nameof(Localize.TrackingErrorDisplacement),
        Description = nameof(Localize.TrackingErrorDisplacementDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0, 80)]
    public Animation Displacement { get; set; } = new(14, 0, 80);

    [Display(Name = nameof(Localize.TrackingErrorLumaNoise),
        Description = nameof(Localize.TrackingErrorLumaNoiseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation LumaNoise { get; set; } = new(28, 0, 100);

    [Display(Name = nameof(Localize.TrackingErrorChromaNoise),
        Description = nameof(Localize.TrackingErrorChromaNoiseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ChromaNoise { get; set; } = new(35, 0, 100);

    [Display(Name = nameof(Localize.TrackingErrorSpeed), Description = nameof(Localize.TrackingErrorSpeedDescription),
        ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px/f", -20, 20)]
    public Animation Speed { get; set; } = new(1, -20, 20);

    [Display(Name = nameof(Localize.TrackingErrorSeed), Description = nameof(Localize.TrackingErrorSeedDescription),
        ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(17, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex,
        ExoOutputDescription exoOutputDescription)
    {
        return [];
    }

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        var motion = new AnimationMotionIntegrator(() => Speed);
        return new SignalEffectProcessor(new TrackingErrorShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return
            [
                V(BandPosition) / 100f, V(BandHeight) / 100f, V(Displacement), V(LumaNoise) / 100f,
                V(ChromaNoise) / 100f, motion.GetDisplacement(frame, duration, fps), V(Seed),
                (float)(frame / Math.Max(fps, 1.0))
            ];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables()
    {
        return [BandPosition, BandHeight, Displacement, LumaNoise, ChromaNoise, Speed, Seed];
    }
}

internal sealed class TrackingErrorShader : SignalShaderBase<TrackingErrorShader.EffectImpl>
{
    public TrackingErrorShader(IGraphicsDevicesAndContext devices) : base(devices, 8)
    {
    }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("TrackingError"))
        {
        }

        [CustomEffectProperty(PropertyType.Float, 0)]
        public float BandPosition
        {
            get => constants.BandPosition;
            set
            {
                constants.BandPosition = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 1)]
        public float BandHeight
        {
            get => constants.BandHeight;
            set
            {
                constants.BandHeight = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 2)]
        public float Displacement
        {
            get => constants.Displacement;
            set
            {
                constants.Displacement = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 3)]
        public float LumaNoise
        {
            get => constants.LumaNoise;
            set
            {
                constants.LumaNoise = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 4)]
        public float ChromaNoise
        {
            get => constants.ChromaNoise;
            set
            {
                constants.ChromaNoise = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 5)]
        public float MotionOffset
        {
            get => constants.MotionOffset;
            set
            {
                constants.MotionOffset = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 6)]
        public float Seed
        {
            get => constants.Seed;
            set
            {
                constants.Seed = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 7)]
        public float TimeSeconds
        {
            get => constants.TimeSeconds;
            set
            {
                constants.TimeSeconds = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 8)]
        public float SceneLeft
        {
            get => constants.SceneBounds.Left;
            set
            {
                constants.SceneBounds.Left = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 9)]
        public float SceneTop
        {
            get => constants.SceneBounds.Top;
            set
            {
                constants.SceneBounds.Top = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 10)]
        public float SceneWidth
        {
            get => constants.SceneBounds.Width;
            set
            {
                constants.SceneBounds.Width = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 11)]
        public float SceneHeight
        {
            get => constants.SceneBounds.Height;
            set
            {
                constants.SceneBounds.Height = value;
                UpdateConstants();
            }
        }

        public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
        {
            base.MapOutputRectToInputRects(outputRect, inputRects);
            inputRects[0] = SignalRect.Expand(outputRect, constants.Displacement, 0f);
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
            public float BandPosition;
            public float BandHeight;
            public float Displacement;
            public float LumaNoise;
            public float ChromaNoise;
            public float MotionOffset;
            public float Seed;
            public float TimeSeconds;
            public SignalSceneBounds SceneBounds;
        }
    }
}
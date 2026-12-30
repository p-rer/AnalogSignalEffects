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

[VideoEffect(nameof(Localize.ColorPhaseDistortion), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false,
    ResourceType = typeof(Localize))]
public sealed class ColorPhaseDistortion : VideoEffectBase
{
    public override string Label => Localize.ColorPhaseDistortion;

    [Display(Name = nameof(Localize.ColorPhaseDistortionHorizontalPhase),
        Description = nameof(Localize.ColorPhaseDistortionHorizontalPhaseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", -180, 180)]
    public Animation HorizontalPhase { get; set; } = new(28, -180, 180);

    [Display(Name = nameof(Localize.ColorPhaseDistortionLinePhase),
        Description = nameof(Localize.ColorPhaseDistortionLinePhaseDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", 0, 180)]
    public Animation LinePhase { get; set; } = new(18, 0, 180);

    [Display(Name = nameof(Localize.ColorPhaseDistortionWaveAmount),
        Description = nameof(Localize.ColorPhaseDistortionWaveAmountDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "°", 0, 180)]
    public Animation WaveAmount { get; set; } = new(16, 0, 180);

    [Display(Name = nameof(Localize.ColorPhaseDistortionWaveScale),
        Description = nameof(Localize.ColorPhaseDistortionWaveScaleDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0.1, 20)]
    public Animation WaveScale { get; set; } = new(3, 0.1, 20);

    [Display(Name = nameof(Localize.ColorPhaseDistortionSpeed),
        Description = nameof(Localize.ColorPhaseDistortionSpeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "px/f", -20, 20)]
    public Animation Speed { get; set; } = new(1, -20, 20);

    [Display(Name = nameof(Localize.ColorPhaseDistortionSeed),
        Description = nameof(Localize.ColorPhaseDistortionSeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(79, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex,
        ExoOutputDescription exoOutputDescription)
    {
        return [];
    }

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        var motion = new AnimationMotionIntegrator(() => Speed);
        return new SignalEffectProcessor(new ColorPhaseDistortionShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return
            [
                V(HorizontalPhase), V(LinePhase), V(WaveAmount), V(WaveScale),
                motion.GetDisplacement(frame, duration, fps), V(Seed), (float)(frame / Math.Max(fps, 1.0))
            ];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables()
    {
        return [HorizontalPhase, LinePhase, WaveAmount, WaveScale, Speed, Seed];
    }
}

internal sealed class ColorPhaseDistortionShader : SignalShaderBase<ColorPhaseDistortionShader.EffectImpl>
{
    public ColorPhaseDistortionShader(IGraphicsDevicesAndContext devices) : base(devices, 7)
    {
    }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("ColorPhaseDistortion"))
        {
        }

        [CustomEffectProperty(PropertyType.Float, 0)]
        public float HorizontalPhase
        {
            get => constants.HorizontalPhase;
            set
            {
                constants.HorizontalPhase = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 1)]
        public float LinePhase
        {
            get => constants.LinePhase;
            set
            {
                constants.LinePhase = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 2)]
        public float WaveAmount
        {
            get => constants.WaveAmount;
            set
            {
                constants.WaveAmount = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 3)]
        public float WaveScale
        {
            get => constants.WaveScale;
            set
            {
                constants.WaveScale = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 4)]
        public float MotionOffset
        {
            get => constants.MotionOffset;
            set
            {
                constants.MotionOffset = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 5)]
        public float Seed
        {
            get => constants.Seed;
            set
            {
                constants.Seed = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 6)]
        public float TimeSeconds
        {
            get => constants.TimeSeconds;
            set
            {
                constants.TimeSeconds = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 7)]
        public float SceneLeft
        {
            get => constants.SceneBounds.Left;
            set
            {
                constants.SceneBounds.Left = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 8)]
        public float SceneTop
        {
            get => constants.SceneBounds.Top;
            set
            {
                constants.SceneBounds.Top = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 9)]
        public float SceneWidth
        {
            get => constants.SceneBounds.Width;
            set
            {
                constants.SceneBounds.Width = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 10)]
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
            inputRects[0] = outputRect;
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
            public float HorizontalPhase;
            public float LinePhase;
            public float WaveAmount;
            public float WaveScale;
            public float MotionOffset;
            public float Seed;
            public float TimeSeconds;

            public SignalSceneBounds SceneBounds;
            public float Padding0;
        }
    }
}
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

[VideoEffect(nameof(Localize.FilmDamage), [VideoEffectCategories.Filtering], [], isAviUtlSupported: false,
    ResourceType = typeof(Localize))]
public sealed class FilmDamage : VideoEffectBase
{
    public override string Label => Localize.FilmDamage;

    [Display(Name = nameof(Localize.FilmDamageScratchDensity),
        Description = nameof(Localize.FilmDamageScratchDensityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ScratchDensity { get; set; } = new(24, 0, 100);

    [Display(Name = nameof(Localize.FilmDamageDustDensity),
        Description = nameof(Localize.FilmDamageDustDensityDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation DustDensity { get; set; } = new(20, 0, 100);

    [Display(Name = nameof(Localize.FilmDamageScratchContrast),
        Description = nameof(Localize.FilmDamageScratchContrastDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ScratchContrast { get; set; } = new(55, 0, 100);

    [Display(Name = nameof(Localize.FilmDamageScratchWidth),
        Description = nameof(Localize.FilmDamageScratchWidthDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0.3, 5)]
    public Animation ScratchWidth { get; set; } = new(1.2, 0.3, 5);

    [Display(Name = nameof(Localize.FilmDamageDustSize), Description = nameof(Localize.FilmDamageDustSizeDescription),
        ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0.5, 10)]
    public Animation DustSize { get; set; } = new(2, 0.5, 10);

    [Display(Name = nameof(Localize.FilmDamageFrameJitter),
        Description = nameof(Localize.FilmDamageFrameJitterDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "px", 0, 12)]
    public Animation FrameJitter { get; set; } = new(0.8, 0, 12);

    [Display(Name = nameof(Localize.FilmDamageFrameJitterSpeed),
        Description = nameof(Localize.FilmDamageFrameJitterSpeedDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "×", 0, 10)]
    public Animation FrameJitterSpeed { get; set; } = new(1, 0, 10);

    [Display(Name = nameof(Localize.FilmDamageExposureFlicker),
        Description = nameof(Localize.FilmDamageExposureFlickerDescription), ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "%", 0, 100)]
    public Animation ExposureFlicker { get; set; } = new(12, 0, 100);

    [Display(Name = nameof(Localize.FilmDamageSpeed), Description = nameof(Localize.FilmDamageSpeedDescription),
        ResourceType = typeof(Localize))]
    [AnimationSlider("F1", "回/s", 0, 20)]
    public Animation Speed { get; set; } = new(1, 0, 20);

    [Display(Name = nameof(Localize.FilmDamageSeed), Description = nameof(Localize.FilmDamageSeedDescription),
        ResourceType = typeof(Localize))]
    [AnimationSlider("F0", "", 0, 9999)]
    public Animation Seed { get; set; } = new(67, 0, 9999);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex,
        ExoOutputDescription exoOutputDescription)
    {
        return [];
    }

    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices)
    {
        return new SignalEffectProcessor(new FilmDamageShader(devices), (frame, duration, fps) =>
        {
            float V(Animation animation) => (float)animation.GetValue(frame, duration, fps);
            return
            [
                V(ScratchDensity) / 100f, V(DustDensity) / 100f, V(ScratchContrast) / 100f, V(FrameJitter),
                V(ScratchWidth), V(DustSize), V(ExposureFlicker) / 100f, Math.Max(V(Speed), 0f),
                V(Seed), (float)(frame / Math.Max(fps, 1.0)), V(FrameJitterSpeed)
            ];
        });
    }

    protected override IEnumerable<IAnimatable> GetAnimatables()
    {
        return
        [
            ScratchDensity, DustDensity, ScratchContrast, FrameJitter, FrameJitterSpeed, ScratchWidth, DustSize, ExposureFlicker, Speed,
            Seed
        ];
    }
}

internal sealed class FilmDamageShader : SignalShaderBase<FilmDamageShader.EffectImpl>
{
    public FilmDamageShader(IGraphicsDevicesAndContext devices) : base(devices, 11)
    {
    }

    [CustomEffect(1)]
    public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
    {
        private Constants constants;

        public EffectImpl() : base(SignalShaderResources.Load("FilmDamage"))
        {
        }

        [CustomEffectProperty(PropertyType.Float, 0)]
        public float ScratchDensity
        {
            get => constants.ScratchDensity;
            set
            {
                constants.ScratchDensity = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 1)]
        public float DustDensity
        {
            get => constants.DustDensity;
            set
            {
                constants.DustDensity = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 2)]
        public float ScratchContrast
        {
            get => constants.ScratchContrast;
            set
            {
                constants.ScratchContrast = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 3)]
        public float FrameJitter
        {
            get => constants.FrameJitter;
            set
            {
                constants.FrameJitter = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 4)]
        public float ScratchWidth
        {
            get => constants.ScratchWidth;
            set
            {
                constants.ScratchWidth = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 5)]
        public float DustSize
        {
            get => constants.DustSize;
            set
            {
                constants.DustSize = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 6)]
        public float ExposureFlicker
        {
            get => constants.ExposureFlicker;
            set
            {
                constants.ExposureFlicker = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 7)]
        public float VariationSpeed
        {
            get => constants.VariationSpeed;
            set
            {
                constants.VariationSpeed = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 8)]
        public float FrameJitterSpeed
        {
            get => constants.FrameJitterSpeed;
            set
            {
                constants.FrameJitterSpeed = value;
                UpdateConstants();
            }
        }

        public float Seed
        {
            get => constants.Seed;
            set
            {
                constants.Seed = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 9)]
        public float TimeSeconds
        {
            get => constants.TimeSeconds;
            set
            {
                constants.TimeSeconds = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 10)]
        public float FrameJitterSpeedProperty
        {
            get => constants.FrameJitterSpeed;
            set
            {
                constants.FrameJitterSpeed = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 11)]
        public float SceneLeft
        {
            get => constants.SceneBounds.Left;
            set
            {
                constants.SceneBounds.Left = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 12)]
        public float SceneTop
        {
            get => constants.SceneBounds.Top;
            set
            {
                constants.SceneBounds.Top = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 13)]
        public float SceneWidth
        {
            get => constants.SceneBounds.Width;
            set
            {
                constants.SceneBounds.Width = value;
                UpdateConstants();
            }
        }

        [CustomEffectProperty(PropertyType.Float, 14)]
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
            inputRects[0] = SignalRect.Expand(outputRect, constants.FrameJitter, constants.FrameJitter);
        }

        protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

        [StructLayout(LayoutKind.Sequential)]
        private struct Constants
        {
            public float ScratchDensity;
            public float DustDensity;
            public float ScratchContrast;
            public float FrameJitter;
            public float ScratchWidth;
            public float DustSize;
            public float ExposureFlicker;
            public float VariationSpeed;
            public float Seed;
            public float TimeSeconds;
            public float FrameJitterSpeed;

            public SignalSceneBounds SceneBounds;
            public float Padding0;
        }
    }
}
using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows;
using Vortice;
using Vortice.Direct2D1;
using YukkuriMovieMaker.Commons;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Exo;
using YukkuriMovieMaker.Player.Video;
using YukkuriMovieMaker.Plugin.Effects;

namespace AnalogSignalEffects;

[VideoEffect("Sync Loss", [VideoEffectCategories.Filtering], [])]
public sealed class SyncLoss : VideoEffectBase
{
    public override string Label => "Sync Loss";

    [Display(Name = "水平同期の乱れ", Description = "走査線ごとの横方向の位置ずれです。")]
    [AnimationSlider("F1", "px", 0, 40)]
    public Animation HorizontalInstability { get; set; } = new(4, 0, 500);

    [Display(Name = "垂直位置のずれ", Description = "垂直同期の不安定さによる画面全体の上下移動です。")]
    [AnimationSlider("F1", "px", -30, 30)]
    public Animation VerticalHold { get; set; } = new(0, -500, 500);

    [Display(Name = "垂直同期の揺れ", Description = "垂直同期が不安定になったときの上下方向の揺れ幅です。")]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation VerticalInstability { get; set; } = new(3, 0, 30);

    [Display(Name = "同期復帰時の揺れ", Description = "同期が戻る際に画面位置が減衰しながら揺れる量です。")]
    [AnimationSlider("F1", "px", 0, 30)]
    public Animation RecoveryWobble { get; set; } = new(4, 0, 30);

    [Display(Name = "部分的な同期崩れ", Description = "一部の走査区間に生じる不連続な横ずれです。")]
    [AnimationSlider("F1", "px", 0, 100)]
    public Animation TearStrength { get; set; } = new(12, 0, 1000);

    [Display(Name = "乱れの速度", Description = "同期位置の変動速度です。")]
    [AnimationSlider("F2", "x", 0, 4)]
    public Animation Speed { get; set; } = new(1, 0, 20);

    public override IEnumerable<string> CreateExoVideoFilters(int keyFrameIndex, ExoOutputDescription exoOutputDescription) => [];
    public override IVideoEffectProcessor CreateVideoEffect(IGraphicsDevicesAndContext devices) => new Processor(devices, this);
    protected override IEnumerable<IAnimatable> GetAnimatables() => [HorizontalInstability, VerticalHold, VerticalInstability, RecoveryWobble, TearStrength, Speed];

    private sealed class Processor : IVideoEffectProcessor
    {
        private readonly SyncLoss item;
        private readonly SyncLossShader shader;

        public Processor(IGraphicsDevicesAndContext devices, SyncLoss item)
        {
            this.item = item;
            shader = new SyncLossShader(devices);
        }

        public ID2D1Image Output => shader.Output;
        public void SetInput(ID2D1Image? input) => shader.SetInput(input);
        public void ClearInput() => shader.SetInput(null);

        public DrawDescription Update(EffectDescription description)
        {
            var frame = description.ItemPosition.Frame;
            var duration = description.ItemDuration.Frame;
            var fps = description.FPS;
            float V(Animation a) => (float)a.GetValue(frame, duration, fps);
            shader.SetConstants(V(item.HorizontalInstability), V(item.VerticalHold), V(item.TearStrength),
                (float)(frame / Math.Max(fps, 1.0) * V(item.Speed)), V(item.VerticalInstability), V(item.RecoveryWobble));
            return description.DrawDescription;
        }

        public void Dispose()
        {
            shader.SetInput(null);
            shader.Output.Dispose();
            shader.Dispose();
        }
    }

    private sealed class SyncLossShader : D2D1CustomShaderEffectBase
    {
        public SyncLossShader(IGraphicsDevicesAndContext devices) : base(Create<EffectImpl>(devices)) { }
        public void SetInput(ID2D1Image? input) => base.SetInput(0, input, true);
        public void SetConstants(float horizontal, float vertical, float tear, float time, float verticalInstability, float recoveryWobble)
        {
            SetValue(0, horizontal); SetValue(1, vertical); SetValue(2, tear); SetValue(3, time); SetValue(4, verticalInstability); SetValue(5, recoveryWobble);
        }

        [CustomEffect(1)]
        private sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>
        {
            private Constants constants;
            public EffectImpl() : base(LoadShader()) { }

            private static byte[] LoadShader()
            {
                var uri = new Uri("pack://application:,,,/AnalogSignalEffects;component/Resources/Shader/SyncLoss.cso", UriKind.Absolute);
                var resource = Application.GetResourceStream(uri) ?? throw new FileNotFoundException("SyncLoss shader not found.");
                using var stream = resource.Stream;
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                return memory.ToArray();
            }

            [CustomEffectProperty(PropertyType.Float, 0)] public float HorizontalInstability { get => constants.HorizontalInstability; set { constants.HorizontalInstability = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 1)] public float VerticalHold { get => constants.VerticalHold; set { constants.VerticalHold = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 2)] public float TearStrength { get => constants.TearStrength; set { constants.TearStrength = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 3)] public float TimeSeconds { get => constants.TimeSeconds; set { constants.TimeSeconds = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 4)] public float VerticalInstability { get => constants.VerticalInstability; set { constants.VerticalInstability = value; UpdateConstants(); } }
            [CustomEffectProperty(PropertyType.Float, 5)] public float RecoveryWobble { get => constants.RecoveryWobble; set { constants.RecoveryWobble = value; UpdateConstants(); } }

            public override void MapInputRectsToOutputRect(RawRect[] inputRects, RawRect[] inputOpaqueSubRects, out RawRect outputRect, out RawRect outputOpaqueSubRect)
            {
                outputRect = inputRects[0];
                outputOpaqueSubRect = default;
            }

            public override void MapOutputRectToInputRects(RawRect outputRect, RawRect[] inputRects)
            {
                var x = (int)MathF.Ceiling(MathF.Abs(constants.HorizontalInstability) + MathF.Abs(constants.TearStrength));
                var y = (int)MathF.Ceiling(MathF.Abs(constants.VerticalHold) + MathF.Abs(constants.VerticalInstability) + MathF.Abs(constants.RecoveryWobble));
                inputRects[0] = new RawRect(outputRect.Left - x, outputRect.Top - y, outputRect.Right + x, outputRect.Bottom + y);
            }

            protected override void UpdateConstants() => drawInformation?.SetPixelShaderConstantBuffer(constants);

            [StructLayout(LayoutKind.Sequential)]
            private struct Constants
            {
                public float HorizontalInstability, VerticalHold, TearStrength, TimeSeconds, VerticalInstability, RecoveryWobble, Padding0, Padding1;
            }
        }
    }
}

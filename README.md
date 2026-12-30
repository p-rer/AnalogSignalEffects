# AnalogSignalEffects

YukkuriMovieMaker 4（YMM4）向けの、アナログ映像信号・記録媒体に由来する異常現象を再現する映像エフェクトプラグインです。

一般的なデジタルグリッチや圧縮ノイズではなく、同期・走査、複合映像の輝度／色信号、伝送路、磁気テープ、フィルムに固有の現象を個別の処理モデルとして扱います。

## 収録エフェクト

| エフェクト | 主な再現対象 |
| --- | --- |
| Sync Loss | 水平同期・垂直同期の不安定化、走査位置の不連続、同期復帰 |
| Tracking Error | VHS等のトラッキングずれによる走査帯の乱れ |
| Signal Ghosting | 伝送経路で反射・遅延した空間的な二重像 |
| Cross-Color | 輝度高周波成分と色信号の分離不良による偽色 |
| Color Burst Failure | 色同期基準の位相・振幅異常 |
| Tape Dropout | 磁気記録信号の局所的な欠落 |
| Head Switching Noise | ヘリカルスキャンVTRの画面下端に現れる切替領域の乱れ |
| Film Damage | 乳剤・ベースの縦傷、埃・汚れ斑点、ゲートウェーブ、露光変動 |
| Color Phase Distortion | 色信号位相の走査線・画面位置・時間方向の歪み |
| Analog Signal Interference | 走査構造や帯域特性を持つ外来信号干渉 |

## 開発状況

必須10種類すべてについて、独立したC#エフェクト定義とHLSLシェーダーのソースを追加しました。共通のDirect2Dプロセッサ基盤、パラメーターUI、フレーム決定論的な時間評価、シェーダーリソース登録も整備しています。ただし、現在はソース整合性の確認段階です。Windows上のビルド、YMM4での登録・動作、出力画像・動画による視覚検証は未実施です。したがって、現時点で動作可能・完成済みとは扱いません。

## 技術方針

- YMM4の `VideoEffectBase` / `IVideoEffectProcessor` と Direct2D カスタムシェーダーを基本とします。
- HLSLの各エフェクトは独立した処理モデルとし、共有コードはYIQ色変換・決定論的乱数・座標変換などの共通機能に限定します。
- 時間変化はフレーム位置とシードから決定し、過去フレームを暗黙に保持する状態依存処理を避けます。
- 空間パターンはDirect2Dの`SCENE_POSITION`と、`ID2D1DeviceContext.GetImageLocalBounds`で入力画像オブジェクトから取得した全体境界を組み合わせて生成します。Direct2Dの最適化で分割される`inputRects`は全体境界として扱いません。境界はDPIを考慮してピクセル単位へ変換し、各タイルで共通の画像原点・幅・高さを使用します。`TEXCOORD0`は入力画像のサンプリングに限定します。
- 空間移動の速度は符号付きのpx/frameで指定し、イベント更新頻度などの時間変化速度とは別のパラメーターとして扱います。
- 画素単位の近似では実際のMHz帯域の複合波形を完全再現できません。副搬送波の周期や走査線を画面解像度に対応づけた知覚的近似として実装し、物理信号そのものの再現と区別します。
- 詳細なモデルの前提と簡略化は [信号モデル設計](docs/SIGNAL-MODELS.md) を参照してください。

## ビルド環境

BlurEffectsBoxの構成を参照し、YMM4 Generatorサブモジュール、.NET Windowsターゲット、Direct2Dカスタムシェーダー、HLSLビルドプロジェクトを採用しています。YMM4本体のDLL参照パスはローカル環境に依存するため、`Directory.Build.props` で設定します。

## ビルド

必要な環境はWindows、.NET 10 SDK、Visual StudioのC++デスクトップ開発機能、Windows SDK、およびYMM4本体です。YMM4のDLL参照先は `Directory.Build.props` の `YMM4DirPath` で指定します。

HLSLのみを単独で検証する場合:

```powershell
pwsh ./scripts/build-shaders.ps1 -Configuration Release
```

プラグイン全体をビルドする場合:

```powershell
msbuild ./AnalogSignalEffects.sln /p:Configuration=Release /p:Platform=x64 /p:YMM4DirPath="C:\path\to\YMM4"
```

シェーダー単体のビルドスクリプトは `.cso` を `Release` または `Debug` ディレクトリへ出力します。プラグイン全体のビルドはシェーダープロジェクトを先に処理し、生成された `.cso` をアセンブリのWPFリソースへ埋め込みます。

ビルド済みDLLからYMM4インストーラー形式を作成する場合:

```powershell
pwsh ./scripts/package-plugin.ps1 -Configuration Release
```

生成物は `artifacts/AnalogSignalEffects-<Version>.ymme` です。`.ymme` はプラグインDLLを含むZIPアーカイブとして作成します。

## 使用方法

リリース版の `.ymme` を実行し、YMM4を再起動した後、映像エフェクト一覧から追加します。現在は開発中であり、配布用 `.ymme` はまだ作成していません。

## 既知の制約

- 物理的な複合映像波形、VHSヘッドとテープの磁気相互作用、フィルム乳剤の化学的劣化を、通常のRGB画像入力だけから厳密に復元することはできません。
- Cross-Colorと色位相系は、実際のNTSC/PALエンコーダー／デコーダーを完全に再現するものではなく、輝度・色差分離と副搬送波復調の主要な視覚効果を抽象化します。
- YMM4上での実機検証を行うまでは、互換性・性能・出力品質を保証しません。

## 技術資料

- [信号モデル設計](docs/SIGNAL-MODELS.md)
- [アナログ映像異常モデルの物理整合性レビュー](docs/ANALOG-ARTIFACT-REVIEW.md)
- [パラメーター仕様](docs/PARAMETERS.md)
- [実装状況](docs/IMPLEMENTATION-STATUS.md)
- [検証計画](docs/VALIDATION.md)
- [テスト画像の生成方法](tests/README.md) (`python scripts/generate-test-patterns.py`)

## 参考資料

- Canadian Conservation Institute, [The Digitization of VHS Videotapes – Technical Bulletin 31](https://www.canada.ca/en/conservation-institute/services/conservation-preservation-publications/technical-bulletins/digitization-vhs-video-tapes.html)
- Keith Jack, *Video Demystified*（NTSC複合信号、色副搬送波、I/Q変調の説明）
- Texas Instruments, [SLOA040 – Measuring Differential Gain and Phase (Appendix A: A Primer for the Composite Video Signal)](https://www.ti.com/lit/an/sloa040/sloa040.pdf)
- University of California, Berkeley, [Optimum Partitioning of Analog and Digital Circuitry in Mixed-Signal Circuits for Signal Processing](https://www2.eecs.berkeley.edu/Pubs/TechRpts/1993/Archive/ERL-93-67.pdf)
- YMM4公式サンプル実装: [YukkuriMovieMaker4PluginSamples](https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples)
- 既存実装例: [p-rer/BlurEffectsBox](https://github.com/p-rer/BlurEffectsBox)

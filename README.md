# AnalogSignalEffects

YukkuriMovieMaker 4（YMM4）向けの、アナログ映像信号・記録媒体に由来する異常現象を再現する映像エフェクトプラグインです。

一般的なデジタルグリッチや圧縮ノイズではなく、同期・走査、複合映像の輝度／色信号、伝送路、磁気テープ、フィルムに固有の現象を個別の処理モデルとして扱います。

## 収録予定エフェクト

| エフェクト | 主な再現対象 |
| --- | --- |
| Sync Loss | 水平同期・垂直同期の不安定化、走査位置の不連続、同期復帰 |
| Tracking Error | VHS等のトラッキングずれによる走査帯の乱れ |
| Signal Ghosting | 伝送経路で反射・遅延した空間的な二重像 |
| Cross-Color | 輝度高周波成分と色信号の分離不良による偽色 |
| Color Burst Failure | 色同期基準の位相・振幅異常 |
| Tape Dropout | 磁気記録信号の局所的な欠落 |
| Head Switching Noise | ヘリカルスキャンVTRの画面下端に現れる切替領域の乱れ |
| Film Damage | フィルムの傷、埃、汚れ、フレーム揺れ、露光変動 |
| Color Phase Distortion | 色信号位相の走査線・画面位置・時間方向の歪み |
| Analog Signal Interference | 走査構造や帯域特性を持つ外来信号干渉 |

## 開発状況

初期調査・信号モデル設計を完了し、YMM4向けC# / HLSLプロジェクトの骨格を追加しました。現在、Signal Ghosting（空間遅延複製）とSync Loss（走査線単位の水平ずれ・垂直位置変動）の独立したエフェクト定義およびシェーダーを追加しています。残り8種類は未実装です。現時点ではWindows上のビルド、YMM4での登録・動作、画像・動画による視覚検証を実施していません。コンパイル・実機確認前のソース段階であり、完成版ではありません。

## 技術方針

- YMM4の `VideoEffectBase` / `IVideoEffectProcessor` と Direct2D カスタムシェーダーを基本とします。
- HLSLの各エフェクトは独立した処理モデルとし、共有コードは色変換・決定論的乱数・座標変換などの共通機能に限定します。
- 時間変化はフレーム番号とシードから決定し、過去フレームを暗黙に保持する状態依存処理を避けます。
- 画素単位の近似では実際のMHz帯域の複合波形を完全再現できません。副搬送波の周期や走査線を画面解像度に対応づけた知覚的近似として実装し、物理信号そのものの再現と区別します。
- 詳細なモデルの前提と簡略化は [信号モデル設計](docs/SIGNAL-MODELS.md) を参照してください。

## ビルド環境

BlurEffectsBoxで採用されているYMM4 Generatorサブモジュール、.NET Windowsターゲット、Direct2D / HLSL構成を調査したうえで、このリポジトリに適合する構成を確定します。YMM4本体のDLL参照パスはローカル環境に依存するため、`Directory.Build.props` で設定します。

## 使用方法

リリース版の `.ymme` を実行し、YMM4を再起動した後、映像エフェクト一覧から追加します。配布パッケージが公開されるまでは利用できません。

## 既知の制約

- 物理的な複合映像波形、VHSヘッドとテープの磁気相互作用、フィルム乳剤の化学的劣化を、通常のRGB画像入力だけから厳密に復元することはできません。
- Cross-Colorと色位相系は、実際のNTSC/PALエンコーダー／デコーダーを完全に再現するものではなく、輝度・色差分離と副搬送波復調の主要な視覚効果を抽象化します。
- YMM4上での実機検証を行うまでは、互換性・性能・出力品質を保証しません。

## 技術資料

- [信号モデル設計](docs/SIGNAL-MODELS.md)
- [検証計画](docs/VALIDATION.md)

## 参考資料

- Canadian Conservation Institute, [The Digitization of VHS Videotapes – Technical Bulletin 31](https://www.canada.ca/en/conservation-institute/services/conservation-preservation-publications/technical-bulletins/digitization-vhs-video-tapes.html)
- Keith Jack, *Video Demystified*（NTSC複合信号、色副搬送波、I/Q変調の説明）
- Texas Instruments, [SLOA040 – NTSC/PAL Video Decoder Application Report](https://www.ti.com/lit/an/sloa040/sloa040.pdf)
- University of California, Berkeley, [The NTSC Color Video Signal](https://www2.eecs.berkeley.edu/Pubs/TechRpts/1993/Archive/ERL-93-67.pdf)
- YMM4公式サンプル実装: [YukkuriMovieMaker4PluginSamples](https://github.com/manju-summoner/YukkuriMovieMaker4PluginSamples)
- 既存実装例: [p-rer/BlurEffectsBox](https://github.com/p-rer/BlurEffectsBox)

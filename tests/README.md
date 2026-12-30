# テスト画像

`python scripts/generate-test-patterns.py` を実行すると、`test-assets/` に1920×1080のBMPテスト画像を生成する。生成物はGitへ登録せず、YMM4の入力素材として利用する。

| ファイル | 主な検査対象 |
| --- | --- |
| `colorbars_ramp.bmp` | 色相・彩度の変化、輝度維持、ゴーストの色差 |
| `fine_detail.bmp` | Cross-Colorの偽色誘発、水平・垂直の高周波成分 |
| `geometry.bmp` | Sync Loss、Tracking Error、Ghosting、Head Switchingの位置・輪郭変化 |
| `smooth_gradient_noise.bmp` | Film Damage、Analog Interference、輝度・色差ノイズ |

## 推奨する入力の組み合わせ

| エフェクト | 主に使う画像 | 確認点 |
| --- | --- | --- |
| Sync Loss | geometry | 斜線・格子の走査位置が水平／垂直に崩れるか |
| Tracking Error | geometry、colorbars_ramp | 指定帯の中だけに乱れが局在するか |
| Signal Ghosting | geometry、colorbars_ramp | 二重像の距離・減衰・色相が独立しているか |
| Cross-Color | fine_detail | 高周波パターンに偽色が誘発されるか |
| Color Burst Failure | colorbars_ramp | 色相・彩度が走査線単位で変わるか |
| Tape Dropout | colorbars_ramp、smooth_gradient_noise | 水平線状の欠落と継続時間が確認できるか |
| Head Switching Noise | geometry | 画面下端に異常が限定されるか |
| Film Damage | smooth_gradient_noise | 傷・埃・ゲート揺れ・露光変動が区別できるか |
| Color Phase Distortion | colorbars_ramp | 画面位置・走査線によって色相が変わるか |
| Analog Signal Interference | fine_detail、smooth_gradient_noise | 周期成分と色信号干渉が確認できるか |

これらは信号処理の反応を観察するための合成画像であり、自然映像に対する品質検査を代替しない。最終視覚検証では自然映像も別途使用する。


詳細な無効・標準・強・極端設定の数値と共通試験条件は [視覚検証マトリクス](VALIDATION-MATRIX.md) を参照する。

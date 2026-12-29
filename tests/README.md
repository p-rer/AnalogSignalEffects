# テスト画像

`python scripts/generate-test-patterns.py` を実行すると、`test-assets/` に1920×1080のBMPテスト画像を生成する。生成物はGitへ登録せず、YMM4の入力素材として利用する。

| ファイル | 主な検査対象 |
| --- | --- |
| `colorbars_ramp.bmp` | 色相・彩度の変化、輝度維持、ゴーストの色差 |
| `fine_detail.bmp` | Cross-Colorの偽色誘発、水平・垂直の高周波成分 |
| `geometry.bmp` | Sync Loss、Tracking Error、Ghosting、Head Switchingの位置・輪郭変化 |
| `smooth_gradient_noise.bmp` | Film Damage、Analog Interference、輝度・色差ノイズ |

これらは信号処理の反応を観察するための合成画像であり、自然映像に対する品質検査を代替しない。最終視覚検証では自然映像も別途使用する。

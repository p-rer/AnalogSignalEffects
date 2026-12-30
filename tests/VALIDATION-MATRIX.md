# 視覚検証マトリクス

全エフェクトを同じ入力画像・解像度・フレームレートで比較する。以下は初回検証用の設定案であり、実出力を見てから標準・強設定を調整する。極端設定は破綻耐性の検査用で、通常利用の推奨値ではない。

| エフェクト | 無効相当 | 標準 | 強 | 極端 |
| --- | --- | --- | --- | --- |
| Sync Loss | 水平・垂直・tear・recoveryを0 | 初期値 | 水平20px、垂直15px、tear50px、recovery15px | 各強度をUI最大値 |
| Tracking Error | LumaNoise/ChromaNoise/Displacementを0 | 初期値 | Displacement40px、LumaNoise70%、ChromaNoise80% | 各強度をUI最大値 |
| Signal Ghosting | Echo1Gain/Echo2Gainを0 | 初期値 | Echo1Gain45%、Echo2Gain20% | 両Gainを最大値、オフセット最大（均一グレーの平均輝度も確認） |
| Cross-Color | Sensitivityを0 | 初期値 | Sensitivity150%、Saturation160% | Sensitivity/Saturation最大 |
| Color Burst Failure | ChromaGainを0 | 初期値 | PhaseWobble90°、BurstDropout50%、AmplitudeInstability70% | ChromaGain/PhaseWobble/Dropout最大 |
| Tape Dropout | Countを0 | 初期値 | Count10、Length300px、Thickness4px | Count16、Length800px、Thickness8px |
| Head Switching Noise | NoiseAmount/HorizontalJitter/EdgeIrregularityを0 | 初期値 | NoiseAmount80%、Jitter50px、EdgeIrregularity70%、BandHeight60px | 各強度をUI最大値、BandHeight500px |
| Film Damage | ScratchDensity/DustDensity/FrameJitter/ExposureFlickerを0 | 初期値 | ScratchDensity60%、DustDensity50%、FrameJitter5px | Density/Jitter/Exposureを最大値 |
| Color Phase Distortion | HorizontalPhase/LinePhase/WaveAmountを0 | 初期値 | HorizontalPhase90°、LinePhase90°、WaveAmount90° | 各位相量を最大値 |
| Analog Signal Interference | Strengthを0 | 初期値 | Strength65%、Bandwidth70%、ChromaInterference70% | Strength/Bandwidth/ChromaInterference最大 |

## 共通試験条件

- 解像度: 1920×1080、2560×1440、3840×2160。
- フレームレート: 24、30、60fps。
- 各設定で静止フレームと最低5秒の動画を保存する。
- 同一フレームを異なる順序で評価し、出力が一致することを確認する。
- 同じエフェクトを2個重ねた場合、および異なるエフェクトを3個重ねた場合も確認する。
- px/frameの移動速度を負方向・0・正方向に設定し、方向反転と停止を確認する。速度アニメーションでは累積変位がフレーム評価順に依存しないことを確認する。
- HLSLの出力を全体描画と1×1、2×2、4×4、8×8相当のタイル分割描画で比較し、タイル境界の模様・ノイズ・イベント位置に不連続・反復がないことを確認する。
- Film Damageの左右・上下タイルで傷・埃の座標が再利用されず、画像全体で一意の配置になることを確認する。暗い傷と明るい傷、線幅・蛇行・途切れ、埃の非円形輪郭と大きな汚れ斑点、ゲートウェーブの微小回転を静止画・動画の双方で確認する。
- Tape Dropoutの各タイルでイベント位置・長さ・白黒判定が再利用されず、画像全体で指定数だけ配置されることを確認する。
- Tracking Errorの指定位置がタイルごとに再配置されず、画像全体に対して一度だけ評価されることを確認する。
- Head Switching Noiseが画像全体の最下端だけに現れ、上側タイルの下端には現れないことを確認する。切替境界付近の不完全な走査線では、水平区間の一部だけが1～2本上の走査線と混合され、帯の上辺自体は波打たないことを確認する。
- Signal Ghostingを均一グレー画像に適用し、反射ゲインを増やしても平均輝度が一律に増加しないことを確認する。
- 入力画像を合成キャンバスの中央・左上以外の位置へ配置し、画像ローカルの左上原点が0,0でない場合や負座標の場合でも、パターンが画像内に固定されることを確認する。
- 同一画像を1×1、2×2、4×4相当の分割で描画し、Tape Dropoutのイベント分布が画面全体に広がり、右下の特定領域へ偏らないことを確認する。
- Tracking Errorの走査帯位置を0、25、50、75、100%に設定し、画像上端から下端まで連続して指定できることを確認する。
- Head Switching Noiseが画面下端の狭い領域に固定され、時間経過で水平方向へ流れていかないことを確認する。
- Film Damageの埃密度を低く設定した場合でも、埃の発生位置が画面左側へ偏らないことを確認する。
- 画像端、透明画素、黒画素、白画素、1px高周波パターンを含む入力を使う。
- GPU負荷とフレーム時間を記録し、特にFilm DamageとTape Dropoutを4Kで測定する。

## 合格基準

1. 無効相当では入力画像と一致する。各シェーダーは効果量がゼロのとき色変換を通さず、入力をそのまま返す。
2. 標準設定では現象の特徴が認識でき、画面全体を不必要に覆わない。
3. 強設定では効果が明瞭になるが、現象固有の空間分布を保つ。
4. 極端設定でもNaN/Inf、画面全体の消失、シェーダー停止を起こさない。
5. 同一フレームの再評価で同一出力となる。
6. 24/30/60fpsで時間変化の速度が秒単位で一致する。
7. 10種類の間で視覚的・処理的な差別化が維持される。

このマトリクスの結果欄は、実際のシェーダー出力を確認した後に記録する。CPU参照モデルやソースレビューだけで合格にしない。

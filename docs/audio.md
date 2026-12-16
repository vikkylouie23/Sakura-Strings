# Audio Director · 声音从哪里来

[中文首页](../README.md) · [English](../README.en.md)

## 跟着一个音走 / Follow one note

1. [Tracker.cs](../Assets/Tracker.cs) estimates pitch from a single clean input channel. Replay feeds the isolated demo stem through the same detector. Tap mode supplies the chart pitch.
2. [Chart.cs](../Assets/Chart.cs) matches pitch and onset time. The starting windows are ±65 cents, ±56 ms for Perfect and ±115 ms for Good. Practice ignores time. Negative timing means early.
3. [HitMix.cs](../Assets/HitMix.cs) samples combo, precision and density for that hit. [AudioLab.cs](../Assets/AudioLab.cs) applies switches. [StageAudio.cs](../Assets/StageAudio.cs) plays the cues.
4. [SakuraAudioMonitor.cs](../Assets/SakuraAudioMonitor.cs) stores the last 64 events without recording mic audio. Open **Sakura → 音频开发者模式**. Click a column to hold an event, **回到实时** to follow the newest one, **只听音效** for FX only or **还原** to restore switches.

| Cue | Rule | What to listen for |
| --- | --- | --- |
| Edge · 起音 | Timed hit with precision above 0.05 | A brighter attack close to the beat |
| Combo10 · 十连 | Every tenth hit | A dedicated accent |
| Bloom · 铃音 | After ten hits, skip the milestone and cool down for 135–320 ms | Bell gain grows with the streak |
| Air · 尾音 | At least ten hits, a gap of 146 ms or more and a 320–480 ms cooldown | More room for the tail in sparse phrases |

彩色格表示播放请求已提交，灰紫格表示该层被关闭，暗格表示不符合触发条件，红格表示未能提交。列按事件排列。播放器数显示 Unity AudioSource 的忙碌状态。输入条来自检测器，Silk 和 Petal 显示包络处理后的最近一块音频峰值。它们都不能用来测量声卡往返延迟。

In the studio setup, Precision, Combo and Density drive ADX AISAC controls. This repo uses local gain curves. The timeline distinguishes submitted, switched off, ineligible and unsubmitted requests. It does not measure speaker output. See [FlowerScore.cs](../Assets/FlowerScore.cs) for bar scheduling and [StemFader.cs](../Assets/StemFader.cs) for sample-level fades.

## 改一段谱 / Change a phrase

Both studies are ready to play. To change a riff, edit the MIDI patterns in [Tools/score.py](../Tools/score.py) and run `python3 Tools/score.py` with NumPy installed. This overwrites the generated WAVs and charts, so commit your changes first. The included script uses 24 kHz mono PCM. Change one pitch at a time and check Replay after each change.

Each space-delimited row in [Riff.txt](../Assets/Art/Riff.txt) or [AiRiff.txt](../Assets/Resources/AiRiff.txt) contains string (1 = high E), fret, sounding MIDI note, display time in seconds, judgement time in seconds, duration in seconds and optionally a gesture such as `bend` or `slide`. Sort times in ascending order. A slide needs a following note. Keep the backing, isolated lead and mixed replay aligned. Petal Rush also needs matching Silk and Petal stems. The A/B test uses the first 34 notes. Moonrise leaves its improvisation window uncharted and marks the return in [Expression.cs](../Assets/Expression.cs).

## 可选 macOS 输入 / Optional macOS input

Default input uses Unity Microphone. For explicit interface and channel selection on macOS, build the included native source locally with `bash Tools/build-input.sh` using Apple command line tools. Then enable `SAKURA_COREAUDIO` in Unity's Standalone Scripting Define Symbols. In Timing, select Input device. Remove the define to return to the default path. No compiled plug-in is tracked. Local monitoring stays in your amp or DAW.

## 验证 / Verification

On macOS, from the project root with the project closed in Unity, set `UNITY` to the full path of the editor executable. The commands below create and locally sign a test build and run a muted regression pass. The test reads the built-in replay and does not open a microphone.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod Make.Export -logFile "$PWD/build.log"
bash Tools/verify-mac.sh
```

The test covers 12 cue starts, A/B, the timing calibration calculation, tap judgement, Full Bloom and the free phrase. Look under `Build/qa` for captures. Expected replay counts for the bundled studies are 175 and 45. These synthetic inputs check for regressions and do not predict live guitar accuracy.

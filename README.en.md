# Sakura Strings · 桜弦 🌸

[中文](README.md) · [Audio design and chart format](docs/audio.md) · [Asset notes](ASSETS.md)

I put an arcade-style TAB overlay on a guitar cover of *Senbonzakura*. I wanted friends who don’t play guitar to feel how busy that riff gets. Then I looked at all those notes racing toward the line and thought, hang on… why can’t I plug my guitar in and play this? 😆

<p align="center">
  <img src="docs/bloom.png" width="23%" alt="Full Bloom with a six-string chart">
  <img src="docs/free-phrase.png" width="23%" alt="A cherry branch appears in the improv section">
  <img src="docs/audio-lab.png" width="23%" alt="A/B and layer controls">
  <img src="docs/results.png" width="23%" alt="Full combo results in Japanese">
</p>

## Play a round

1. Open the repository root in Unity Hub. Tested with **Unity 6000.0.82f1 on macOS**. Open [Assets/Sakura.unity](Assets/Sakura.unity), choose a portrait 9∶16 Game view and press Play.
2. Try **Replay**, or pick **Tap mode** and press F, J or Space as notes hit the line. Tapping the TAB works too. Tap mode checks rhythm only. The ☰ menu offers English, Japanese, Simplified Chinese and Traditional Chinese.
3. For guitar, send a clean mono signal to channel 1 of your default system input. Use headphones. Click **Connect Input** and allow microphone access. **Practice** waits for the right pitch. **Challenge** adds the clock. Replay disconnects live input.

TAB assumes Drop D. The detector accepts matching pitches on other strings. Play single notes. If you like distortion, monitor your amp separately and keep the game input clean. For less intense visuals, switch Effects to Soft under Timing.

## Listen to the tenth note

In **☰ → Audio lab**, press **Compare** while idle with input disconnected. You’ll hear the same 34 hits twice. On the dynamic pass the bell steps aside on each tenth hit so the combo accent has room. Try muting Bell or listening to Edge alone.

- **Petal Rush** · 154 BPM. Fill the meter to bring in strings on a bar line and plucks a bar later.
- **Moonrise** · 137 BPM. A flowering branch marks a short improv break around 16 seconds. Play your own phrase and return on G5.
- **Sakura → 音频开发者模式** opens the dockable Audio Director in Unity. Click a Cue Trace column to hold one hit’s details while playback continues. The editor tools use Chinese labels.

The studio version uses CRIWARE ADX and Atom Craft. This public build runs the trigger logic with Unity Audio and fresh synthetic sounds. Two original practice studies replace the cover recordings. No SDK, proprietary sound bank or performance footage is bundled.

What would your ten-note streak sound like? [Tell me](https://github.com/vikkylouie23/Sakura-Strings/issues), fork it, or send a PR. If this gets you reaching for your guitar, a star would make my day. 🎸

Code is licensed under [GPL-3.0-only](LICENSE). See [ASSETS.md](ASSETS.md) for the separate media terms.

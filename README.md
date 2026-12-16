# 桜弦 · Sakura Strings 🌸

**把电吉他当手柄的音游。** A rhythm game you play with a real electric guitar.

[English](README.en.md) · [声音设计与改谱 / Audio & charts](docs/audio.md) · [素材说明 / Assets](ASSETS.md)

我很喜欢看别人打音游。哪怕我一个键都没按，看到一大串音符撞线、连击数往上跳，还是会跟着紧张。

拍《千本樱》翻弹的时候，我就想，能不能让不弹吉他的朋友，也看得出这一段到底有多忙？于是我给六线谱加了加速、撞线停顿和樱花。剪完以后又忍不住想，既然都做成这样了，要不接上吉他，真的玩一局？😆

<p align="center">
  <img src="docs/bloom.png" width="23%" alt="Petal Rush 满开时的横向六线谱">
  <img src="docs/free-phrase.png" width="23%" alt="Moonrise 自由乐句里长出的樱花枝">
  <img src="docs/audio-lab.png" width="23%" alt="音效调试的 A/B 和分层开关">
  <img src="docs/results.png" width="23%" alt="日语界面中的通关成绩">
</p>

## 来玩一局 🎸

1. 用 Unity Hub 打开仓库根目录。开发和测试使用 **Unity 6000.0.82f1**，macOS。打开 [Assets/Sakura.unity](Assets/Sakura.unity)，Game 视图选 **9∶16**，按 Play。
2. 没带琴也能玩。点 **Replay** 看一遍，或者点 **Tap mode**，在音符撞线时用 F、J、空格或直接点谱面。键盘模式只判节奏。右上角 ☰ 可以切换简中、繁中、English 和日本語。
3. 接琴时，先把声卡设为系统默认输入，让吉他干声进第一通道。戴上耳机，再点 **Connect Input** 并允许麦克风权限。**Practice** 会等你找到对的音，**Challenge** 要跟拍。点 Replay 会断开实时输入。

谱面按 Drop D 标把位。游戏听的是音高，同一个音换根弦弹也可以。先试单音，和弦暂时不判。想听失真，可以单独开效果器监听，把干声送进游戏。觉得光效太强，可以在 Timing 里把 Effects 调成 Soft。

## 我最想让你听的一小段

我做游戏音频，写这个项目时有个小纠结。弹得越密，奖励音越容易挤成一团。第十个音到了，我想把那一下留给连击，所以让铃声歇一下。

没接输入、曲子停着时，打开 **☰ → Audio lab → Compare**。同样的 34 个音会响两次。试试关掉 Bell 再听，或者只留 Edge。也欢迎你试试自己的做法。

- **Petal Rush** · 154 BPM。连击蓄满后等到小节线，先加弦乐，下一小节再加拨弦。
- **Moonrise** · 137 BPM。约第 16 秒，谱面会长出一段樱花枝。这里你可以自己发挥，看到 G5 时再回到谱面。
- **Sakura → 音频开发者模式** 可以停靠在 Unity 里。点 Cue Trace 的一列，看看那一音为什么响了铃、为什么尾音没出来。锁住详情时，音乐照常往前走。

## 视频里的那版呢？

视频里的工作工程使用 CRIWARE ADX / Atom Craft。这里用 Unity Audio 实现了同一套触发规则，声音重新合成。仓库附两首为公开版写的小练习曲和谱面，直接打开就能跑。翻弹歌曲、实拍、商业中间件和工程音色库留在本地。公开版和视频里的听感会有区别。

## 一起玩吧 🥳

你会给十连加什么声音？你喜欢哪一个音弹对时的手感？不会写代码也欢迎在 [Issues](https://github.com/vikkylouie23/Sakura-Strings/issues) 留言，告诉我你在哪一秒听到了什么。想自己试就 Fork 一份，改完也欢迎发 PR。别把没获准分享的歌曲、插件或录音传上来喔。

要是这棵小樱花树让你也想拿起吉他，顺手给颗 Star 我会超开心的。🌸

代码采用 [GPL-3.0-only](LICENSE)。音乐、谱面、美术和截图见 [单独说明](ASSETS.md)。

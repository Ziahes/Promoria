<p align="center">
  <b>English</b> · <a href="README.es.md">Español</a>
</p>

<p align="center">
  <img src="src/Promoria/Assets/promoria.svg" alt="Promoria" width="140" />
</p>

<h1 align="center">PROMORIA</h1>
<p align="center"><b>Promo videos for your apps, made on your desktop.</b><br/>Screenshots in, a vertical video for TikTok, Reels and Shorts out.</p>


https://github.com/user-attachments/assets/60f1382c-b221-4bbb-b96c-82c5b9e4e803

---

Promoria turns a few screenshots of your app into a **vertical promo video** ready to post on TikTok,
Instagram Reels or YouTube Shorts. Describe your app, add your screens, and Promoria writes the texts,
animates every scene and exports the MP4. No video editor, no timeline.

## ✨ Features

- 🎬 **Video, done for you**: up to 1920 px at 30 or 60 fps, with your app's colors, logo and name, animated texts and smooth fades.
- ✨ **Texts written by AI**: an opening hook, one caption per screen and a closing call to action, in English or Spanish.
- 🧠 **Local AI included**: a model that runs on your PC, offline and free, downloaded once (2.5 GB). No account needed.
- ☁️ **Or use the cloud**: OpenAI, Google Gemini or Claude with your own API key. They look at your screenshots and write from what they see.
- 📐 **Three formats**: vertical 9:16 for TikTok, Reels and Shorts, square 1:1 for Instagram and horizontal 16:9 for YouTube.
- 🎨 **Four styles**: Modern, Minimal light, Neon and Gradient, each with its own colors and typeface.
- 🎞️ **Transitions** between scenes: fade, slide, zoom or cut.
- 🔤 **Text animations**: rise, typewriter, word by word, slide in or bounce.
- 🌌 **Animated backgrounds**: flowing colour, particles or lights, and an **opening with your logo**.
- 🏁 **Closing scene** with your logo, the app name, a call to action and your download link.
- 🗣️ **Natural voice**: the texts read aloud by natural voices that run on your PC (Kokoro), or by Gemini voices with your key. Hear them in the preview.
- 🔍 **Focus areas**: mark up to three parts of a screenshot and the camera zooms into each in turn, with the whole window growing, so wide screens still read well on a phone.
- ✨ **Highlight**: a glowing frame marks the focus area before the camera moves in.
- 💻 **Laptop frame**: show your screenshots on the screen of a laptop.
- 👆 **Animated cursor**: a mouse pointer moves to the focus area and clicks before the camera zooms in.
- 🏷️ **Brand templates**: save your app's name, logo, colour, style, effects, music and voice, and start the next video with them in one click.
- 📸 **Capture mode**: work in your app and press Ctrl+Alt+P on every screen you want; each capture becomes a scene.
- 🎥 **Video clips**: record your app with Ctrl+Alt+R in capture mode, or add your own video files, and use them as scenes.
- 📦 **All formats at once**: export the vertical, square and horizontal videos in one go.
- 📱 **Made for TikTok**: the vertical video keeps clear of the buttons and texts the apps draw on top.
- 👀 **Editor with a big preview**: scenes on the left, the video in the middle and every setting on the right.
- 🎨 **Color from your logo**: choose your logo and the video takes its main color.
- 🎵 **Music made for your video**: Promoria composes an original track in four styles (Energy, Tech, Chill and Epic), with every scene change on the beat and a final chord at the end. Nothing to license. Or use your own music file.
- 🎚️ **Volume** for the music and the voice; the music goes down only while the voice speaks.
- 🖱️ **Drag and drop** screenshots or a project onto the window, and reorder scenes by dragging them.
- 💾 **Projects**: save everything in a `.promoria` file, next to your images, and export a new video when your app changes. Promoria warns you before losing unsaved changes.
- ⬆️ **Updates from the app**: check for a new version and install it without leaving Promoria.
- 🔐 **Your keys stay safe**: API keys are stored encrypted for your Windows user.
- ↩️ **Undo and redo** any change, **duplicate scenes** and **crop screenshots**.
- 🐙 **Fill in from GitHub**: paste your repository's address and Promoria takes the name, description and logo.
- ⚡ **Fast exports** with your graphics card (NVIDIA, AMD or Intel), and a **total length** you choose, shared out between the scenes.
- ✅ **Review before exporting**: warnings for missing texts, blurry screenshots, videos too long for Shorts and more.
- ⌨️ **Keyboard shortcuts**: Ctrl+N, Ctrl+O, Ctrl+S, Ctrl+E, Ctrl+Z, Ctrl+Y, Ctrl+D, Ctrl+Alt+P and Ctrl+Alt+R.
- 🌍 **English and Spanish** interface, switchable from Settings.
- 🌙 **Clean dark interface**, built with Avalonia.

## 📥 Download

Get it from the [Releases](https://github.com/Ziahes/Promoria/releases/latest) page. No .NET installation required, and FFmpeg is included.

- **Installer** (`Promoria-Setup-…-win-x64.exe`, recommended): adds Promoria to the Start menu, can create a
  desktop shortcut and can be uninstalled from Windows Settings.
- **Portable** (`Promoria-…-win-x64.zip`): extract it anywhere and run `Promoria.exe`.

Requires Windows 10 or 11 (64-bit). The local AI works on any modern CPU; 8 GB of RAM or more is recommended.

## 🚀 How it works

1. **Your app**: name, logo and a short description of what it does, or fill them in from its GitHub repository.
2. **Scenes**: add screenshots or clips, or capture a window. Optionally, mark focus areas and write a note about what each screen shows.
3. **Texts with AI**: press *Write texts with AI*. Edit anything you like.
4. **Export video**: choose where to save the MP4 and post it.

## 🛠️ Build from source

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download) and [FFmpeg](https://ffmpeg.org) on your PATH
(for example `winget install Gyan.FFmpeg`).

```bash
git clone https://github.com/Ziahes/Promoria.git
cd Promoria
dotnet run --project src/Promoria
```

You can also open `Promoria.slnx` in Visual Studio 2022/2026 or Rider.

To build the portable Windows version:

```bash
dotnet publish src/Promoria -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish/win-x64
```

The `runtimes` folder next to `Promoria.exe` contains the local AI engine and the `voices` folder the voices;
both must be shipped with it, together with `ffmpeg.exe`.

To build the installer, publish first, copy `ffmpeg.exe` into `publish/win-x64` and compile the script with
[Inno Setup 6](https://jrsoftware.org/isinfo.php):

```bash
ISCC.exe installer/promoria.iss
```

## 📁 Project structure

```
Promoria/
├─ src/
│  └─ Promoria/           Avalonia app (MVVM)
│     ├─ Localization/    Interface texts in English and Spanish
│     ├─ Models/          Project and scenes
│     ├─ Services/        Frame drawing, music, video export, local and cloud AI, window capture and settings
│     ├─ ViewModels/
│     ├─ Views/           Main window, focus areas, window capture and settings
│     └─ Assets/
└─ installer/             Windows installer script (Inno Setup)
```

- **Adding or fixing texts**: edit `src/Promoria/Localization/UiText.cs` (the same text in every language).

## 💾 Where data is stored

- Settings: `%APPDATA%\Promoria\settings.json` (language, AI service and your encrypted API keys).
- Brand templates: `%APPDATA%\Promoria\templates.json`.
- Local AI and voice models: `%LOCALAPPDATA%\Promoria\models\`.
- Window captures, clips and cropped screenshots: `Pictures\Promoria\`.
- Logos taken from GitHub: `%LOCALAPPDATA%\Promoria\logos\`.

Your projects and videos are saved wherever you choose.

## 🙌 Credits

- Video encoding by [FFmpeg](https://ffmpeg.org) (GPL-3.0), shipped as a separate program.
- Local AI with [LLamaSharp](https://github.com/SciSharp/LLamaSharp) and [llama.cpp](https://github.com/ggml-org/llama.cpp),
  running [Qwen3 4B Instruct](https://huggingface.co/Qwen/Qwen3-4B-Instruct-2507) (Apache-2.0).
- Natural voices with [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) (Apache-2.0) through [KokoroSharp](https://github.com/Lyrcaxis/KokoroSharp).
- Drawing with [SkiaSharp](https://github.com/mono/SkiaSharp), interface built with [Avalonia](https://avaloniaui.net).
- See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for details.

## ☕ Support

Promoria is free and open source. If it's useful to you and you'd like to support its development, you can buy me a coffee:

[![Support Promoria on Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20Promoria-FF5E5B?logo=ko-fi&logoColor=white&style=for-the-badge)](https://ko-fi.com/ziahes)

## 📜 License

[MIT](LICENSE) · [Changelog](CHANGELOG.md)

<p align="center">
  <b>English</b> · <a href="CHANGELOG.es.md">Español</a>
</p>

# Changelog

All notable changes to Promoria are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.7.0] - 2026-12-01

Faster exports and videos of the length you want.

### Added

- **Export with the graphics card**: Promoria finds out whether the PC's NVIDIA (NVENC), AMD (AMF) or Intel
  (Quick Sync) encoder works and uses it, which is usually several times faster, above all at 60 fps. If the card
  fails with a video, it is exported with the processor by itself. It can be turned off in Settings → General.
- **Total length**: choose 15, 30, 45, 60 or 90 seconds and Promoria shares the time between the scenes, giving
  each one at least the time to read its text and to zoom, and more to screenshots than to text-only scenes.

## [0.6.0] - 2026-12-01

Tools to get every video right before it goes out.

### Added

- **Fill in from GitHub**: paste your repository's address in Link and Promoria fills in the app's name,
  description and link, finds the logo among the repository's images and takes its colour.
- **Review before exporting**: Promoria warns about scenes without text or with too much to read, screenshots
  that will look blurry, vertical or square videos longer than 3 minutes (no longer Shorts on YouTube), and a
  missing name, logo or closing link. You can keep editing or export anyway.
- **Duplicate scene** with its button or Ctrl+D, to show the same screen with another text or zoom.
- **Crop screenshots**: keep only the part you want. The crop is saved as a new image and the focus areas move
  with it.

### Changed

- **Your own music file now plays in the preview**, and sounds the same as in the exported video: it repeats if
  it is shorter than the video, fades out at the end, is levelled like the composed music and goes down while
  the voice speaks.
- The buttons to change the image, crop it and set the focus areas fit on two rows.

## [0.5.0] - 2026-11-30

Video clips, a camera that tours your screens and more movement everywhere.

### Added

- **Video clips as scenes**: record the window in front with Ctrl+Alt+R in capture mode (up to 60 seconds, with
  the mouse pointer and without sound), or add your own MP4, MOV, MKV, WebM, AVI or M4V files. They work like
  screenshots: focus areas, laptop frame, cursor and AI texts.
- **Up to three focus areas per scene**: the camera zooms into the first one and then travels to the next ones,
  pulling back a little between them. The animated cursor follows and clicks on each one.
- **Text animations**: Rise, Typewriter, Word by word, Slide in and Bounce.
- **Opening with logo**: the video can start with the logo spinning in, a ring and a gleam, and the app name.
- **Animated backgrounds**: Still, Flowing colour, Particles or Lights, in the video's colours.
- **60 fps export**, for smoother videos.
- **Undo and redo** with Ctrl+Z and Ctrl+Y, and buttons in the top bar.

### Changed

- The capture mode card no longer appears in screenshots or clips.
- Brand templates also keep the text animation, opening, background and frame rate.
- Scenes with more than one focus area get longer if they need time for the camera.

## [0.4.0] - 2026-11-30

Music made for every video, an animated cursor and brand templates.

### Added

- **Music composed by Promoria**: an original track made to fit each video, in four styles (Energy, Tech, Chill and
  Epic). The tempo is chosen so every scene change lands on the beat, the hook starts softer, the track builds before
  the end and closes on a final chord. *Another variation* changes the key, chords and tempo. Nothing to license.
  The preview plays it too.
- **Volume** for the music and for the voice, saved with each project.
- **Animated cursor**: a mouse pointer glides to the focus area and clicks before the camera zooms in. It can be
  switched on and off.
- **Brand templates**: save the name, logo, colour, link, description, format, style, effects, music and voice of an
  app, and apply them to a new video in one click.

### Changed

- **Music under the voice** only goes down while the voice is speaking, smoothly, and comes back up for the ending.
  Your own music file is lowered the same way.
- A limiter keeps the audio from clipping when the volumes are turned up.
- Projects from earlier versions keep their own music file, or no music.

## [0.3.0] - 2026-11-30

A new editor, natural voices and faster captures.

### Added

- **Natural voice**: the texts read aloud by Kokoro voices that run on the PC after a one-time 320 MB download,
  or by Gemini voices with the user's key. Scenes get longer when their text needs it, and music plays quieter
  under the voice. The preview plays the voice too.
- **Capture mode**: Ctrl+Alt+P captures the window in front, in any app, and adds it as a scene; a small card
  counts the captures and stops the mode.
- **Laptop frame** for the screenshots, which can be switched on and off.
- **Highlight**: a glowing frame and a spotlight mark the focus area before the camera zooms in.
- **Export several formats at once**: tick the other formats to save them next to the main video.
- **Keyboard shortcuts**: Ctrl+N, Ctrl+O, Ctrl+S and Ctrl+E.

### Changed

- **New editor layout**: scene strip on the left, a large preview with play controls in the middle and a panel with
  Scene, Video and App tabs on the right.
- **Settings** now open as a panel with General, AI, Shortcuts and About tabs, and Cancel and Save buttons.
- **Zoom**: the whole window grows towards the camera, with its corners and shadow, instead of being cropped.
- **Vertical videos** keep clear of what TikTok, Reels and Shorts draw on top.

## [0.2.0] - 2026-11-30

More ways to make your video: three formats, four styles, transitions, a closing scene with your logo,
and updates from the app.

### Added

- **Formats**: vertical 9:16 (TikTok, Reels, Shorts), square 1:1 (Instagram) and horizontal 16:9 (YouTube),
  each with its own layout.
- **Styles**: Modern, Minimal light, Neon and Gradient, each with its own colors and typeface.
- **Transitions** between scenes: fade, slide, zoom or cut.
- **Closing scene**: the logo pops in, followed by the app name, a closing line and the download link in a
  pill of the app's color. The AI now writes its call to action there.
- **Download link** field for the app.
- **Drag and drop**: drop screenshots on the window to add scenes, or a `.promoria` file to open it.
- **Reorder scenes by dragging** them by their handle.
- **Unsaved changes**: the title shows a dot, and New, Open and closing the window ask before losing changes.
- **Updates from the app**: Promoria checks for a new version on launch, and Settings → About can download
  and install it.

### Changed

- Projects store the paths of screenshots, logo and music relative to the project file, so a project folder
  can be moved or shared. Older projects open as before.
- The left column is split into "Your app" and "Video".

## [0.1.0] - 2026-11-30

Promoria's first release: turn a few screenshots of your app into a vertical promo video.

### Added

- **Vertical promo videos**: 1080×1920 MP4 at 30 fps, with a background in the app's color, its logo
  and name, animated captions, short fades between scenes and optional background music that loops
  and fades out. Encoded with FFmpeg, which is included.
- **Scenes** from screenshots or text only, each with its own caption and duration, that can be
  reordered and removed.
- **Focus area**: mark the important part of a screenshot and the camera zooms into it after
  showing the whole screen.
- **Capture a window**: pick any open window and Promoria captures it, even behind other windows,
  saving the image in `Pictures\Promoria`.
- **Live preview** of the selected scene, and playback of the whole video.
- **Texts written by AI**: an opening hook, one caption per screen and a closing call to action, in
  English or Spanish.
  - **Local AI** with Qwen3 4B Instruct through LLamaSharp: runs on the CPU, offline, after a one-time
    2.5 GB download.
  - **Cloud AI** with OpenAI, Google Gemini or Claude using the user's own API key. These see the
    screenshots. Keys are stored encrypted for the current Windows user.
- **Main color from the logo**, editable by hand.
- **Projects** saved as `.promoria` files, with a suggested name for the exported video.
- **Settings** window with the interface language and the AI service.
- English and Spanish interface, defaulting to the system language.
- Windows installer and portable version, both self-contained.
- MIT license, bilingual README and CHANGELOG, and third-party notices.

### Security

- Pinned `Tmds.DBus.Protocol` to 0.21.3 to avoid the vulnerability
  [GHSA-xrw6-gwf8-vvr9](https://github.com/advisories/GHSA-xrw6-gwf8-vvr9) inherited from Avalonia.

[0.7.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.7.0
[0.6.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.6.0
[0.5.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.5.0
[0.4.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.4.0
[0.3.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.3.0
[0.2.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.2.0
[0.1.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.1.0

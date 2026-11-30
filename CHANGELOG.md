<p align="center">
  <b>English</b> · <a href="CHANGELOG.es.md">Español</a>
</p>

# Changelog

All notable changes to Promoria are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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

[0.1.0]: https://github.com/Ziahes/Promoria/releases/tag/v0.1.0

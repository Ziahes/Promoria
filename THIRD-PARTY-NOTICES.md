# Third-party notices

Promoria is released under the MIT License (see `LICENSE`). It uses and ships the following third-party software.

## FFmpeg

Promoria ships `ffmpeg.exe` as a separate program, which it runs to encode the videos.
FFmpeg is licensed under the GNU General Public License (GPL) version 3, because the included build uses libx264.

- Website and source code: https://ffmpeg.org
- Windows build: https://www.gyan.dev/ffmpeg/builds/
- License: https://www.gnu.org/licenses/gpl-3.0.html

## Qwen3 4B Instruct 2507 (AI model)

The local AI model is not included in Promoria: it is downloaded from Hugging Face the first time the user asks for it.
It is released by the Qwen team (Alibaba Cloud) under the Apache License 2.0.

- Model: https://huggingface.co/Qwen/Qwen3-4B-Instruct-2507
- File downloaded (GGUF): https://huggingface.co/lmstudio-community/Qwen3-4B-Instruct-2507-GGUF

## Libraries

| Library | License |
|---|---|
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | MIT |
| [LLamaSharp](https://github.com/SciSharp/LLamaSharp) | MIT |
| [llama.cpp](https://github.com/ggml-org/llama.cpp) (engine shipped with LLamaSharp) | MIT |
| [Inter font](https://github.com/rsms/inter) | SIL Open Font License 1.1 |

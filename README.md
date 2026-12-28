# Raptor AutoClip

[Français](README.fr.md) · [Test evidence](PROJECT_STATUS.md) · [Roadmap](ROADMAP.md)

Windows x64 development alpha for local recordings. Suggestions indicate energy rises, not confirmed laughter.

Install the .NET 10 SDK and put ffmpeg, ffprobe and ffplay on PATH with libx264 and AAC support. Optional offline speech requires whisper-cli on PATH and a local multilingual ggml model. See [dependencies](docs/DEPENDENCIES.md). Run `dotnet restore --locked-mode` then `./scripts/Start.ps1`.

Switch to EN, confirm recording rights, open MP4 or MKV, choose a track and language, optionally select a .bin model and analyze. Rescore without decoding again. Select or add a marker, listen, adjust the range and pin it. Reopen the same source to restore your work. Set horizontal focus and export landscape, portrait or both with optional SRT. Escape cancels. Retry a failed ratio individually.

No uploads. Purging temporary speech files keeps exports and local indexes, which contain paths, transcripts and pins.

## Raptor Hub

`raptor-autoclip` runs independently. The [development manifest](raptor.json) has no packages. See [integration status](RAPTOR_HUB_STATUS.md).

[MIT License](LICENSE) for AutoClip. External tools and models retain their own licenses.

In Edit, use Start, Middle or End to compare both frames. Click again after adjusting the crop or clip boundaries.

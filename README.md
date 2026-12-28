# Raptor AutoClip

[Français](README.fr.md) · [Test evidence](PROJECT_STATUS.md) · [Roadmap](ROADMAP.md)

Windows x64 development alpha for local recordings. Review energy peaks and optional laughter suggestions by ear.

## Windows x64 portable alpha

[Download the prerelease](https://github.com/raptorzenith/Raptor-AutoClip/releases/tag/v0.1.0-alpha.3), compare Get-FileHash with SHA256SUMS.txt and extract the unsigned ZIP into a new writable directory. .NET is included. No administrator access needed.

If FFmpeg, ffprobe and ffplay are not on PATH, run `./Install-Tools.ps1` from PowerShell in that directory. Use `./Install-Tools.ps1 -Speech` to include whisper.cpp and the multilingual tiny model. Only this optional script downloads components. To supply verified files locally add `-OfflineFolder D:\Tools` with ff.zip, w.zip and tiny.bin matching the script hashes.

Launch AutoClip.exe, switch to EN and select tools/whisper/tiny.bin for transcription. Reopen with matching settings to resume. Clearing temporary clips also clears checkpoints. Search matches transcript text even without an energy peak. To upgrade, use a fresh directory and keep the previous one for rollback. Remove the extracted directory to uninstall. Local data stays in %LOCALAPPDATA%\Raptor\raptor-autoclip.

## Experimental laughter detection

Run `./Install-Tools.ps1 -Laughs` in the extracted ZIP, optionally with `-Speech`. Include yamnet.onnx in offline setup files. Restart AutoClip, enable Laugh detection, analyze and select Possible laughs. This works without transcripts. Separate default thresholds are 10/100 for laughs and 60/100 for energy. Reanalyze older projects to apply the updated filter. Scores are uncalibrated. If available, the previous transcript segment may extend the lead-in to 20 seconds. On 113 held-out recordings, 13 of 21 laughs were detected with two false alarms. [Protocol and limitations (FR)](docs/VALIDATION_ALPHA3.md).

The standalone EXE requires FFmpeg and ffprobe on PATH. Optional model location is tools/yamnet.onnx next to the executable. Prefer the ZIP for first setup.

## From source

Install the .NET 10 SDK and put ffmpeg, ffprobe and ffplay on PATH with libx264 and AAC support. Optional offline speech requires whisper-cli on PATH and a local multilingual ggml model. See [dependencies](docs/DEPENDENCIES.md). Run `dotnet restore --locked-mode` then `./scripts/Start.ps1`.

Switch to EN, confirm recording rights, open MP4 or MKV, choose a track and language, optionally select a .bin model and analyze. Rescore without decoding again. Select or add a marker, listen, adjust the range and pin it. Reopen the same source to restore your work. Set horizontal focus and export landscape, portrait or both with optional SRT. Escape cancels. Retry a failed ratio individually.

No uploads. Purging temporary speech files keeps exports and local indexes, which contain paths, transcripts and pins.

## Raptor Hub

`raptor-autoclip` runs independently. The [manifest](raptor.json) lists ZIP and EXE builds. The Hub still requires source approval. See [integration status](RAPTOR_HUB_STATUS.md).

[MIT License](LICENSE) for AutoClip. External tools and models retain their own licenses.

In Edit, use Start, Middle or End to compare both frames. Click again after adjusting the crop or clip boundaries.

# Raptor AutoClip

## 0.1.0-alpha.1 · Windows x64 · Préversion

Télécharger le ZIP portable, l’extraire dans un nouveau dossier accessible en écriture et lire README.fr.md. .NET est inclus. FFmpeg et ffprobe sont nécessaires pour importer et exporter. Si les outils ne sont pas déjà installés, ouvrir PowerShell dans le dossier extrait et lancer `./Install-Tools.ps1`. Ajouter `-Speech` pour Whisper et son modèle multilingue. Ouvrir AutoClip.exe et sélectionner tools/whisper/tiny.bin pour transcrire.

- Import MP4/MKV, analyse RMS par seconde, transcription locale facultative, recherche avec contexte et reprise par blocs de 30 secondes.
- Écoute, épingles, montage horizontal et aperçus aux deux formats. Export 1080p en MP4 16:9 et 9:16, sous-titres SRT facultatifs.
- Le score mesure une hausse sonore. La recherche de « rires » dépend du texte produit. Pas de reconnaissance garantie des émotions. Vérifier les coupes, surtout en cadence variable.
- Archive non signée. Aucun envoi de média. Intégration Hub en attente de revue.

### English

Extract the portable ZIP into a new writable directory. .NET is included. Supply FFmpeg and ffprobe on PATH or run `./Install-Tools.ps1` in PowerShell inside the extracted folder. Add `-Speech` for optional local transcription. Launch AutoClip.exe, switch to EN and select tools/whisper/tiny.bin for speech. Unsigned alpha. Audio peaks do not establish laughter. Review framing and sync before sharing.

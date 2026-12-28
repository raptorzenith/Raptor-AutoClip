# Raptor AutoClip

[English](README.md) · [Recette](PROJECT_STATUS.md) · [Cahier des charges](docs/SPECIFICATIONS.md)

Alpha Windows x64 pour extraire deux cadrages d’un enregistrement autorisé. Le score indique une hausse sonore. Il ne prouve ni rire ni émotion.

## Alpha portable Windows x64

[Télécharger la préversion](https://github.com/raptorzenith/Raptor-AutoClip/releases/tag/v0.1.0-alpha.1). Extraire le ZIP dans un nouveau dossier accessible en écriture. Comparer son empreinte avec SHA256SUMS.txt via Get-FileHash. L’archive n’est pas signée. .NET est inclus. Aucun droit administrateur nécessaire.

1. Si FFmpeg, ffprobe et ffplay sont déjà dans le PATH, passer directement à AutoClip.exe. Sinon, dans PowerShell depuis le dossier extrait, exécuter `./Install-Tools.ps1`. Avec `./Install-Tools.ps1 -Speech`, le script télécharge aussi whisper.cpp et le modèle multilingue tiny. Seul ce script optionnel contacte les fournisseurs. Les téléchargements sont vérifiés avant extraction.
2. Pour une installation sans réseau, ajouter `-OfflineFolder D:\Outils` avec ff.zip (Gyan 9.1 Essentials), w.zip (whisper.cpp b5907 x64) et tiny.bin (ggml-tiny.bin). Voir [les empreintes et provenances](docs/DEPENDENCIES.md) et le script. Si les scripts sont bloqués, utiliser les programmes officiels déjà installés via le PATH.
3. Lancer AutoClip.exe. Pour transcrire, choisir tools/whisper/tiny.bin. Après interruption, ouvrir la même source avec les mêmes paramètres et relancer l’analyse. La purge supprime aussi les reprises. La recherche parcourt tout le texte, y compris les segments sans pic. « Rires » trouve une mention écrite uniquement.
4. Mettre à jour dans un nouveau dossier, conserver l’ancien pour revenir en arrière. Retirer le dossier décompressé pour désinstaller. Les index et sauvegardes restent dans %LOCALAPPDATA%\Raptor\raptor-autoclip. Le Hub ne gère pas cette archive.

## Depuis les sources


Installer .NET 10 SDK et placer ffmpeg, ffprobe et ffplay dans le PATH (H.264 libx264 et AAC). Pour transcrire, ajouter whisper-cli et choisir un modèle multilingue local. Voir [les versions testées](docs/DEPENDENCIES.md). Depuis la racine du dépôt, exécuter `dotnet restore --locked-mode` puis `./scripts/Start.ps1`.

1. Confirmer les droits, ouvrir un MP4 ou MKV et choisir la piste et la langue. Pour le texte, sélectionner un fichier ggml .bin. Sans modèle, la courbe reste disponible.
2. Analyser. Le seuil initial est de 60/100. Recalculer modifie la sélection sans relancer Whisper. Sur une vidéo muette, utiliser un repère manuel après analyse.
3. Sélectionner une proposition, écouter, ajuster les secondes puis épingler. Rouvrir le même fichier pour retrouver le montage. Le réglage horizontal de 0 à 100 % s’applique au rendu courant.
4. Choisir les ratios, éventuellement un SRT et un dossier. Pour reprendre après échec, choisir uniquement le format manquant. Échap annule la tâche en cours.

Aucun transfert. Le dossier local décrit dans [l’intégration](docs/RAPTOR_HUB.md) contient chemins, texte et épingles. Purger les extraits retire les WAV et JSON temporaires de Whisper. Les index et exports restent sur disque.

## Raptor Hub

`raptor-autoclip` fonctionne indépendamment du Hub. [Manifeste de développement](raptor.json) sans paquet. [Limites](RAPTOR_HUB_STATUS.md).

[Licence MIT](LICENSE) pour AutoClip. Les outils et modèles externes conservent leurs licences.

Dans Montage, utiliser Début, Milieu ou Fin pour comparer les deux cadrages. Après modification du cadre ou des bornes, cliquer à nouveau pour actualiser les images.

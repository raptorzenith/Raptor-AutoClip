# Raptor AutoClip

[English](README.md) · [Recette](PROJECT_STATUS.md) · [Cahier des charges](docs/SPECIFICATIONS.md)

Alpha Windows x64 pour extraire deux cadrages d’un enregistrement autorisé. Le score indique une hausse sonore. Il ne prouve ni rire ni émotion.

## Démarrer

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

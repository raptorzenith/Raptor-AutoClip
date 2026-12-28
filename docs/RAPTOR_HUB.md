# Raptor AutoClip — intégration prévue

[Schéma 1.0 épinglé](https://github.com/raptorzenith/Raptor-Catalog/blob/be00e36ad9a082272e4870dd1c1c536f52e78725/schemas/raptor.schema.json) · [Contrat du Hub](https://github.com/raptorzenith/Raptor-Hub/blob/23efc4cdfca9a04423eb7bd5266b1f5e0d26a3ac/docs/RAPTOR_HUB.md)

`raptor-autoclip` · desktop · multimedia · cible Windows x64 · langues prévues FR/EN. Canal alpha Windows x64. Alpha MIT, dépôt raptorzenith/Raptor-AutoClip. ZIP portable manuel, AutoClip.exe à la racine, .NET inclus. FFmpeg et ffprobe externes obligatoires pour les médias, ffplay pour écouter, Whisper facultatif. Aucune action automatique via le Hub.

## Cycle prévu

1. Préférer une application autonome par utilisateur. Tester un EXE portable x64 pour le Hub. Si des ressources annexes sont indispensables, proposer un ZIP ou un installateur séparé sur GitHub et attendre un format compatible. Ne pas supposer que le Hub installe un ZIP.
2. Prévoir --version, --help, --raptor-info (JSON sans secret), --check-health, --open-settings et --open-data-folder. Comparer version locale, manifeste et SemVer. Détecter une installation existante et éviter les raccourcis multiples. Documenter les codes de retour après implémentation.
3. Vérifier origine HTTPS autorisée, signature du catalogue, canal, taille, chemins et SHA-256 avant lancement ou mise à jour facultative. Aucune commande arbitraire. Coordonner le verrou d’instance, demander avant fermeture, sauvegarder, migrer et contrôler la santé. En cas d’échec, restaurer programme et données.
4. Isoler configuration, données, journaux expurgés, cache et sauvegardes dans %LOCALAPPDATA%\Raptor\raptor-autoclip\. Conserver les rushes en lecture seule et purger les extraits temporaires sur demande. Aucune voix ni image envoyée par défaut. Réparer uniquement les binaires authentifiés. À la désinstallation préserver les données, sauf confirmation explicite distincte.
5. Préparer dans assets/raptor une icône 512 × 512, SVG si disponible, bannière 1920 × 600, couverture 600 × 800 et captures réelles. En VM tester installation, lancement autonome, détection, mise à niveau, panne, restauration, réparation et retrait. Soumettre séparément la source à la revue du catalogue signé.

## Alpha locale 0.1.0-alpha.1

Le manifeste pilote la version MSBuild. --version, --raptor-info, --help et --check-health sont disponibles. Ce dernier contrôle la présence de ffmpeg et ffprobe dans le PATH. Succès 0, dépendance absente 1, argument inconnu 2. Lancement par scripts/Start.cmd après restauration. Les sous-dossiers data et cache contiennent respectivement les index JSON v1 avec copie .bak et les extraits temporaires. Pas de mise à jour, réparation ou désinstallation gérée. Conserver data lors du remplacement du code.

La version du ZIP, du tag et de la préversion provient de raptor.json. Vérifier SHA256SUMS.txt et la provenance GitHub avant extraction. Retrait, réparation et retour arrière manuels dans un dossier distinct. Conserver data. Les fichiers .resume du cache contiennent les mesures et la transcription partielle. Aucune migration du format d’index v1.

## 0.1.0-alpha.2 · revue requise

Deux paquets Windows x64. Le ZIP contient le script d’installation facultatif. L’EXE monofichier intègre .NET, les bibliothèques natives extraites par le runtime au lancement, le manifeste et les notices (--notices). --check-health lance les outils FFmpeg et ffprobe avec -version et teste YAMNet sur du silence si le fichier est présent. Lancement autonome possible sous le nom raptor-autoclip.exe.

Pour la revue du catalogue, utiliser l’EXE de la release, la taille et le SHA-256 publiés, le canal Alpha et la plateforme win-x64 du modèle Product. L’identifiant reste raptor-autoclip et le type du manifeste desktop. Le Hub épinglé ne reconnaît pas cette source dans ApprovedSource. Aucune inscription ni action gérée. Le champ launchable décrit le démarrage autonome.

## Alpha 3 · fiche pour revue

hub-review.json est une demande de revue non signée. Le champ product décrit le véritable EXE pour le contrat Product du Hub épinglé, avec URL GitHub, taille en octets, SHA-256, plateforme win-x64, type portable et canal Alpha. La fiche ne constitue pas un catalogue approuvé. Le test utilise directement Store.Valid et Product.Newer du Hub sur le paquet compilé. Product.Validate refuse toujours cette source. Aucun changement dans les dépôts Hub ou Catalog. Après approbation par leurs responsables, tester en VM le cycle complet et la conservation des données.

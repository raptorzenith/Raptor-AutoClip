# Raptor AutoClip — démarrage technique

1. Inspecter le dossier, Git et les éventuels changements avant écriture. Relever dotnet --info, les SDK disponibles et les licences. FFmpeg et ffprobe en processus isolés, whisper.cpp local, index JSON atomique. Voir [évaluation](DEPENDENCIES.md).
2. Importer un MP4, calculer une courbe d’énergie et aligner la transcription hors ligne sur les premières propositions. Séparer domaine, infrastructure, vues et tests. Créer une solution seulement au début du développement. Premier cas automatisé — Un pic à 2 s ne produit aucun temps négatif. Deux pics voisins donnent un seul candidat. Relire les deux exports avec un décalage audio inférieur à 80 ms.
3. Une fois la solution créée, restaurer les dépendances verrouillées puis exécuter dotnet build et dotnet test après chaque tranche. Isoler les fichiers temporaires et injecter les erreurs suivantes — Piste absente : permettre les repères manuels. Modèle manquant : conserver le signal audio et proposer de localiser le modèle.
4. Dans une copie du catalogue à la révision be00e36ad9a082272e4870dd1c1c536f52e78725 avec Node 22 et dépendances restaurées via npm ci --ignore-scripts, lancer `node scripts/validate.mjs ../Raptor-AutoClip/raptor.json` si les dossiers sont voisins. Ne pas exécuter de génération dans le Hub.
5. Consigner versions, commandes, preuves et prochaine action dans PROJECT_STATUS.md. Aucune commande de compilation n’est applicable à la seule documentation.

## Reproduire les tests

Depuis la racine, utiliser dotnet restore --locked-mode puis dotnet test -c Release. Sans variables, les tests multimédias retournent immédiatement. La CI sélectionne explicitement les tests sans outils externes.

Pour la recette complète, placer les outils externes sur PATH. Définir AUTOCLIP_MEDIA=1 et AUTOCLIP_HOUR=1. AUTOCLIP_MODEL pointe vers le modèle tiny et AUTOCLIP_SPEECH vers un MP4 synthétique de 36 secondes. Utiliser une voix française SAPI disant « Voici une belle surprise. Nous avons gagné la partie. » à partir de 28 s et AUTOCLIP_CHECK_FR=1 pour tester le texte exact. Le résultat peut varier selon la voix. Exécuter dotnet test -c Release --logger "console;verbosity=detailed". Aucun média de test suivi par Git.

Pour le catalogue cloné dans local/catalog, se placer dans ce dossier puis exécuter npm ci --ignore-scripts et node scripts/validate.mjs ../../raptor.json.

## Alpha 2

Définir AUTOCLIP_YAMNET avec le chemin absolu du modèle vérifié pour activer le test ONNX. Préparer local/Core.cs depuis https://raw.githubusercontent.com/raptorzenith/Raptor-Hub/23efc4cdfca9a04423eb7bd5266b1f5e0d26a3ac/Core.cs comme dans le workflow avant scripts/Package.ps1. Le projet isolé scripts/HubContract contrôle l’empreinte du code source, puis appelle Product.Validate sur le fichier et son URL. Un refus est attendu à cette révision. Ne pas modifier le valideur. Requalifier à chaque changement de contrat.

## Alpha 3

Ajouter local/Storage.cs depuis la même révision que Core.cs, comme dans le workflow. Les deux fichiers sont contrôlés par empreinte. Seul le projet de test du Hub dépend de Microsoft.Data.Sqlite 10.0.16. Utiliser dotnet restore --locked-mode puis scripts/Package.ps1. Voir [le protocole de validation](VALIDATION_ALPHA3.md) pour les variables du corpus. Les tests de corpus et de médias doivent être activés localement. Un retour immédiat sans variable ne constitue pas un essai sur enregistrement.

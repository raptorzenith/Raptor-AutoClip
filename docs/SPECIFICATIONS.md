# Raptor AutoClip — cahier des charges

## Besoin et périmètre

Créateurs et monteurs de directs. Extraire les temps forts d’un enregistrement autorisé et les décliner pour plusieurs écrans. La première version doit permettre de réaliser le parcours suivant sur des données choisies par l’utilisateur, sans dépendre de Raptor Hub.

**Parcours de référence** — Vidéo d’une heure → repérer un rire et sa phrase précédente → épingler une proposition → produire les deux cadrages.

**Première livraison utilisable** — Importer un MP4, calculer une courbe d’énergie et aligner la transcription hors ligne sur les premières propositions. La livraison comprend les écrans ci-dessous et les contrôles de recette, même si les premières itérations utilisent des données synthétiques. Lire aussi [le dossier AutoClip](AUTOCLIP.md) et [la matrice des connecteurs](CONNECTEURS.md).

## Écrans et actions attendues

- **Sources** — sonder les pistes et choisir la langue.
- **Analyse** — afficher progression, coût et signaux.
- **Sélection** — trier, écouter et ajuster les bornes.
- **Montage** — déplacer le cadre et relire le texte.
- **Exports** — choisir les formats et reprendre les échecs.

## Paramètres et persistance

Sensibilité 60/100, 12 s avant et 8 s après, langue automatique, profil économique, stockage local. Afficher les unités, valider avant enregistrement et proposer une réinitialisation limitée aux préférences. Toute modification en cours de tâche s’applique à la suivante sauf demande explicite. Séparer les données métier des caches. Sauvegarder la dernière configuration lisible avant migration.

## Fonctionnement et dépendances envisagées

Source → horloge média → extracteurs audio et texte → fusion des scores → plans de montage → rendu. Chaque étape doit exposer son état et accepter une annulation sans masquer les résultats déjà validés. Voir [architecture](ARCHITECTURE.md).

- Socle proposé — C# · .NET 10 LTS · Avalonia UI · MVVM · xUnit.
- Composants métier — FFmpeg et ffprobe en processus isolés, whisper.cpp local, index JSON atomique.
- Entrées, sorties et persistance — MP4, MKV, WAV interne mono 16 kHz, JSON de marqueurs, SRT, MP4 de sortie. Détecter un format invalide avant toute écriture définitive.
- Configuration cible — CPU x64 en premier, tester 8 Go et 16 Go, GPU facultatif. Vérifier les capacités au lancement du traitement.
- Budget à tester — Limiter la lecture à deux blocs de 30 s en mémoire et mesurer le facteur temps réel. Noter le matériel, les données d’essai, la médiane et le pire cas sur cinq exécutions.

## Incidents, données et confidentialité

Piste absente : permettre les repères manuels. Modèle manquant : conserver le signal audio et proposer de localiser le modèle. Afficher l’étape, la cause exploitable et les options de reprise. Après fermeture inattendue, vérifier les sorties partielles avant de les proposer. Conserver les rushes en lecture seule et purger les extraits temporaires sur demande. Aucune voix ni image envoyée par défaut. Aucun envoi de diagnostic par défaut.

## Intégration et validation

`raptor-autoclip` vise Windows x64. Le [contrat RAPTOR](RAPTOR_HUB.md) prévoit un exécutable autonome après recette et revue. La fiche de préparation ne permet aucune installation.

- [ ] Un pic à 2 s ne produit aucun temps négatif.
- [ ] Deux pics voisins donnent un seul candidat.
- [ ] Relire les deux exports avec un décalage audio inférieur à 80 ms.
- [ ] Réaliser le parcours complet au clavier en français et en anglais, vérifier la réouverture et l’annulation sans perte.
- [ ] Vérifier le budget sur une configuration documentée, avec et sans le Hub.

## Évolutions hors première version

Tampon OBS, activité du chat, suggestions de montage, exports par lots. Évaluer chaque extension séparément après la recette du parcours de référence.

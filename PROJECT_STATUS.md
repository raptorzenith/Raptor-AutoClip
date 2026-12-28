# Raptor AutoClip

État : Alpha Windows x64 portable 0.1.0-alpha.3
Priorité : 1
Difficulté : 5/5
Technologies : C# · .NET 10 LTS · Avalonia UI · MVVM partiel · xUnit
Progression : 17 tests réussis, recette partielle
Compatibilité : Manifeste de développement validé
Mise à jour : 2026-12-28

## Preuves

Windows x64, i5-12400F, 32 Go, SDK 10.0.401. Restauration verrouillée, audit NuGet transitif sans alerte signalée, compilation Release et ouverture de la fenêtre vérifiées. Dernière recette complète via `dotnet test --no-restore -c Release --logger "console;verbosity=detailed"` avec les variables de [développement](docs/DEVELOPMENT.md). 10/10 dont les quatre scénarios multimédias activés.

- MP4 synthétique 90 s, 320 × 180, 25 i/s. Trois groupes pour 2, 40, 42 et 89 s. Début à zéro, fin bornée, original inchangé par SHA-256. Cinq analyses RMS sans Whisper en parallèle des autres tests, médiane 0,183 s, pire 0,206 s, soit 0,0020 et 0,0023 fois la durée.
- Coupe 1 à 4 s, sorties 1920 × 1080 et 1080 × 1920. Flash et bip à 1 000 ms dans chaque flux décodé par FFmpeg, écart apparent nul à la résolution de 40 ms. Horloges de flux à vérifier avec un deuxième lecteur indépendant.
- 3 600 s synthétiques, 160 × 90 à 5 i/s, AAC mono. 3 600 mesures en 6,280 s sans transcription. Pic à 1 800 s, début proposé à 1 788 s. Premier générateur trop lent interrompu puis remplacé par un sinus retardé.
- Voix SAPI synthétique française sur 8 puis 36 s, Whisper tiny CPU. Les deux phrases apparaissent dans le contexte. Doublon à la jonction de 30 s reproduit et corrigé. Comparaison exacte des deux phrases réussie. Sans audio, ajout manuel, annulation, réouverture et export vérifiés. Refus des URL, collisions et source modifiée.

## Aperçus et publication

Dépôt public [raptorzenith/Raptor-AutoClip](https://github.com/raptorzenith/Raptor-AutoClip) vérifié sans authentification. Licence MIT. Recette Release complète relancée, 10/10. Les six images PNG en mémoire (début, milieu, 100 ms avant la fin, deux ratios) ont les dimensions attendues. Test de déplacement horizontal, annulation et refus après changement de source. Contrôle visuel interactif restant. Dernière analyse de 3 600 secondes en 6,821 s, sans Whisper.

## Alpha portable

Recette 11/11. L’analyse après annulation au premier bloc reprend les deux blocs suivants sur 90 s. Recherche de mentions de rire avec contexte testée sur texte synthétique, sans classification sonore. Heure synthétique RMS en 6,56 s. Le ZIP embarque .NET et les notices. Installation isolée des outils depuis les archives vérifiées, contrôle de santé et validation du schéma épinglé. Réexécuter scripts/Package.ps1 après restauration verrouillée. Le workflow publie les tags alpha conformes en préversion uniquement.

## Alpha 2

15/15 avec AUTOCLIP_YAMNET et les scénarios multimédias. Modèle vérifié sur silence, six séries d’impulsions vocalisées synthétiques et voix SAPI (score maximal 0,00056). Aucun rire suggéré sur ces témoins. Tests positifs par scores simulés, regroupement des pics, conservation du contexte, lecture d’index v1 et rejet d’un modèle altéré. Pas de corpus réel évalué. L’heure de test RMS sans modèles prend 6,73 s. Recette des deux formats et limites dans RAPTOR_HUB_STATUS.md.

## Alpha 3

17/17 sur la recette locale Release complète avec AUTOCLIP_ESC, AUTOCLIP_YAMNET, AUTOCLIP_HOUR, AUTOCLIP_MEDIA, AUTOCLIP_MODEL, AUTOCLIP_SPEECH et AUTOCLIP_CHECK_FR. [Résultats ESC-50 et limites](docs/VALIDATION_ALPHA3.md). La vidéo d’une heure avec un rire réel à 1 799 s donne une proposition, la phrase précédente, une épingle après réouverture et le rire dans les deux exports. Analyse en 20,15 s dans la suite complète, sur une piste essentiellement silencieuse. RMS seul sur la vidéo distincte en 8,12 s. Test flash et bip à 1 000 ms dans les deux sorties.

Nouvelle fiche de revue du Hub, contrôle de taille, empreinte et ordre des versions. Voir RAPTOR_HUB_STATUS.md. Aucune inscription au catalogue.

## Reprise

Valider sur des directs autorisés annotés avec conversations, musique de fond et bruit de jeu. Mesurer les faux positifs par heure, les doublons en continu et le temps de calcul sur 8 et 16 Go. Revoir la source du paquet avec le Hub avant installation gérée.

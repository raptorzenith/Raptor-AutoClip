# Détection des rires · 0.1.0-alpha.3

## Résultats sur des sons réels

Le test évalue la présence d’au moins une proposition de rire par extrait de cinq secondes, sans transcription. Un extrait est positif si ESC-50 le classe dans « laughing ». Le même modèle YAMNet et le même décodage mono 16 kHz servent aux deux variantes.

| Groupe d’évaluation | Nombre | Positifs alpha 2 | Positifs alpha 3 |
| --- | ---: | ---: | ---: |
| Rires | 21 | 9 | 13 |
| Pleurs de bébé | 24 | 8 | 0 |
| Applaudissements | 21 | 0 | 0 |
| Toux | 23 | 0 | 1 |
| Éternuements | 24 | 0 | 1 |

Sur les 113 extraits réservés, l’alpha 3 donne 13 vrais positifs, 8 faux négatifs, 2 faux positifs et 90 vrais négatifs. Précision 86,7 %, rappel 61,9 %, F1 72,2 %. La référence rejoue le calcul de l’alpha 2, maximum brut des six classes 13 à 18, seuil 60, avec 52,9 % de précision et 42,9 % de rappel. Aucun doublon après regroupement sur ces extraits courts, dont la durée limite fortement le risque de doublon.

Ces résultats ne mesurent ni la fréquence des faux positifs par heure de direct ni la précision temporelle. Le panel contient quatre catégories négatives et peu de voix parlées. Une catégorie principale ne décrit pas forcément tous les sons d’un extrait. La séparation des groupes concerne le réglage AutoClip, sans garantie sur les données d’entraînement initiales de YAMNet.

## Méthode

Évaluation locale, sans redistribution sonore, d’après Karol J. Piczak, [ESC-50](https://github.com/karolpiczak/ESC-50/tree/33c8ce9eb2cf0b1c2f8bcf322eb349b6be34dbb6), [licence et attributions Freesound](https://github.com/karolpiczak/ESC-50/blob/33c8ce9eb2cf0b1c2f8bcf322eb349b6be34dbb6/LICENSE). Le corpus est sous CC BY-NC 3.0. Les extraits retenus proviennent de sons marqués CC0 ou CC BY dans cette liste. Le dépôt ne contient que le protocole et les mesures agrégées.

Les groupes 1 et 2 servent au réglage (13 rires, 54 témoins). Les groupes 3 à 5 sont réservés au test. Les prises d’une même source sont affectées au même groupe. La grille de 10 à 90 par pas de 5 maximise le F1 de réglage à 10 (13 vrais positifs et 2 faux positifs). Le filtre écarte les fenêtres dominées par les classes 19 à 22, 42, 44, 58 ou 62 ainsi que celles ayant un score de pleurs de 0,25 ou plus dans les quatre pas voisins de chaque côté (±1,92 s dans le bloc). Les scores sont arrondis sur 100. Le seuil RMS reste à 60.

Pour reproduire, préparer localement les fichiers autorisés de cette révision. Filtrer meta/esc50.csv sur laughing, coughing, sneezing, clapping et crying_baby, puis retenir les identifiants dont la ligne dans LICENSE se termine par [CC0] ou [CC-BY]. Conserver les colonnes d’origine dans cases.csv, sans changer l’ordre. Placer les 180 WAV à côté. Définir AUTOCLIP_ESC sur ce dossier et AUTOCLIP_YAMNET sur le modèle vérifié. Exécuter `dotnet test -c Release --filter Esc50 --logger "console;verbosity=detailed"` avec AUTOCLIP_SPLIT égal à calibration puis evaluation. Ces tests sont locaux et ne téléchargent rien.

## Parcours long

Avec la voix SAPI de la [recette](DEVELOPMENT.md) et les variables correspondantes, lancer `dotnet test -c Release --filter HourWithRealLaugh`. Sur une vidéo synthétique MP4 de 3 600 s à 5 i/s, le rire [laughs2.wav de sagetyrtle](https://freesound.org/people/sagetyrtle/sounds/36164/) (CC0, extrait 1-36164-B-26 du groupe de réglage) commence à 1 799 s. Les cinq secondes franchissent une jointure. Une seule proposition contient la phrase précédente. Le test épingle deux fois, rouvre l’index, vérifie une seule épingle, exporte les deux cadrages et redétecte le rire dans chacun.

La piste de test est essentiellement silencieuse. Les blocs de silence numérique intégral évitent Whisper. Les temps ne prédisent donc pas ceux d’un direct parlé en continu.

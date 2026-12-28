# AutoClip — conception détaillée et recette

Complément au [cahier des charges](SPECIFICATIONS.md). Priorité au créateur qui veut retrouver quelques secondes dans plusieurs heures de rushes sans publier le direct. L’analyse peut s’exécuter sans compte après installation locale des composants. Les [connecteurs](CONNECTEURS.md) sont indépendants du moteur.

## 1. Premier parcours livrable

1. Choisir un fichier, confirmer les droits, inspecter durée, rotation, cadence variable, pistes, espace disponible et décodeurs. Proposer le choix de la piste et un échantillon de 30 secondes. Ne pas importer d’URL comme chemin.
2. Afficher coût estimé sur l’échantillon, langue, modèle, taille et dossier. Lancer l’analyse CPU, suspendre, reprendre au dernier bloc validé. Préserver le fichier source. Si une piste change, invalider seulement les calculs qui en dépendent.
3. Afficher les extraits par score ou chronologie avec les mots associés et les preuves du score. Les cartes indiquent bornes, forme d’onde, raison, durée et état. Lire le contexte avant de déplacer les poignées, accepter, ignorer ou ajouter aux favoris.
4. Générer automatiquement une sélection de plans et leurs aperçus locaux, sans réencoder le rush entier. Autoriser la génération automatique des fichiers finaux dans un répertoire choisi avec plafond de nombre et d’espace. Un plan validé reste modifiable.
5. Afficher côte à côte 16:9 et 9:16. Régler la zone utile avec guides de sécurité, choisir recadrage ou bandes. Vérifier une image du début, du milieu et de la fin puis exporter les deux MP4. Aucune publication dans cette version.

## 2. Horloge et traitement

Conserver la base de temps de la piste et ses PTS. Convertir en microsecondes entières relatives à la première présentation, jamais via le seul nombre d’images. Pour chaque bloc audio mono 16 kHz de 30 s, ajouter 2 s de recouvrement, dédupliquer les mots à la jointure par temps et texte normalisé. Distinguer décalage d’origine et silence réel. Garder la piste originale pour le rendu. Ne stocker que les mesures par seconde et les segments de texte nécessaires.

Index local par empreinte de source, piste, version de modèle, langue et paramètres. Un changement de sensibilité relance la sélection sans nouvelle transcription. États en attente → analyse → candidats → aperçu → rendu → contrôlé. Sauvegarder chaque transition dans un journal atomique. Un rendu interrompu reste temporaire. Vérifier la stabilité du fichier source à la reprise. Appeler les outils par arguments structurés, sans shell, protocoles réseau interdits. Limiter mémoire, durée et sorties de diagnostic.

## 3. Score initial explicable à calibrer

Fenêtre de 1 s. Calculer le niveau RMS en dB, le comparer à la médiane des 30 dernières secondes et borner la hausse entre 0 et 12 dB avant division par 12. Prévoir un plancher de silence et un échauffement sur les premières secondes. Chaque autre signal devient une valeur de 0 à 1. Les poids proposés ne sont pas des résultats mesurés.

| Signal | Poids | Mesure |
|---|---:|---|
| Hausse audio | 30 | Variation normalisée et contrôle de saturation |
| Parole | 20 | Mots-clés choisis, négations et confiance, détection locale |
| Réaction ou rire | 15 | Classifieur sonore facultatif, sans identification biométrique |
| Activité du chat | 20 | Excès de messages par rapport au rythme du salon, filtrage des répétitions |
| Événement de jeu | 15 | Événement documenté, fourni ou autorisé par le jeu |

Score = arrondi de 100 × somme des contributions divisée par la somme des poids disponibles. Sans capteur disponible, désactiver la suggestion automatique. Un signal disponible mais silencieux vaut zéro. Ainsi audio 0,8 et parole 0,6 seuls donnent 72. Montrer les capteurs absents. Seuil initial 60, abaissable pour augmenter le rappel. Un marqueur manuel est conservé indépendamment du seuil et ne modifie pas les poids. Ne pas assimiler un pic à une émotion certaine.

Sélectionner les maxima locaux, conserver par défaut 12 s avant et 8 s après, ajuster à la pause la plus proche dans une marge de 2 s et borner au média. Si deux intervalles ont une intersection supérieure à 60 % de leur union, garder le meilleur score et rattacher les raisons du second. Ne jamais effacer les repères manuels. Les clips ignorés restent récupérables. Départager les égalités par date de début puis identifiant. Tester musique continue, silence, cri isolé, absence de parole, scènes adjacentes et répétitions de chat.

## 4. Direct et budget de ressources

En phase suivante, utiliser d’abord le tampon OBS existant avec accord. Pour le tampon interne ultérieur, segments de 2 s indexés par horloge monotone. Réserver les segments antérieurs au déclenchement, attendre le contexte après événement, puis libérer après sauvegarde. Horizon minimal = précontexte + retard maximal estimé + marge de deux segments. À 12 Mbit/s, 120 s représentent environ 180 Mo hors marge. Si le quota ne suffit plus, préserver les clips épinglés et proposer une réduction. En fin de live, signaler un contexte incomplet.

Caler les événements distants sur des repères communs, appliquer un décalage configurable et afficher l’incertitude. Exclure les événements trop tardifs du direct et permettre une nouvelle analyse hors ligne. Contrôler le retard de la file et le taux d’images perdues dans OBS. Ne jamais changer les réglages de diffusion.

| Profil | Calcul proposé | Réaction à la surcharge |
|---|---|---|
| Économique | CPU limité, énergie et mots-clés, transcription différée si besoin | Suspendre les aperçus et les rendus |
| Équilibré | Petit modèle, un travailleur, aperçus basse résolution | Réduire la fréquence visuelle |
| Performance | GPU après test de disponibilité, lots courts | Revenir au CPU si mémoire insuffisante |
| Qualité maximale | Modèle plus grand, deuxième passe et suivi du cadrage | Réserver au traitement différé par défaut |

Mesurer cinq minutes sans analyse puis cinq avec sur la même scène. Relever CPU, RAM, VRAM, débit disque, retard du chat et images manquées. Cible initiale de surcoût inférieure à un point de pertes supplémentaires. Si dépassée, descendre d’un profil avec notification puis différer la transcription. Ne pas promettre 4K60 avant essai. Évaluer OpenCV pour le suivi, ONNX pour les événements sonores et Ollama pour les titres uniquement après mesure du coût et revue des licences. Python réservé aux expériences reproductibles, pas requis pour le premier binaire.

## 5. Bibliothèque, montage et livraison

Bibliothèque locale avec favoris, historique de révisions, recherche par mots, source, date et score. Un plan référence source, bornes, ratio, transformations et sous-titres. Retirer un plan ne supprime pas sa vidéo. Offrir une purge distincte de l’index, des transcriptions et des proxys. Les exports sont indépendants du cache.

Après le MVP, ajouter carré 1:1, modèles de montage, recadrage intelligent avec correction par images clés, zoom dynamique, logo et transitions. Détection de webcam uniquement après consentement par source, aperçu de la zone, position personnalisable et retour au cadrage fixe en cas de perte. Aucun profil de visage. La suppression des silences est optionnelle, conserve les pauses marquées et remappe sous-titres et repères. Proposer sous-titres automatiques éditables, traduction en piste séparée, titres, descriptions et hashtags à valider humainement.

File de lots avec reprise élément par élément, annulation et refus des collisions. D’abord MP4 720p et 1080p en 16:9 et 9:16. Ensuite WebM, 1440p, 4K, dimensions personnalisées, 30 et 60 FPS selon capacités. Vérifier conteneur, codec, durée, rotation, cadence et synchronisation après encodage. Afficher les limites réelles de la destination avant rendu.

TikTok, Shorts et Instagram Reels utilisent des profils verticaux. YouTube accepte un profil horizontal. Twitch exige une opération native si disponible. Discord reçoit un fichier seulement sur choix explicite et dans les limites du canal. Pour chaque envoi montrer fichier, destination, compte, visibilité, légende et autorisations. Confirmation distincte obligatoire. Après perte réseau contrôler le reçu avant toute nouvelle tentative. Un export n’autorise jamais une diffusion.

## 6. Protocole d’acceptation

- Créer une vidéo synthétique de 90 s avec compteurs visuels, impulsions à 2, 40, 42 et 89 s, et une phrase autorisée à la jointure. Avec les signaux simulés et les intervalles par défaut, obtenir trois groupes sans dépassement. Vérifier le score 72 et son détail.
- Vérifier les sources sans audio, audio seul non pris en charge comme vidéo, piste désynchronisée, cadence variable, entrée tournée et interruption en cours de rendu. L’empreinte de l’original reste identique.
- Lire les deux sorties sur un second lecteur. Contrôler 1920 × 1080 et 1080 × 1920, erreur de coupe inférieure ou égale à une image et décalage son/image inférieur à 80 ms. Vérifier le retour après espace disque insuffisant.
- Sur un corpus autorisé annoté par le créateur, mesurer précision des dix premiers, rappel des moments signalés et taux de doublons. Séparer calibration et évaluation. Documenter les scores par type de direct avant d’annoncer un niveau de qualité.
- Sans réseau et avec modèle déjà présent, le parcours local doit fonctionner. Tester le refus de webcam et de publication, le retrait de permissions et l’absence de secrets dans les journaux.

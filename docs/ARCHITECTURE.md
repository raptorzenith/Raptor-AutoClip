# Raptor AutoClip — conception proposée

1. Source
2. horloge média
3. extracteurs audio et texte
4. fusion des scores
5. plans de montage
6. rendu

## Frontières

Le domaine représente les états et les décisions. L’orchestrateur valide les transitions et reçoit un CancellationToken. Les adaptateurs isolent FFmpeg et ffprobe en processus isolés, whisper.cpp local, index JSON atomique. Les vues MVVM observent une progression bornée et un résultat typé. Aucun appel système depuis la vue.

**Contrat de données** — MP4, MKV, WAV interne mono 16 kHz, JSON de marqueurs, SRT, MP4 de sortie. Inscrire une version de format dans les documents internes. Écrire dans un temporaire adjacent, vérifier, puis renommer sans collision. Préserver la version précédente si le basculement échoue.

**Risque principal** — Piste absente : permettre les repères manuels. Modèle manquant : conserver le signal audio et proposer de localiser le modèle. Injecter une horloge et des entrées contrôlables. Mesure à intégrer aux essais — Limiter la lecture à deux blocs de 30 s en mémoire et mesurer le facteur temps réel.

**Décision à confirmer** — valider sur CPU x64 en premier, tester 8 Go et 16 Go, GPU facultatif avant de verrouiller les dépendances. Conserver les rushes en lecture seule et purger les extraits temporaires sur demande. Aucune voix ni image envoyée par défaut.

# Raptor AutoClip — choix à valider

Revue documentaire du 28 décembre 2026. Aucune dépendance installée par cette préparation. Les publications et dépôts amont permettent de présélectionner ces composants. Le code AutoClip est sous licence MIT.

- [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy) et [runtime](https://github.com/dotnet/runtime) sous MIT pour le cœur. Utiliser un correctif maintenu et vérifier les notices Windows.
- [Avalonia](https://github.com/AvaloniaUI/Avalonia) cœur MIT, [paquet](https://www.nuget.org/packages/Avalonia) publié. Exclure les extensions commerciales tant que leurs conditions ne sont pas validées.
- [xUnit v3](https://www.nuget.org/packages/xunit.v3) pour les tests uniquement, [Apache 2.0](https://github.com/xunit/xunit/blob/main/LICENSE).
- [FFmpeg](https://ffmpeg.org/download.html) et ffprobe en processus séparés. Inspecter la [configuration de licence](https://www.ffmpeg.org/legal.html) du binaire exact, LGPL de base, composants GPL possibles. Écarter les builds non redistribuables. Consigner buildconf, provenance et notices avant inclusion.
- [whisper.cpp](https://github.com/ggml-org/whisper.cpp) MIT pour la transcription hors ligne. [ONNX Runtime](https://github.com/microsoft/onnxruntime/blob/main/LICENSE) MIT à comparer sur CPU et GPU. Vérifier séparément les poids, modèles, pilotes et accélérateurs. Mesurer la mémoire et le retard avant sélection.


Décision spécifique — FFmpeg et ffprobe en processus isolés, whisper.cpp local, index JSON atomique. Les API système restent fournies par Windows. Pour chaque ajout, relever version stable, dernière maintenance, avis de sécurité, droits de redistribution et compatibilité x64. Geler les versions et les empreintes des modèles, contrôler les dépendances transitives et tester la restauration en environnement propre. Ne pas embarquer de police sans sa licence.

## Essai du 28 décembre 2026

SDK 10.0.401 x64, Avalonia Desktop, Fluent et Fonts.Inter 11.3.24, xUnit 2.9.3 (version en cache), adaptateur 3.1.5 et Test SDK 18.0.1. Voir les deux packages.lock.json. Audit NuGet direct et transitif sans alerte signalée.

Outils externes uniquement, non redistribués. [Gyan Essentials](https://www.gyan.dev/ffmpeg/builds/) 9.1 GPL avec version3, SHA-256 du ZIP b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd conforme au fichier du fournisseur. [whisper.cpp b5907](https://github.com/ggml-org/whisper.cpp/releases/tag/b5907) x64, empreinte du ZIP vérifiée avec les métadonnées GitHub. [ggml-tiny.bin](https://huggingface.co/ggerganov/whisper.cpp) multilingue, empreinte observée be07e048e1e599ad46341c8d2a135645097a538221678b7acdd1b1919c6e1b21. Vérifier droits des poids, notices des composants natifs et de la police avant distribution.

Le script facultatif vérifie les archives avant extraction. FFmpeg provient de la release GyanD/codexffmpeg 9.1 sur GitHub, même empreinte que ci-dessus. SHA-256 de whisper-bin-x64.zip b5907 (w.zip) — ecca07b277d943e9b9f4712856a144b857271a6b333104e511e1988e80db582b. Les outils et poids externes ne figurent pas dans le ZIP AutoClip. Les notices des bibliothèques embarquées sont regroupées dans notices.

## Alpha 2

Microsoft.ML.OnnxRuntime et Managed 1.32.0, System.Numerics.Tensors 9.0.0, licences MIT et notices incluses. Audit NuGet transitif sans alerte signalée. ORT_DISABLE_TELEMETRY=1 avant initialisation, puis désactivation des événements via l’API. Modèle facultatif [YAMNet ONNX](https://huggingface.co/zeropointnine/yamnet-onnx/tree/ac2ca3bd45d12ec1f19f1144205ea529b4e9dedf), conversion tierce déclarée Apache-2.0, non redistribuée. SHA-256 1510041DCE24A2E9E84EC546807AC408AE496DA6D1ED41BC3CCBA649623F8E19. Le script télécharge uniquement sur demande. Le moteur vérifie aussi le contenu avant chargement.

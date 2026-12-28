# Raptor AutoClip — intégration prévue

2026-12-28 · raptor-autoclip · [Schéma 1.0 épinglé](https://github.com/raptorzenith/Raptor-Catalog/blob/be00e36ad9a082272e4870dd1c1c536f52e78725/schemas/raptor.schema.json) · [Contrat du Hub](https://github.com/raptorzenith/Raptor-Hub/blob/23efc4cdfca9a04423eb7bd5266b1f5e0d26a3ac/docs/RAPTOR_HUB.md)

Préparation du manifeste de développement. Contrôle structurel via le validateur du catalogue, voir [procédure](docs/DEVELOPMENT.md). Aucune interaction réelle avec le Hub. Toutes les capacités sont désactivées. Restent à tester la compilation, les ressources, les arguments, le paquet autonome, la mise à jour, les données et le cycle complet en VM avec le Hub. Limite à lever — CPU x64 en premier, tester 8 Go et 16 Go, GPU facultatif.

## Contrôle local du 28 décembre 2026

0.1.0-alpha.1, validation réussie via Node 22.23.2 et le validateur officiel épinglé. Révisions distantes des deux projets identiques aux références. Guides INTEGRATION absents de cette révision, profil de découverte provisoire. Fenêtre autonome, --version et --check-health vérifiés. Aucun paquet ni test réel dans le Hub. Voir PROJECT_STATUS.md pour la recette locale.

## Préversion 0.1.0-alpha.1 · 2026-12-28

Manifeste 1.0 validé, ZIP Windows x64 portable à extraire manuellement. Mode hors ligne après préparation des dépendances. Version et manifeste lus depuis le ZIP extrait. Installation, lancement, mises à jour et retrait par le Hub désactivés. Ni signature ni inscription au catalogue. Tests VM et revue toujours requis.

## 0.1.0-alpha.2 · 2026-12-28 · compatibilité partielle

Schéma 1.0 validé. EXE portable et ZIP. Identifiant, version et notices lus dans une copie renommée raptor-autoclip.exe. Test isolé avec le fichier Core.cs officiel épinglé, refus de la source attendu et observé. En attente de revue de la source, du catalogue signé et d’une recette avec le Hub en VM. Aucune modification du Hub, du catalogue ou de la découverte.

## 0.1.0-alpha.3 · 2026-12-28 · compatibilité partielle

Schéma 1.0 et références distantes inchangés. Nouvelle fiche hub-review.json et contrôles sur Core.cs et Storage.cs épinglés pour la comparaison de version et l’intégrité du paquet. Installations gérées bloquées par la liste de sources du Hub, sans changement de la politique. La revue et le test réel depuis le catalogue signé restent à effectuer.

# Journal des versions : API RECLAMATION

Numéro de version (SemVer `MAJEUR.MINEUR.CORRECTIF`) : `Directory.Build.props`, propriété `Version` (seul endroit à modifier).
Il est écrit dans le journal au démarrage, renvoyé par `pvgVersion` (route publique) et affiché dans le logiciel (pied de page et page de connexion).

## Comment faire évoluer le numéro

| Livraison | Chiffre qui change | Exemple |
|---|---|---|
| Correction de bug, petit ajustement | le dernier | 3.0.0 → 3.0.1 |
| Nouvelle fonction compatible | celui du milieu (le dernier repart à 0) | 3.0.1 → 3.1.0 |
| Livraison qui impose une action (script SQL obligatoire, reconfiguration) | le premier | 3.1.0 → 4.0.0 |

À chaque livraison : changer le numéro, ajouter une entrée ci-dessous (ce qui change + scripts SQL à jouer), commiter, puis poser le tag git `vX.Y.Z`.
Front (`PROJETREQUETE`) et API ont chacun leur numéro : une livraison qui ne touche que l'un ne change que le sien.

## 3.0.0 : 04/12/2026 (version de départ)

Base du versionnage : tout ce qui existe à cette date.

- Circuit de traitement des réclamations (rôles, étapes, transitions, journal, commentaires, périmètre par agence, combo agence de l'administrateur réseau).
- Consignes confidentielles (paramètre `CONSV`).
- Rapport de l'exécutant sans fichier (`pvgCircuitRapport`).
- Notifications e-mail paramétrables, relances automatiques, envois en arrière-plan.
- Sessions API et contrôle des droits côté serveur.
- Scripts SQL de la base 3.0.0 : voir le dossier `SQL/` (dernières recettes : `RECETTE-04_login_modification_operateur.sql`, `RECETTE-05_consignes_confidentielles.sql`).

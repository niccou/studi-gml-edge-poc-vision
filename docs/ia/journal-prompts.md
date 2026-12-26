# Journal des prompts

Journal de l'usage de l'IA (intelligence artificielle) sur ce dépôt, tenu en application du
principe X de la constitution. Une entrée par échange significatif.

## 2026-12-26 — Rédaction de la constitution

- **Tâche** : créer la constitution du projet (`.specify/memory/constitution.md`).
- **Outil et version** : Claude Code 2.1.358, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-constitution` (Spec Kit 1.5.2.dev0).
- **Demande** : transformer en constitution les 11 principes non négociables et les règles
  de gouvernance rédigés par Nicolas (auteur humain, visionneuse sans règle métier, dépôt du
  POC (preuve de concept) intouché, aucune trace GPS (*Global Positioning System*)
  personnelle, zéro plantage, tests d'abord, démonstration au clavier, simplicité, une PR
  (*pull request*, demande de fusion) par lot, traçabilité de l'IA, budget d'une
  demi-journée).
- **Résultat** : constitution 1.0.0 avec 11 principes, une section « Contraintes
  techniques », une section « Flux de travail et contrôle qualité » et la gouvernance.
  Les options conseillées V1 (sous-module Git), V2 (HTML + JavaScript simple, Leaflet copié)
  et V3 (tuiles OpenStreetMap en ligne) sont écrites « à confirmer par Nicolas », sans être
  transformées en règles fermes.
- **Décision de Nicolas** : texte accepté ; rapport de synchronisation retiré avant le
  commit ; commit `4d5c22b` sur la branche `docs/constitution`. V1, V2 et V3 restent à
  confirmer.

## 2026-12-26 — Amendement de la constitution (2.0.0) et rangement des données

- **Tâche** : amender la constitution (`.specify/memory/constitution.md`), ignorer
  `data-perso/` dans Git et ranger les données fournies.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-constitution`.
- **Demande** : remplacer le principe III (moteur `GmlEdge.Core` copié et figé dans
  `engine/` depuis le tag `v1.0-remise`, contrôle SHA-256 (*Secure Hash Algorithm*) par la
  CI (intégration continue)) ; lister les données commitées (`data/lyon/`, `data/lille/`) ;
  ajouter un principe de charte graphique GML « Forêt » pour la page et un thème nuit pour le
  HUD (affichage tête haute, *Head-Up Display*) ; ajouter `data-perso/` au `.gitignore` ;
  déplacer les fichiers Lyon et Lille dans leurs sous-dossiers.
- **Résultat** : constitution 2.0.0 (MAJEUR : principe III redéfini ; principes II et IV
  précisés ; principe XII ajouté ; contrôle de la somme de contrôle de `engine/` ajouté au
  flux de travail). `.gitignore` .NET créé par Nicolas, ligne `data-perso/` ajoutée.
  Données déplacées dans `data/lyon/` et `data/lille/`.
- **Décision de Nicolas** : amendement et rangement demandés par Nicolas ; rapport de
  synchronisation retiré avant le commit ; commit et push demandés sur la branche
  `001-visionneuse-replay`.

## 2026-12-26 — Spec de la visionneuse réécrite, version du moteur et CI

- **Tâche** : réécrire de zéro la spec `specs/001-visionneuse-replay/spec.md`, écrire
  `engine/VERSION.md` et ajouter la CI (intégration continue).
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-specify`.
- **Demande** : spec de la visionneuse (exporteur + page de rejeu) ; lever 3 questions
  (mouvement du marqueur, texte d'approche, rendu du niveau d'alerte) ; remettre les mentions fixes
  du HUD et les couleurs (charte Forêt, thème nuit) ; fiche de version du moteur ; contrôles CI de
  la somme de contrôle de `engine/` et de `data-perso/` ; `.gitattributes` pour figer les fins de
  ligne de `engine/`.
- **Résultat** : spec sans marqueur ouvert (FR-009, FR-010, FR-010b, FR-010c, FR-016, FR-016b,
  SC-008) ; `engine/VERSION.md` (tag `v1.0-remise`, commit `a726591b…`, somme SHA-256 du dossier) ;
  copie vérifiée identique au tag ; `scripts/engine-checksum.sh` et `.github/workflows/ci.yml`
  (2 contrôles), testés en réussite et en échec.
- **Décision de Nicolas** : réponses Q1 A, Q2 A, Q3 A ; les deux cas limites ajoutés par l'agent
  sont acceptés ; commit en 2 lots et push demandés, sans fusion.

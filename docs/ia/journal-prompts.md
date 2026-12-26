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

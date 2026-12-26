# Version du moteur copié

Le dossier `engine/GmlEdge.Core` est une copie figée du moteur du POC (preuve de concept,
*Proof Of Concept*). Il n'est JAMAIS modifié dans ce dépôt (constitution, principe III) : un besoin
de changement est noté dans `docs/decisions-en-attente.md`, fait dans le dépôt du POC, puis recopié
avec ce fichier mis à jour.

- **Dépôt source** : https://github.com/niccou/studi-gml-edge-poc
- **Dossier source** : `src/GmlEdge.Core`
- **Tag** : `v1.0-remise`
- **SHA du commit** : `a726591b0908a7ac5ac5df2422807f796de58ab7`
- **Release** : https://github.com/niccou/studi-gml-edge-poc/releases/tag/v1.0-remise
- **SHA-256 du dossier** : `93bfeb769e86318d3781b3a331858d3cc14f817ee801fe9238b19df3b96243d8`

## Somme de contrôle

La somme SHA-256 (*Secure Hash Algorithm*) est calculée par `scripts/engine-checksum.sh` :
`sha256sum` de chaque fichier de `engine/GmlEdge.Core` (chemins relatifs triés, `bin/` et
`obj/` exclus), puis `sha256` de cette liste. La CI (intégration continue) lance
`scripts/engine-checksum.sh --check` et échoue si la somme ne correspond plus.

Copie vérifiée le 2026-12-26 : identique, fichier par fichier, à `src/GmlEdge.Core` au tag
`v1.0-remise` (même somme de contrôle).

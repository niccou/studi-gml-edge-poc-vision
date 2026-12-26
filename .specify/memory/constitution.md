# Constitution de la visionneuse carte + HUD de GreenMove Logistics

Visionneuse carte et HUD (affichage tête haute, *Head-Up Display*) servant de support
à la vidéo d'examen Studi, bloc 2. Elle rejoue les décisions du moteur du POC
(preuve de concept, *Proof Of Concept*) GreenMove Logistics.
Auteur et seul décideur : Nicolas Cousin. Les agents d'IA (intelligence artificielle)
sont des assistants.

## Core Principles

### I. Auteur humain

- Nicolas tranche toute décision d'architecture, de format ou d'affichage.
- Un agent qui rencontre un choix non tranché DOIT décrire 2 ou 3 options
  (coût, risque, effet sur la vidéo) dans `docs/decisions-en-attente.md`, puis
  s'arrêter sur ce point.
- Un agent NE DOIT JAMAIS coder une option « au cas où » avant la décision.

*Raison* : le travail est évalué comme celui de Nicolas ; chaque choix doit être le sien
et pouvoir être défendu par lui.

### II. La visionneuse affiche, elle ne décide jamais

- Toute décision (dedans ou dehors de la zone, distance au bord, niveau d'alerte,
  freinage) DOIT provenir de `GmlEdge.Core`, le moteur C# du POC.
- Aucune règle métier NE DOIT être recodée dans la page ni dans l'exporteur :
  l'exporteur appelle le moteur et sérialise ses résultats, la page les affiche.

*Raison* : une seule source de vérité ; la vidéo montre le comportement réel du moteur,
pas une imitation.

### III. Le dépôt du POC n'est pas modifié

- Le dépôt `studi-gml-edge-poc` NE DOIT recevoir aucune modification depuis ce projet.
- Option conseillée V1, à confirmer par Nicolas : inclure le POC en sous-module Git et le
  référencer comme projet .NET.

*Raison* : le POC est un livrable figé ; la visionneuse le consomme sans l'altérer.

### IV. Aucune trace GPS personnelle dans le dépôt

- Aucune trace GPS (*Global Positioning System*) personnelle NE DOIT être versionnée.
- `data-perso/` DOIT être ignoré par Git.
- La CI (intégration continue) DOIT échouer si un fichier sous `data-perso/` est suivi.

*Raison* : ce dépôt deviendra public ; une trace personnelle révèle des lieux de vie.

### V. Zéro plantage

- Un fichier absent ou invalide DOIT produire un message clair, côté exporteur comme
  côté page.
- Écran blanc et exception non gérée sont interdits.
- Chaque cas d'erreur DOIT être couvert par un test.

*Raison* : un plantage pendant l'enregistrement ruine la vidéo et la démonstration.

### VI. Tests d'abord pour l'exporteur

- Chaque comportement de l'exporteur DOIT avoir un test automatisé, écrit avant le code.
- Les données Lyon de l'énoncé DOIVENT servir de test de référence : point 3 en approche
  à environ 450 m du bord, point 4 dans la zone.

*Raison* : le jeu Lyon est le scénario que le jury connaît ; il doit rester exact.

### VII. Démontrable au clavier, sans clic

- La démonstration DOIT se piloter entièrement au clavier : Espace, 1, 2, 3 et R.
- Le coin bas droit de l'écran DOIT rester vide (emplacement de la webcam).
- Une commande unique DOIT générer `replay.json` (format JSON, *JavaScript Object
  Notation*) et ouvrir la page.
- Le README DOIT permettre de tout lancer sur une machine propre.

*Raison* : l'enregistrement se fait d'une traite, sans manipulation à la souris visible.

### VIII. Simplicité

- La solution la plus simple qui satisfait la spec est retenue.
- Option conseillée V2, à confirmer par Nicolas : page HTML + JavaScript simple, Leaflet
  copié dans le dépôt, sans CDN (réseau de diffusion de contenu, *Content Delivery
  Network*) ni framework.
- Option conseillée V3, à confirmer par Nicolas : tuiles OpenStreetMap en ligne,
  attribution visible, aucun téléchargement en masse de tuiles.
- Toute nouvelle dépendance DOIT être justifiée dans la PR qui l'introduit.

*Raison* : budget court et démonstration qui doit fonctionner du premier coup.

### IX. Une pull request par lot cohérent

- Chaque lot cohérent passe par une PR (*pull request*, demande de fusion).
- Aucun push direct sur `main`. Seul Nicolas fusionne.
- Chaque PR DOIT contenir les rubriques : Quoi, Pourquoi, Comment vérifier
  (commandes exactes), À comprendre (3 à 5 points).

*Raison* : Nicolas relit et comprend chaque changement avant de le défendre.

### X. Traçabilité de l'IA

- `docs/ia/journal-prompts.md` DOIT être mis à jour à chaque échange significatif :
  date, tâche, outil et version, demande, résultat, décision de Nicolas.
- Aucun agent NE DOIT rédiger de texte destiné à la copie d'examen.

*Raison* : l'usage de l'IA doit être transparent et vérifiable ; la copie reste
l'œuvre de Nicolas.

### XI. Budget : une demi-journée

- Le projet tient en une demi-journée de travail.
- Toute fonctionnalité absente de la spec DOIT être refusée.

*Raison* : la visionneuse est un support de vidéo, pas un produit.

## Contraintes techniques

- Versions LTS (support à long terme, *Long-Term Support*) uniquement : .NET 10.
- Aucun secret (clé, jeton, mot de passe) dans le dépôt.
- Langue : code et messages de commit en anglais ; documentation, PR et journal en
  français.
- Tout sigle est écrit en toutes lettres à sa première apparition dans chaque document.

## Flux de travail et contrôle qualité

- Une branche par lot, puis une PR conforme au principe IX ; fusion par Nicolas seul.
- La CI exécute les tests de l'exporteur, dont le test de référence Lyon (principe VI) et
  les cas d'erreur (principe V), et vérifie l'absence de fichier suivi sous `data-perso/`
  (principe IV).
- Un choix non tranché bloque le point concerné jusqu'à la décision de Nicolas
  (principe I) ; le reste du lot peut avancer.
- Le journal des prompts est mis à jour dans la même PR que le travail qu'il décrit
  (principe X).

## Governance

- Cette constitution prime sur la spec, le plan et les tâches. En cas de conflit,
  la constitution l'emporte et le document en conflit est corrigé.
- Seul Nicolas peut modifier cette constitution. Toute modification passe par une PR
  qui indique le changement, sa raison et le nouveau numéro de version.
- Versionnement sémantique : MAJEUR pour la suppression ou la redéfinition d'un principe ;
  MINEUR pour un principe ou une section ajoutée, ou une règle nettement étendue ;
  CORRECTIF pour une clarification de formulation sans effet sur les règles.
- Contrôle de conformité : `/speckit-analyze` et la relecture de chaque PR vérifient le
  respect de chaque principe ; un écart non justifié bloque la fusion.

**Version**: 1.0.0 | **Ratified**: 2026-12-26 | **Last Amended**: 2026-12-26

# Specification Quality Checklist: Visionneuse de trajet carte + HUD

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2026-12-26
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details)
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified
- [x] Scope is clearly bounded
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Notes

- Spec réécrite de zéro le 2026-12-26 à la demande de Nicolas, alignée sur la constitution 2.0.0
  (moteur figé dans `engine/`, données dans `data/lyon/` et `data/lille/`, charte et thème nuit du
  principe XII).
- Itération 1 : 3 marqueurs [NEEDS CLARIFICATION] restent (FR-009 mouvement du marqueur, FR-010 texte
  d'approche, FR-010b rendu du niveau d'alerte). Ce sont des décisions d'affichage réservées à Nicolas
  (constitution, principe I).
- Itération 2 : les 3 marqueurs sont levés par Nicolas (Q1 A, Q2 A, Q3 A, section Clarifications).
  Ajouts demandés : FR-010c (mentions fixes, aucun score en roulage), FR-016 et FR-016b (couleurs de
  la charte Forêt et du thème nuit), SC-008. Les codes couleur et les textes affichés sont des
  exigences d'affichage fixées par Nicolas, pas une conception.
- Noms techniques conservés volontairement : `GmlEdge.Core`, `replay.json`, OpenStreetMap,
  `data-perso/`, Git et CI. Ils sont imposés par la demande ou par la constitution (principes II, III,
  IV) et décrivent des contraintes, pas une conception. Leaflet, .NET 10 et HTML, cités dans la
  demande, sont laissés au plan.

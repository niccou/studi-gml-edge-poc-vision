# Trace Lyon simulée à 1 Hz

Trace simulée, générée par interpolation des 5 points de l'énoncé ; ce ne sont pas des données réelles.

- `truck_gps_1hz_simule.json` : même chemin que `data/lyon/truck_gps.json`, un point par seconde
  (582 points), 90 km/h puis 50 km/h (champ `speed` en m/s), heures ISO 8601.
- Zone à utiliser : `data/lyon/lyon_polygon.json`.
- Le moteur donne le niveau 1 à 1 992 m du bord (rang 134), le niveau 2 à 491 m (rang 204), et
  l'entrée 8 m après le bord (rang 243), contre plus de 2 km de retard avec les 5 points de l'énoncé.

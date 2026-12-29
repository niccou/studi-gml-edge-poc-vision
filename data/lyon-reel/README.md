# Zone réelle de la ZFE de Lyon

- `zfe-lyon.json` : périmètre officiel de la zone à faibles émissions (ZFE) de la Métropole de Lyon,
  750 sommets, un seul contour sans trou. Les coordonnées sont arrondies à 6 décimales (environ 10 cm)
  et mises au format `{ "lat", "lon" }` du moteur ; la forme n'est pas simplifiée.
- Source : Métropole de Lyon, <https://data.grandlyon.com>, jeu « Zone à faibles émissions de la
  Métropole de Lyon - ZFE » (couche `eco_ecologie.zfe`), téléchargé le 2026-12-29.
  Licence Ouverte version 2.0.
- Limite : les voies spéciales, publiées dans un autre jeu de données et exclues de la
  réglementation, ne sont pas prises en compte.
- Trace à utiliser : `data/lyon-simule/truck_gps_1hz_simule.json`, qui est **simulée**. Elle relie en
  ligne droite les 5 points de l'énoncé et ne suit pas les routes : elle coupe donc plusieurs fois le
  bord réel (3 entrées et 2 sorties).

La zone de l'énoncé reste `data/lyon/lyon_polygon.json` (5 sommets) : c'est elle qui sert au contrôle.

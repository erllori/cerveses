# Glossari del domini — App Cerveses

Aquest document és **només un glossari** del llenguatge del domini. No conté
decisions d'implementació (aquestes van als ADRs a `docs/adr/`).

- **Cervesa (Beer)** — Entrada única del catàleg, identificada pel seu **codi de
  barres EAN**. Dues ampolles de la mateixa cervesa són la mateixa Cervesa.

- **Col·lecció / Catàleg** — Conjunt de Cerveses úniques que l'usuari *té*. La
  pertinença és **booleana**: una Cervesa hi és o no hi és (no es compten unitats
  ni estats com "tastada").

- **Escaneig** — Lectura del codi de barres EAN d'una Cervesa amb la càmera.

- **Identificació / "tinc-la?"** — Determinar si un codi de barres escanejat
  correspon a una Cervesa que ja és a la Col·lecció.

- **Open Food Facts** — Font externa, gratuïta i oberta, de metadades de Cervesa
  (nom, marca, imatge…) consultable pel codi de barres.

- **Foto pròpia** — Imatge feta per l'usuari per a una Cervesa, diferent de la
  imatge que pugui venir d'Open Food Facts.

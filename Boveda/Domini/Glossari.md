# Glossari del domini — App Cerveses

Aquest document és **només un glossari** del llenguatge del domini. No conté
decisions d'implementació (aquestes van als ADRs a `docs/adr/`).

- **Cervesa (Beer)** — Entrada única del catàleg. El **codi de barres EAN** és
  **opcional**: quan hi és, identifica la Cervesa per a l'escaneig, però el catàleg
  històric (importat de l'Excel) no en té. Cada Cervesa té un **Núm. de catàleg**
  estable. Dues ampolles de la mateixa cervesa són la mateixa Cervesa.

- **Núm. de catàleg (seq_num)** — Número seqüencial original de l'Excel que
  identifica una Cervesa del catàleg històric. Estable; serveix de referència humana.

- **Format / Envàs (Container)** — Tipus d'envàs de la Cervesa: **llauna** o
  **botella**.

- **Capacitat** — Volum de l'envàs (p.ex. "330 ML").

- **Ubicació física** — On és físicament l'ampolla dins la col·lecció (p.ex.
  "4 x 3a Dalt"). No s'ha de confondre amb el **Lloc de compra**.

- **Foto del davant / Foto del darrere** — Les dues fotos pròpies del catàleg: la
  cara frontal de l'envàs i el revers o la xapa. Diferents de la **Foto pròpia**
  feta des de l'app i de la imatge d'**Open Food Facts**.

- **Característiques vs Observacions** — *Característiques* és el text imprès a
  l'envàs (descripció del producte); *Observacions* són notes lliures del
  col·leccionista (p.ex. "Repetida amb el núm. 204").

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

# ADR 0001 — MAUI Blazor Hybrid + Blazor Web amb RCL compartit

## Estat
Acceptada (2026-06-02)

## Context
L'app ha de funcionar a **mòbil, Windows i web**, amb una sola base de codi i
poca feina de manteniment. La feature central (escanejar i saber si tens una
cervesa) necessita càmera, idealment nativa al mòbil.

## Decisió
Fem servir la plantilla oficial **.NET MAUI Blazor Hybrid + Web App**: la UI
(components Razor) viu en una **Razor Class Library compartida** (`AppCerveses.Shared`)
i la consumeixen dos hosts: el **MAUI** (Android/iOS/Mac/Windows) i el **Blazor
Web App**. Les capacitats dependents de plataforma (p.ex. escaneig) s'amaguen
darrere d'interfícies a la RCL amb una implementació per host.

## Alternatives considerades
- **Només PWA (Blazor WASM instal·lable)** — un sol desplegament, però l'escaneig
  amb càmera és poc fiable a iOS Safari.
- **MAUI + web separada (dues UIs)** — màxima llibertat per plataforma, però el
  doble de feina i de manteniment.

## Conseqüències
- La UI s'escriu un cop i es comparteix als tres targets.
- L'escaneig requereix una implementació nativa (MAUI) i una de web, darrere de
  `IBarcodeScanner`.

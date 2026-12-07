# Política de Seguridad — Memento Mori: El Eco de las Sombras

## Reporte de Vulnerabilidades

Si encuentras una vulnerabilidad de seguridad en este repositorio (exposición accidental de credenciales, problemas en el sistema de persistencia, path traversal o fallos en los flujos de CI/CD), por favor repórtala de manera responsable:

1. **No** publiques detalles explotables en issues públicos antes de que exista una corrección.
2. Abre un **GitHub Security Advisory** privado desde la pestaña **Security → Advisories → Report a vulnerability** de este repositorio.
3. Incluye pasos mínimos para reproducir el problema, impacto esperado y versión (`VERSION`).

## Alcance
- Código fuente C# de Unity (`Assets/_Project/Scripts/`)
- Sistema de persistencia (`MementoMori.Persistence`)
- Scripts de automatización y pipelines (`.github/workflows/`, `scripts/`, `.githooks/`)

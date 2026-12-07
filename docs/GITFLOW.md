# Flujo GitFlow — Memento Mori: El Eco de las Sombras

Este repositorio sigue **GitFlow** con protección estricta en `main` y `develop`.

## Ramas Permanentes
- **`main`**: Código estable y etiquetado por versión (`v0.1.0`, `v0.2.0`, etc.). Solo recibe merges `--no-ff` desde `release/*` o `hotfix/*`.
- **`develop`**: Rama de integración continua. Recibe merges `--no-ff` desde `feature/*`, `fix/*` y `chore/*`.

## Ramas Temporales
- **`feature/<nombre>`**: Nuevas mecánicas, habilidades, niveles o sistemas (nacen de `develop`, vuelven a `develop`).
- **`fix/<nombre>`**: Corrección de bugs sobre `develop` (nacen de `develop`, vuelven a `develop`).
- **`chore/<nombre>`**: Infraestructura, pruebas, CI/CD, documentación (nacen de `develop`, vuelven a `develop`).
- **`release/vX.Y.Z`**: Estabilización previa a release (nace de `develop`, se fusiona con `--no-ff` en `main` con tag anotado `vX.Y.Z` y se sincroniza de vuelta a `develop`).
- **`hotfix/vX.Y.Z`**: Corrección urgente en producción (nace de `main`, se fusiona en `main` con tag y en `develop`).

## Versionado Semántico (`VERSION`)
- `MAJOR.MINOR.PATCH` almacenado en el archivo raíz `VERSION`.
- Cada release en `main` lleva su tag anotado `vX.Y.Z` (ej. `git tag -a v0.1.0 -m "Release v0.1.0"`).

## Reglas de Integración
1. **No** hacer push directo ni force-push a `main` o `develop`.
2. Usar siempre `--no-ff` para preservar el historial de ramas de integración.
3. Todo Pull Request hacia `develop` o `main` debe pasar:
   - Hooks locales (300+ pruebas Unity EditMode + `AutomatedTestSuite`).
   - Todos los checks gratuitos de GitHub Actions (Higiene Unity, CodeQL, Semgrep OSS, Trivy, Gitleaks, Dependency Review).

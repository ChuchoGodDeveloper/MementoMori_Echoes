## Descripción
Resume los cambios incluidos en este Pull Request y la rama GitFlow de origen/destino.

## Checklist de Calidad (Obligatorio)
- [ ] Ejecuté `python scripts/unity_repo_hygiene.py` sin errores.
- [ ] Ejecuté `scripts/run_unity_tests.ps1` localmente en Unity `6000.6.2f1` (300+ pruebas NUnit + 48 pruebas de `AutomatedTestSuite`) con 100% en verde y 0 warnings nuevos.
- [ ] No se incluyeron archivos generados (`Library/`, `Temp/`, `*.csproj`, `*.sln`, `*.ulf`, `.env`).
- [ ] Los archivos `.meta` están sincronizados y sin GUIDs duplicados.

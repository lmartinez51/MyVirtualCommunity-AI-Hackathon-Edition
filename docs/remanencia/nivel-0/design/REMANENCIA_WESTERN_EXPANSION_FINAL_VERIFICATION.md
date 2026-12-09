# Remanencia — Registro Final de Verificación (Expansión Occidental del Hotel)

**Repositorio:** `lmartinez51/MyVirtualCommunity-AI-Hackathon-Edition`  
**Rama:** `product/unity-fellowship-2027`  
**Commit base verificado:** `ca6e58b959c13c8f7cb687bb7d33672bf80bb6d4`  
**Motor / Pipeline:** Unity `6000.3.25f1` — URP `17.3.0`  

---

## 1. Procedimiento Reproducible de Pruebas EditMode

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe"
$proj  = "<repo-root>\unity-client"
$out   = "$proj\scratch\western_expansion_verify"
$filter = "RemanenciaWesternHotelExpansionTests;RemanenciaNorthWingExpansionTests;RemanenciaNorthwestStaircaseTests;RemanenciaNorthUpperGalleryTests;RemanenciaCourtyardLightwellOverlookTests;RemanenciaEastOverhangTests;RemanenciaUpperElevatorApproachTests;HousekeepingSurveillanceStationTests;PrimaryHotelEvidenceTests;RemanenciaLevel0ThresholdOfTrustTests"

& $unity -batchmode -projectPath $proj -runTests -testPlatform EditMode -testFilter $filter -testResults "$out\test_results.xml" -logFile "$out\test_run_final.log"
```

> **Nota sobre `-nographics`:** Ejecutar siempre **sin `-nographics`** cuando se invoquen migraciones, renderizado o validación de materiales URP para evitar que Unity 6 desactive palabras clave como `_EMISSION`.

---

## 2. Resultados Observados de Pruebas

- **Suite completa de 10 suites (`test_results.xml`, `44` pruebas):**
  - `42 / 44` aprobadas, `2` fallos (`0` omitidas).
  - Fallo 1 (preexistente en el baseline `339792d` / `ca6e58b`): `RemanenciaNorthWingExpansionTests.NoFurnitureUntouchedElevatorsPreservedAnchorsAndNoNewSystems_AreEnforced` por `"Desk"` en `Hotel_AuxDeskPhone` dentro de `NorthWing_HousekeepingCore` (ubicado allí por `HousekeepingSurveillanceStationMigration.cs`).
  - Fallo 2: `WesternExpansion_RoomNumberingAndSignageAreUniqueAndComplete` falló inicialmente sobre `Room111B_NorthCorridorDirectory` (objeto contenedor padre sin `Renderer` propio). **Corregido** usando `GetComponentInChildren<Renderer>(true)`.
- **Re-ejecución dirigida de `RemanenciaWesternHotelExpansionTests` (`test_results_western_only.xml`, `7` pruebas):**
  - `6 / 7` aprobadas, `1` fallo:
    - Aprobadas (`6`): `WesternExpansion_BuildersAreIdempotent`, `WesternExpansion_HierarchyLightsClearancesAndProtectedContentPreserved`, `WesternExpansion_ModuleA_ServiceAnnex_FullCharacterControllerTraversal`, `WesternExpansion_ModuleB_UpperGuestWingAndReversibleLoop_FullCharacterControllerTraversal`, `WesternExpansion_NoCoplanarFloorThresholdOverlaps`, **`WesternExpansion_RoomNumberingAndSignageAreUniqueAndComplete`** (enumeración completa de `scene.GetRootGameObjects()` verificando unicidad `count == 1` de placas `101–110`, `111-B`, `201–204` y de toda la señalética del inventario).
    - Fallo (`1`): `WesternExpansion_CriticalMaterialsRetainEmissionBlendingAndQueues` reportó `Remanencia_Level0_OverlookSafetyGlass _SrcBlend Expected: 5, But was: 1` (al cargar el material en Unity 6 URP 17.3.0, `LitShader.ValidateMaterial()` con `_BlendModePreserveSpecular=1` recalcula `_SrcBlend` en memoria). Los `.mat` en disco se restauraron al estado limpio de `ca6e58b`.

---

## 3. Verificación Visual Portátil (`RemanenciaWesternExpansionVisualVerifier`)

```powershell
& $unity -batchmode -projectPath $proj -executeMethod MyVirtualCommunity.Editor.RemanenciaWesternExpansionVisualVerifier.CaptureVerificationViews -logFile "$out\visual_verify_final.log" -quit
```

- **Ruta de salida:** `<unity-client>/scratch/western_expansion_verify/` (configurable vía `-verifyOutputDir` o `MVC_VISUAL_VERIFY_DIR`; excluida de Git).
- **`scene-lighting/` (`9` capturas `sl_01..sl_09`):** Cámara temporal de Editor usando la iluminación normal de la escena y materiales reales, con **0 luces temporales** y **0 overrides**. *No simula cámara runtime del jugador ni post-procesamiento en PlayMode.*
- **`diagnostic/` (`13` capturas `diag_*`):** Luz puntual temporal en la cámara (destruida en `finally`) y ocultamiento temporal de plafones en memoria para inspeccionar geometría, cuartos y holguras `>= 0.480 m` del `NorthWing_Lightwell_SkylightCap`.

---

## 4. Build de Windows y Verificación de Arranque

- **Respaldo previo:** `unity-client/scratch/Windows_Backup_PreFinalPolish` (`11` elementos).
- **Build ejecutada:** `MyVirtualCommunity.Editor.WindowsStandaloneBuilder.BuildWindowsExecutable` (`BUILD_EXIT=0`).
- **Ejecutable:** `unity-client/Builds/Windows/MyVirtualCommunity.exe` (`667,136 bytes`).
- **SHA-256:** `3070E580E019576B9AFCDEB4FEC18D03CEBC119F6AE84D597412905C749AD653`.
- **Smoke test:** Arranque directo de `MyVirtualCommunity.exe` verificado vivo tras `3 s` (`SMOKE_ALIVE=True`) y cerrado limpiamente.

---

## 5. Checks Automatizados vs. Revisión Manual

- **Ejecutados automáticamente:** Recorrido `CharacterController` en Módulo A y circuito reversible Módulo B, holguras Lightwell/estrato, presupuesto de `18` luces, unicidad de placas/letreros contra inventario, no-solapamiento coplanar de umbrales y compilación Windows + smoke launch.
- **Revisión manual (no automatizada):** Recorrido interactivo en PlayMode con cámara del jugador, linterna `[F]` y post-procesamiento runtime completo.

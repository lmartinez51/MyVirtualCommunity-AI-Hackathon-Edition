# Remanencia — Expansión Occidental del Hotel de las Palomas (Anexo de Servicio Oeste + Ala Oeste de Huéspedes Superior)

**Fecha de implementación:** 2026-12-08  
**Escena principal:** `unity-client/Assets/Scenes/BackroomsLevel1Scene.unity`  
**Rama / Baseline verificado:** `product/unity-fellowship-2027` @ `339792da66dd20eef316d030409bf31e4d7414a`  
**Motor / Pipeline:** Unity `6000.3.25f1` — URP `17.3.0`  

---

## 1. Propósito y Dirección Arquitectónica

Consolidar la mitad occidental del **Hotel de las Palomas** como arquitectura transitable coherente e inconclusa del mismo edificio abandonado, mediante dos módulos coordinados:

1. **Módulo A (`Hotel_WestServiceAnnex` — Planta Baja):** Extensión técnica back-of-house conectada directamente desde el Ancla Oeste reservada en `NorthWing_HousekeepingCore`.
2. **Módulo B (`Hotel_WestUpperGuestWing` — Primer Nivel Superior):** Ala de cuartos de huéspedes sobre el costado occidental superior (`FloorY = -46.400 m`) conectada al descanso superior de `Hotel_NorthwestServiceStaircase` y enlazada al oriente con `UpperElevatorApproach_EastCorridor` para cerrar un circuito completo y reversible.

Ambos módulos conservan la atmósfera limpia de obra gris inconclusa (concreto colado, repello parcial, plafón técnico y tiras emisivas sin luces Unity adicionales).

---

## 2. Preservación de Baseline y Restricciones

- **Escena y narrativa intocadas:** `BorderCorridorScene.unity`, `Room111B`, umbral *Threshold of Trust*, acceso unidireccional de entrada, esquema de guardado, IDs de progresión y sistema `07.46` de la laptop permanecen sin modificaciones.
- **Propuestas y elementos protegidos en `Housekeeping`:**
  - `Housekeeping_SurveillanceConsole` (`(-15.48, -49.62, 15.00)`), `RealityBridge_CctvPhotoFrame` (`(-15.8475, -48.50, 15.00)`), repisas/ductos verticales de tubería (`Z = 18.24..19.14`), colonias de hongos/micelio y marco reservado `NorthWing_FutureAnchor_WestFrameS/N/Top`.
  - Reserva mecánica oeste (`Z <= +4.8 m`) intacta y completamente separada (`minZ = +12.74 m`).
- **Presupuesto estricto de iluminación y scripts:**
  - Exactamente **18** componentes `Light` en toda la escena (`LightShadows.None`), **0** luces nuevas agregadas en `Hotel_WestServiceAnnex` o `Hotel_WestUpperGuestWing`.
  - **0** `MonoBehaviour` de gameplay, triggers o enemigos dentro de los nuevos raíles estáticos.

---

## 3. Módulo A — Anexo de Servicio Oeste (`Hotel_WestServiceAnnex`)

### 3.1 Conexión desde `NorthWing_HousekeepingCore`
- **Portal abierto:** `X = -16.000 m`, `Z in [+19.500, +21.900]` (`2.400 m` libre de ancho × `2.360 m` libre de alto).
- El muro `NorthWing_OuterWall_West` (y su rodapié) se recorta limpiamente en el builder base para terminar al ras en `Z = +19.500 m` sin penetrar la luz del vano, mientras `WestAnnex_UtilityPortal_WallNorth` continúa el cerramiento norte hasta `Z = +34.065 m`.
- El marco existente `NorthWing_FutureAnchor_WestFrameS/N/Top` queda preservado alrededor de un umbral metálico sobrio (`WestAnnex_UtilityPortal_Reveal*` / `ThresholdPlate`).

### 3.2 Envolvente y Circulación de Planta Baja
- **Cotas:** `FloorY = -50.000 m`, `CeilingY = -47.150 m` (`2.850 m` altura libre estructural), `X in [-27.000, -16.130]`, `Z in [+13.000, +28.400]`.
- **Losas colindantes:** `WestAnnex_FloorSlab` y `WestAnnex_CeilingSlab` terminan al ras en `X = -16.300 m` contra `NorthWing_FloorSlab` y `NorthWing_CeilingSlab_West/South` sin traslape coplanar ni Z-fighting. El tope de losa inferior es `-46.948 m`.
- **Corredor Espina N–S:** `X in [-21.600, -19.400]` (`2.200 m` libres de ancho) con accesorio de entrada E–O (`Z in [+19.500, +21.900]`), pilastras, trabes de concreto, bandeja portacables superior y marco sellado de mantenimiento al norte (`Z = +28.365 m`).

### 3.3 Espacios Funcionales
1. **Taller de Mantenimiento (SE):** `X in [-19.180, -16.130]`, `Z in [+13.000, +19.280]`, vano `Z in [+16.200, +17.600]`; murete divisor inacabado, zoclo de concreto y riser de cobre.
2. **Almacén de Suministros / Equipo (NE):** `X in [-19.180, -16.130]`, `Z in [+22.120, +28.400]`, vano `Z in [+23.600, +25.000]`; nicho divisor interno, sardinel norte y parche de aplanado.
3. **Soporte Eléctrico / Mecánico (NO):** `X in [-27.000, -21.820]`, `Z in [+21.110, +28.400]`, vano `Z in [+23.400, +25.200]`; plataforma oeste con gabinetes metálicos y bajantes de conduit.
4. **Bahía Secundaria en Obra Negra (SO):** `X in [-27.000, -21.820]`, `Z in [+13.000, +20.890]`, vano `Z in [+16.600, +18.600]`; columna central expuesta, muro bajo de block, descarga sanitaria y marco sellado de futura expansión al oeste (`X = -26.965 m`).

---

## 4. Módulo B — Ala Oeste de Huéspedes Superior (`Hotel_WestUpperGuestWing`)

### 4.1 Portal de Acceso y Elevaciones Compartidas
- **Cotas superiores (consistentes con `07.15 / 07.17 / 07.23`):** `FloorY = -46.400 m`, `SlabBottomY = -46.600 m`, `CeilingSoffitY = -43.550 m` (`2.850 m` altura libre), `SupportPlenumBottomY = -46.940 m` (`+0.008 m` libre sobre `-46.948 m`).
- **Portal desde `Hotel_NorthwestServiceStaircase`:** Se recorta `NWStair_UpperShell_WallSouth` en lugar (`X in [-16.130, -11.500]`) abriendo un portal libre de `1.600 m × 2.240 m` en `Z = +28.800 m`, `X in [-11.500, -9.900]`, completado al oriente por `WestUpper_StairPortal_WallEastPier`, `ShoulderNE`, umbral de piso `WestUpper_StairPortal_FloorSill` y subbase `botY = -46.940 m`. El pasamanos de la escalera y el conduit vertical permanecen libres e intactos.

### 4.2 Corredor Principal Oeste, Cuartos 201–204 y Soporte
- **Corredor Principal Oeste:** `X in [-11.500, -9.500]` (`2.000 m` libres), `Z in [+15.000, +28.690]`, con marco sellado de futura expansión sur en `Z = +15.035 m`, pilastras, trabes, conduit superior y tiras emisivas.
- **Cuartos oeste (`X in [-15.870, -11.720]`):**
  - **Cuarto 201** (`Z in [+24.300, +28.690]`): aplanado parcial, muretes de baño y franja cerámica envejecida.
  - **Cuarto 202** (`Z in [+19.800, +24.080]`): obra gris expuesta con medio muro húmedo inconcluso.
  - **Cuarto 203** (`Z in [+15.000, +19.580]`): ducto húmedo y salidas hidrosanitarias/eléctricas expuestas.
- **Ala este (`X in [-9.280, -6.000]`):**
  - **Cuarto de Soporte / Blancos Superior** (`Z in [+25.320, +28.690]`): sardinel técnico y riser galvanizado.
  - **Cuarto 204** (`Z in [+20.800, +25.100]`): división parcial de baño y bisagras metálicas expuestas en jamba.
  - **Bahía Reservada Cuarto 205** (`Z in [+17.000, +20.580]`): muro sellado con marco técnico empotrado hacia futuro desarrollo.
- **Cero mobiliario y cero pistas narrativas** dentro de los cuartos 201–204 (cascarones puros en obra).

### 4.3 Conector Transversal y Circuito Superior Reversible
- **Conector Transversal:** `Z in [+15.000, +17.000]` (`2.000 m` libres), extendiéndose desde `X = -9.500 m` hasta `X = +5.780 m`.
- **Portal Este hacia Aproximación de Elevadores:** Se recorta `UpperElev_EastCorr_WallWest` en lugar (`Z in [+17.000, +29.580]`) dejando un vano abierto en `Z in [+15.000, +17.000]` conectado directamente con `UpperElevatorApproach_EastCorridor` (`X = +6.000..+8.400`), donde continúa por `Hotel_NorthUpperGallery` hasta regresar al descanso superior de `Hotel_NorthwestServiceStaircase`.
- El circuito superior puede recorrerse de forma continua en ambos sentidos (antihorario y horario) con `CharacterController` real (`radius = 0.28 m`, `height = 1.80 m`).

### 4.4 Holguras Estructurales Respecto al Patio de Luz y Techos Inferiores
- **`NorthWing_Lightwell_SkylightCap`** (`X in [-5.300, +5.300]`, `Z in [+17.700, +26.300]`):
  - Muro exterior este de Cuarto 204 / Soporte: `X_outer_max = -5.780 m` -> **`+0.480 m` de holgura libre**.
  - Muro exterior norte del Conector Transversal: `Z_outer_max = +17.220 m` -> **`+0.480 m` de holgura libre**.
- **Separación vertical:** Toda la estructura del Módulo B mantiene `minY >= -46.940 m`, logrando al menos **`+0.008 m`** de holgura estricta sobre el tope de losas de techo de Planta Baja (`Y_top = -46.948 m`).

---

## 5. Constructores, Pruebas y Verificación Visual

- **Shared helpers:** `unity-client/Assets/Editor/RemanenciaHotelExpansionShared.cs`
- **Builders:**
  - `unity-client/Assets/Editor/WestServiceAnnexBuilder.cs` (`MigrateWestServiceAnnexAndSave`, `MigrateWestServiceAnnexInOpenScene`, `VerifyStructurePresent`)
  - `unity-client/Assets/Editor/WestUpperGuestWingBuilder.cs` (`MigrateWesternHotelExpansionAndSave`, `MigrateWestUpperGuestWingAndSave`, `MigrateWestUpperGuestWingInOpenScene`, `VerifyStructurePresent`)
  - Integración de recorte limpio en `BackroomsLevel1Builder.cs`, `NorthwestServiceStaircaseBuilder.cs` y `UpperElevatorApproachBuilder.cs`.
- **Suite de pruebas dedicada:** `unity-client/Assets/Editor/RemanenciaWesternHotelExpansionTests.cs` (`7/7` pruebas en la revisión consolidada: invariantes/18 luces/holgura Lightwell `>= 0.479 m` y estrato `minY >= -46.942 m`; recorrido `CharacterController` del Módulo A; cuartos `201–204` + soporte + circuito reversible antihorario/horario del Módulo B; idempotencia; integridad de materiales `_EMISSION` / blend / renderQueue; cero solapamientos coplanares de umbrales; y unicidad/integridad de numeración y señalética).
- **Verificador visual portátil:** `unity-client/Assets/Editor/RemanenciaWesternExpansionVisualVerifier.cs` sin rutas específicas de desarrollador (soporta `-verifyOutputDir`, variable de entorno `MVC_VISUAL_VERIFY_DIR` o salida por defecto en `<unity-client>/scratch/western_expansion_verify/`). Separa capturas en `scene-lighting/` (0 luces temporales, cámara Editor con iluminación normal URP y vistas hacia abajo sobre umbrales; no simula cámara/post-proceso runtime del jugador) y `diagnostic/` (luz puntual temporal destruida al finalizar + planta cenital sin plafones).
- **Corrección de parpadeo en umbrales (Floor Flicker Fix):** Se eliminó la generación de cubos duplicados coplanares `*_SubfloorKick` sobre losas continuas en `Room201–204`, `SupportRoom` y `EastCorrPortal` (`Y = -46.400 m`) y se elevó `WestAnnex_UtilityPortal_ThresholdPlate` a un desplazamiento limpio sin Z-fighting sobre `Y_top = -50.005 m`.
- **Integridad de materiales URP:** Toda ejecución de migración, verificación visual o build en batchmode que invoque `AssetDatabase.SaveAssets()` debe ejecutarse **sin `-nographics`** para evitar la eliminación incidental de `_EMISSION` o alteración de `m_CustomRenderQueue` / `_SrcBlend` en los materiales existentes.
- **Inventario Autoritativo de Habitaciones y Señalética:** Ver tabla completa de Planta Baja y Primer Nivel Superior en [REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md](./REMANENCIA_HOTEL_ROOM_AND_SIGNAGE_INVENTORY.md).

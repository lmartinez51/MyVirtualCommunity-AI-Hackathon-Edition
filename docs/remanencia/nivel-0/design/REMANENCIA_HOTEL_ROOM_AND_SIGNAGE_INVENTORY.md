# Remanencia Nivel 0 — Inventario Autoritativo de Espacios, Numeración y Señalética del Hotel

**Escena autoritativa:** `unity-client/Assets/Scenes/BackroomsLevel1Scene.unity`  
**Fecha de consolidación:** 2026-12-08  
**Convención aplicada:** Placas numéricas de `0.22 × 0.11 m` (`Remanencia_Level0_RoomPlaque_{num}.mat`) a `FloorY + 1.58 m` exclusivamente en habitaciones de huéspedes (`101–110`, `111-B` protegida, `201–204`); letreros bilingües `ES / EN` (`1.32–1.60 × 0.24 m`, estilo bronce oscuro en zonas públicas/galerías y gris concreto industrial en zonas de servicio/ala inconclusa) a `FloorY + 2.50 m` (o `+2.66 m` sobre elevadores). Los pasillos, escaleras y áreas futuras reservadas mantienen identificación direccional o quedan sin numeración de habitación para evitar duplicidades y ruido visual.

---

## 1. Criterio de Numeración de Habitaciones

1. **Planta Baja (`FloorY = -50.000 m`) — Serie `100`:**
   - **Corredor Principal y Foyer Lobby:** `101`, `102`, `103`, `104`, `105`, `106` (preservadas íntegramente).
   - **Ala Norte M1:** `107`, `108`, `109`, `110` (preservadas íntegramente; directorio público en corredor norte `HABITACIONES 107-110`).
   - **Habitación Anómala Protegida:** `111-B` (`Room111B_Plaque_111B`, protegida; excluida del directorio público de `107–110` por diseño narrativo).
2. **Primer Nivel Superior (`FloorY = -46.400 m`) — Serie `200`:**
   - **Ala Oeste de Huéspedes:** `201`, `202`, `203` (costado oeste, de norte a sur) y `204` (costado este, frente a `201–202`).
   - **Bahía Reservada Futura (`Future Room 205 Bay`):** Muro sellado en `Z ∈ [+17.000, +20.580]`; permanece **intencionalmente sin número ni letrero** hasta que exista un cuarto construido detrás del vano.

---

## 2. Inventario Completo — Planta Baja (`FloorY = -50.000 m`)

| Piso | N.º Hab. | Nombre Oficial (ES / EN) | Categoría Funcional | Referencia en Escena / Builder | Señalética Física | Estado | Notas |
| :---: | :---: | :--- | :--- | :--- | :--- | :--- | :--- |
| PB | — | Vestíbulo de Acceso y Recepción / *Lobby & Reception* | Área Pública / Acceso | `Hotel_GroundFloor_Architecture` / `Hotel_Identity_Signage` | `Hotel_Sign_EntranceMarquee`, `Hotel_Sign_ReceptionBackdrop` | **Existente** | Acceso unidireccional preservado (`Backrooms_ExitDoor_ToStreet`). |
| PB | — | Núcleo de Elevadores (Bahía 1 Sur y Bahía 2 Norte) / *Elevators* | Circulación Vertical | `Hotel_Elevator_Core` / `Hotel_Identity_Signage` | `Hotel_Sign_ElevatorsHeader`, displays LED `PB` y `SIN SERVICIO` | **Existente** | Bahía 1 aislada; Bahía 2 hueco abierto inconcluso. |
| PB | — | Corredor Principal de Habitaciones (101–106) / *Main Guest Corridor* | Circulación Huéspedes | `Hotel_GroundFloor_Architecture` / `Hotel_Identity_Signage` | `Hotel_Sign_GuestRoomsWayfinding` (`EastFace` / `WestFace`) | **Existente** | Letrero `HABITACIONES 101-106 / GUEST ROOMS`. |
| PB | `101` | Habitación 101 / *Guest Room 101* | Habitación Huéspedes | `Hotel_GuestRoom_101` | `Hotel_Room101_CorridorWall_RoomPlaque` | **Existente** | Cascarón con baño inconcluso. |
| PB | `102` | Habitación 102 / *Guest Room 102* | Habitación Huéspedes | `Hotel_GuestRoom_102` | `Hotel_Room102_CorridorWall_RoomPlaque` | **Existente** | Aloja vitrina ambiental preservada. |
| PB | `103` | Habitación 103 / *Guest Room 103* | Habitación Huéspedes | `Hotel_GuestRoom_103` | `Hotel_Room103_CorridorWall_RoomPlaque` | **Existente** | Suite esquina sureste sobre foyer. |
| PB | `104` | Habitación 104 / *Guest Room 104* | Habitación Huéspedes | `Hotel_GuestRoom_104` | `Hotel_Room104_CorridorWall_RoomPlaque` | **Existente** | Con tabique de vestíbulo interior. |
| PB | `105` | Habitación 105 / *Guest Room 105* | Habitación Huéspedes | `Hotel_GuestRoom_105` | `Hotel_Room105_CorridorWall_RoomPlaque` | **Existente** | Suite sur-centro con doble cámara. |
| PB | `106` | Habitación 106 / *Guest Room 106* | Habitación Huéspedes | `Hotel_GuestRoom_106` | `Hotel_Room106_CorridorWall_RoomPlaque` | **Existente** | Suite suroeste con baño inconcluso. |
| PB | — | Ala de Servicio Suroeste y Mantenimiento / *SW Service & Maintenance* | Servicio Back-of-House | `Hotel_GroundFloor_Architecture` / `Hotel_Identity_Signage` | `Hotel_Sign_ServiceWing`, `Hotel_Sign_SWMaintenance` | **Existente** | Reserva mecánica oeste `Z ≤ +4.8 m` intacta. |
| PB | — | Patio Central / *Courtyard Lightwell* | Patio / Pozo de Luz | `NorthWing_Courtyard` (`Hotel_NorthWing_M1`) | Sin letrero requerido (espacio exterior interior) | **Existente** | Domo `NorthWing_Lightwell_SkylightCap` protegido. |
| PB | — | Arcada Este y Paseo Sur / *East Arcade & South Promenade* | Circulación Pública | `NorthWing_EastArcade` (`Hotel_NorthWing_M1`) | Conexión visible al Salón y Corredor Norte | **Existente** | Conecta lobby con Salón de Eventos y Ala Norte. |
| PB | — | Salón de Eventos / *Banquet Hall* | Área Pública / Eventos | `NorthWing_BanquetHall` (`Hotel_NorthWing_M1`) | `Hotel_Sign_BanquetHall` (`WestAnnex_Signage`) | **Agregado** | Sobre puerta norte (`Z = +26.122 m`); `SALÓN DE EVENTOS / BANQUET HALL`. |
| PB | `107` | Habitación 107 / *Guest Room 107* | Habitación Huéspedes | `Hotel_GuestRoom_107` | `Hotel_Room107_CorridorWall_RoomPlaque` | **Existente** | Parte del directorio `HABITACIONES 107-110`. |
| PB | `108` | Habitación 108 / *Guest Room 108* | Habitación Huéspedes | `Hotel_GuestRoom_108` | `Hotel_Room108_CorridorWall_RoomPlaque` | **Existente** | Parte del directorio `HABITACIONES 107-110`. |
| PB | `109` | Habitación 109 / *Guest Room 109* | Habitación Huéspedes | `Hotel_GuestRoom_109` | `Hotel_Room109_CorridorWall_RoomPlaque` | **Existente** | Intercomunicada con `110`. |
| PB | `110` | Habitación 110 / *Guest Room 110* | Habitación Huéspedes | `Hotel_GuestRoom_110` | `Hotel_Room110_CorridorWall_RoomPlaque` | **Existente** | Zona ecológica D preservada. |
| PB | — | Directorio Corredor Norte (`107–110`) | Direccional | `Hotel_Room111B_Anomaly` / `BackroomsLevel1Builder` | `Hotel_NorthCorridor_PublicDirectory`, `Room111B_NorthCorridorDirectory` | **Existente** | Excluye `111-B`. |
| PB | `111-B` | Habitación 111-B / *Room 111-B* | Anomalía Narrativa Protegida | `Hotel_Room111B_Anomaly`, `Hotel_Room111B_GuestInterior` | `Room111B_Plaque_111B` | **Existente** | Protegida; enlaza con *Threshold of Trust*. |
| PB | — | Sala de Vigilancia / *Security Monitoring Room* | Servicio / Vigilancia | `NorthWing_HousekeepingCore` + `HousekeepingSurveillanceStationMigration` | `Hotel_Sign_SurveillanceRoom` (`SALA DE VIGILANCIA / SECURITY MONITORING ROOM`) | **Existente** | Aloja consola CCTV y pruebas de vigilancia intactas. |
| PB | — | Cuarto de Servicio / *Utility Room* | Servicio Back-of-House | `NorthWing_HousekeepingCore` | `Hotel_Sign_HousekeepingUtility` (`WestAnnex_Signage`) | **Agregado** | Sobre entrada desde pasillo de mantenimiento (`X = -11.878, Z = +20.50`). |
| PB | — | Ropería / *Linen Room* | Servicio Back-of-House | `NorthWing_HousekeepingCore` | `Hotel_Sign_HousekeepingLinen` (`WestAnnex_Signage`) | **Agregado** | Sobre entrada (`X = -11.878, Z = +26.10`). |
| PB | — | Escalera de Servicio Noroeste / *Service Staircase* | Circulación Vertical | `Hotel_NorthwestServiceStaircase` | `Hotel_Sign_NWServiceStaircase` (`WestAnnex_Signage`) | **Agregado** | Sobre dintel del acceso norte (`Z = +28.645`). |
| PB | — | Anexo de Servicio Oeste — Portal y Corredor Espina / *West Service Annex* | Servicio Back-of-House | `Hotel_WestServiceAnnex` / `WestAnnex_ServiceCorridor` | `WestAnnex_Sign_EntryPortal` (`ANEXO DE SERVICIO OESTE / WEST SERVICE ANNEX`) | **Agregado** | Montado sobre ancla oeste (`Y = -47.30 m`, libre sobre `FutureAnchor_WestFrameTop`). |
| PB | — | Taller de Mantenimiento / *Maintenance Workshop* | Taller Técnico | `WestAnnex_MaintenanceWorkshop` | `WestAnnex_Sign_MaintenanceWorkshop` | **Agregado** | Bahía SE del Anexo Oeste (`TALLER DE MANTENIMIENTO / MAINTENANCE WORKSHOP`). |
| PB | — | Almacén de Suministros / *Supply Storage* | Almacenamiento | `WestAnnex_SupplyStorage` | `WestAnnex_Sign_SupplyStorage` | **Agregado** | Bahía NE del Anexo Oeste (`ALMACÉN DE SUMINISTROS / SUPPLY STORAGE`). |
| PB | — | Cuarto Eléctrico y Mecánico / *Electrical & Mechanical* | Infraestructura MEP | `WestAnnex_ElectricalMechanicalRoom` | `WestAnnex_Sign_ElectricalMechanical` | **Agregado** | Bahía NO con tableros y conduit (`CUARTO ELÉCTRICO Y MECÁNICO`). |
| PB | — | Área en Obra - Oeste / *Unfinished Bay - West* | Bahía en Obra Negra | `WestAnnex_UnfinishedConstructionBay` | `WestAnnex_Sign_UnfinishedBay` | **Agregado** | Bahía SO con marco sellado reservado al oeste. |
| PB | — | Marcos de Expansión Futura (`Banquet East`, `Service S/N`, `West Unfinished`) | Reservas Selladas | `NorthWing_FutureAnchor_EastFrame*` / `WestAnnex_Unfinished_SealedWestFrame` | Sin placa / sin letrero | **Reservado-Sin-Nombre** | Intencionalmente sellados y sin numeración. |

---

## 3. Inventario Completo — Primer Nivel Superior (`FloorY = -46.400 m`)

| Piso | N.º Hab. | Nombre Oficial (ES / EN) | Categoría Funcional | Referencia en Escena / Builder | Señalética Física | Estado | Notas |
| :---: | :---: | :--- | :--- | :--- | :--- | :--- | :--- |
| N1 | — | Descanso Superior — Escalera Noroeste / *NW Staircase Upper Landing* | Circulación Vertical | `Hotel_NorthwestServiceStaircase` (`NWStair_UpperLandingShell`) | Señalética direccional doble (`WestWing` + `NorthGallery`) | **Agregado** | Conecta PB con Galería Norte (Este) y Ala Oeste (Sur). |
| N1 | — | Galería Norte Superior / *North Upper Gallery* | Circulación Superior | `Hotel_NorthUpperGallery` | `WestUpper_Sign_StairToNorthGallery` (`WestUpper_Signage`) | **Agregado** | Pasillo `25.36 m × 3.00 m`; recuadros sellados sin numerar. |
| N1 | — | Mirador del Patio de Luz / *Lightwell Overlook* | Mirador Arquitectónico | `Hotel_CourtyardLightwellOverlook` | `WestUpper_Sign_LightwellOverlook` (`WestUpper_Signage`) | **Agregado** | Vidrio `OverlookSafetyGlass` sobre `NorthWing_Lightwell_SkylightCap`. |
| N1 | — | Saliente Este / *East Overhang Alcove* | Fragmento Estructural | `Hotel_EastOverhang` | Continuación directa de Galería Norte | **Existente** | Alcoba este (`X ∈ [+15.87, +21.40]`). |
| N1 | — | Corredor Este y Aproximación a Elevadores / *Upper Elevator Approach* | Circulación Superior | `Hotel_UpperElevatorApproach` (`EastCorridor`, `TransitionVestibule`) | `WestUpper_Sign_NorthGalleryToElevators` + `WestUpper_Sign_EastCorrToWestWing` | **Agregado** | Pasillo oriental enlazado al sur con Conector Transversal. |
| N1 | — | Vestíbulo Superior de Elevadores / *Upper Elevator Waiting Area* | Área de Espera Vertical | `UpperElevatorApproach_WaitingArea`, `UpperPassengerElevator*` | `WestUpper_Sign_UpperElevatorsHeader` (`ELEVADORES - NIVEL 1`) | **Agregado** | Cabina Bahía 1 + hueco abierto Bahía 2; paneles sellados de obra. |
| N1 | — | Ala Oeste de Huéspedes — Corredor Principal / *West Guest Wing Corridor* | Circulación Huéspedes | `Hotel_WestUpperGuestWing` (`WestUpper_MainCorridor`) | `WestUpper_Sign_StairToWestWing`, `WestUpper_Sign_TransverseToElevators` | **Agregado** | Pasillo `2.00 m` con marco sur sellado reservado. |
| N1 | `201` | Habitación 201 / *Guest Room 201* | Habitación en Obra (Huéspedes) | `WestUpper_GuestRoom_201` (`WestUpperGuestWingBuilder`) | `WestUpper_Room201_RoomPlaque` (`WestUpper_Signage`) | **Agregado** | Aplanado parcial y nicho húmedo con cerámica. |
| N1 | `202` | Habitación 202 / *Guest Room 202* | Habitación en Obra (Huéspedes) | `WestUpper_GuestRoom_202` (`WestUpperGuestWingBuilder`) | `WestUpper_Room202_RoomPlaque` (`WestUpper_Signage`) | **Agregado** | Obra gris expuesta y murete húmedo a media altura. |
| N1 | `203` | Habitación 203 / *Guest Room 203* | Habitación en Obra (Huéspedes) | `WestUpper_GuestRoom_203` (`WestUpperGuestWingBuilder`) | `WestUpper_Room203_RoomPlaque` (`WestUpper_Signage`) | **Agregado** | Preparaciones hidrosanitarias y eléctricas vistas. |
| N1 | `204` | Habitación 204 / *Guest Room 204* | Habitación en Obra (Huéspedes) | `WestUpper_GuestRoom_204` (`WestUpperGuestWingBuilder`) | `WestUpper_Room204_RoomPlaque` (`WestUpper_Signage`) | **Agregado** | División parcial y bisagras en jamba. |
| N1 | — | Cuarto de Blancos - Nivel 1 / *Upper Linen & Support* | Servicio Superior | `WestUpper_SupportRoom` | `WestUpper_Sign_SupportRoom` (`WestUpper_Signage`) | **Agregado** | Sardinel técnico y riser galvanizado. |
| N1 | — | Conector Transversal / *East Connector* | Circulación Circuito Superior | `WestUpper_TransverseConnector` | `WestUpper_Sign_TransverseToElevators`, `WestUpper_Sign_EastCorrToWestWing` | **Agregado** | Une Ala Oeste con Corredor Este dejando `≥ 0.480 m` al Lightwell. |
| N1 | — | Bahía Reservada Oeste (`Future Room 205`) / Marcos de Pasillo | Reserva Sellada | `WestUpper_FutureRoom205Bay_SealedFrame`, `WestUpper_MainCorr_SouthFutureFrame` | Sin placa / sin letrero | **Reservado-Sin-Nombre** | Intencionalmente sin número de habitación. |

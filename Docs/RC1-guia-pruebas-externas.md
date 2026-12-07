# NOCTRYX: SYSTEM COLLAPSE — Guía de instalación y pruebas externas RC1

**Estado del candidato:** documentación para RC1 basada en `203d1d1`. El worktree RC1 incorpora localmente la entrada de `NexusCore.csproj` en `ConsoleApp3/ConsoleApp3/ConsoleApp3.slnx`. Al redactar esta guía, la corrección y esta documentación aún no están publicadas en una rama RC; para probar exactamente esta revisión, se debe recibir el checkout/paquete RC1 actualizado. La rama pública `develop-noctryx` en `203d1d1` es la base anterior.

## 1. El videojuego

NOCTRYX es un prototipo de plataformas 2D para Windows Forms, dibujado con GDI+. La partida recorre dos mapas —Ciudad en colapso y Realidad hostil— conectados por una grieta dimensional. Incluye cinemática de arranque, introducción narrativa, registros, enemigos Centinela y Anomalía, combate, integridad, pausa, derrota y final de demo. Las partidas permiten guardar/cargar y administrar registros mediante SQL Server Express LocalDB.

La restauración guarda mapa, integridad y posición de ECHO-0. No reconstruye todos los estados del mundo (por ejemplo, enemigos eliminados o progreso narrativo).

## 2. Requisitos

- Windows compatible con .NET 10 Windows Desktop; Windows 11 es la opción recomendada. La compatibilidad de .NET 10 con Windows 10 se limita a ediciones LTSC/Enterprise admitidas por Microsoft.
- Para compilar: .NET 10 SDK. Para Visual Studio: Visual Studio 2026 18.0 o superior con la carga **Desarrollo de escritorio de .NET** y soporte para .NET 10.
- Para ejecutar el ZIP RC1 autocontenido `win-x64`: Windows x64; no se requiere instalar .NET Desktop Runtime por separado porque el runtime está incluido. Para compilar desde código sí se necesita el SDK indicado arriba.
- SQL Server Express LocalDB instalado para guardar partidas. La aplicación usa la instancia local del usuario `(localdb)\MSSQLLocalDB` y autenticación integrada de Windows.
- Conexión a Internet durante la primera restauración de paquetes NuGet (`NAudio 3.3.0`, `Microsoft.Data.SqlClient 7.0.1`). No se añaden dependencias fuera de las declaradas por el proyecto.

No se fijan requisitos mínimos de CPU o memoria en los proyectos; el rendimiento depende del equipo y de la resolución.

## 3. Obtener y preparar el código

La rama pública de partida es `develop-noctryx`:

```powershell
git clone --branch develop-noctryx --single-branch https://github.com/aipaec/ProyectoNexusTron.git
Set-Location ProyectoNexusTron
```

La orden anterior obtiene la base pública, no el ajuste local de RC1. Para probar exactamente RC1.2, use el checkout/paquete RC1 que incluya la entrada de NexusCore en la solución; la rama `rc1-nu1105` todavía debe publicarse antes de poder clonarla.

Compruebe el SDK y la instancia LocalDB:

```powershell
dotnet --list-sdks
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

Si el comando `sqllocaldb` no aparece, instale SQL Server Express LocalDB mediante SQL Server Express Setup o Visual Studio Installer (componente individual **SQL Server Express LocalDB**). La primera conexión a la instancia automática puede tardar unos segundos mientras LocalDB se crea. LocalDB pertenece al usuario de Windows que la ejecuta; no es un servidor compartido entre cuentas o equipos.

## 4. Crear la base de datos

La aplicación espera `NOCTRYX_H4` y `dbo.RegistrosPartida`; no crea automáticamente el esquema.

**Con SQL Server Management Studio (SSMS):** conecte con Windows Authentication al servidor `(localdb)\MSSQLLocalDB`, abra `sql/crear_base_noctryx_h4.sql` desde la raíz del repositorio y ejecute el script completo. El script es idempotente: crea la base/tabla si faltan y no elimina registros existentes. No lo ejecute sobre otra instancia por accidente.

**Con `sqlcmd` instalado (PowerShell, raíz del repositorio):**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -i ".\sql\crear_base_noctryx_h4.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -C -d NOCTRYX_H4 -Q "SELECT RegistroId, Nombre, Mapa, Integridad, PosicionX, PosicionY, FechaGuardado FROM dbo.RegistrosPartida ORDER BY FechaGuardado DESC;"
```

Si la aplicación debe usar otra instancia local del mismo usuario, establezca `NOCTRYX_LOCALDB_SERVER` antes de iniciarla. Para volver al valor predeterminado en la sesión actual:

```powershell
Remove-Item Env:NOCTRYX_LOCALDB_SERVER -ErrorAction SilentlyContinue
```

El valor predeterminado del código es `(localdb)\MSSQLLocalDB`; con otro valor, ejecute el script en esa misma instancia.

## 5. Compilar y ejecutar

Ejecute desde la raíz del repositorio.

**PowerShell / .NET CLI:**

```powershell
dotnet restore .\ConsoleApp3\ConsoleApp3\ConsoleApp3.slnx
dotnet build .\ConsoleApp3\ConsoleApp3\ConsoleApp3.slnx --configuration Release
dotnet run --project .\ConsoleApp3\NexusGUI\NexusGUI.csproj --configuration Release
```

Para probar solo la interfaz gráfica:

```powershell
dotnet build .\ConsoleApp3\NexusGUI\NexusGUI.csproj --configuration Release
```

**Visual Studio:** abra `ConsoleApp3/ConsoleApp3/ConsoleApp3.slnx`, establezca `NexusGUI` como proyecto de inicio y ejecute con F5. Confirme que `NexusCore` aparece cargado en la solución.

En RC1.2, restore y build Release por CLI se completaron sin errores; la solución reportó 30 advertencias, en su mayoría de nulabilidad. La compilación de `NexusGUI.csproj` se completó sin errores. **NU1105 en Visual Studio no se ha vuelto a verificar en Visual Studio; no se considera resuelto hasta probarlo allí.**

## 6. Controles

| Acción | Control |
|---|---|
| Elegir opciones de menú | W/S o flechas arriba/abajo; Enter/Espacio o ratón para confirmar |
| Omitir cinemática inicial | Espacio, Enter o clic |
| Avanzar introducción narrativa | Enter o Espacio; Esc la omite |
| Mover a izquierda/derecha | A/Flecha izquierda; D/Flecha derecha |
| Saltar | Espacio |
| Atacar | J |
| Interactuar con registro, grieta o señal | E, dentro de la zona indicada |
| Pausar/reanudar | Esc |
| Reiniciar tras derrota/victoria | R; también hay opciones en el panel |

En pausa, use arriba/abajo y Enter/Espacio para elegir Continuar, Reiniciar, Volver al menú o Guardar/Cargar.

## 7. Prueba manual CRUD y persistencia

Use un identificador propio, por ejemplo `RC1-PRUEBA-01`, para distinguir la partida de otros registros. No borre partidas de otras personas.

1. **Create:** inicie una partida, avance hasta el juego y pulse Esc. Elija **GUARDAR / CARGAR**, escriba el identificador y seleccione **GUARDAR PARTIDA**. Guardar requiere una partida activa o pausada; desde el menú principal no se captura progreso.
2. **Read:** confirme que la tarjeta aparece en la lista con mapa e integridad. Actualice la lista si hace falta.
3. **Update:** cargue la partida, cambie de posición o de mapa y vuelva al menú de pausa. Seleccione el mismo registro y guarde; se actualiza el registro seleccionado en vez de crear un duplicado.
4. **Load:** seleccione el registro y pulse **CARGAR**. Compruebe mapa, posición aproximada e integridad. El menú principal también permite abrir Partidas guardadas para cargar.
5. **Persistencia:** guarde, cierre completamente la aplicación, ejecútela otra vez, abra Partidas guardadas y cargue el registro.
6. **Delete:** seleccione únicamente el registro de prueba, elija Eliminar y confirme. Rechace la confirmación para verificar que el registro permanece.

Los cambios guardados deben consultarse en la instancia indicada por `NOCTRYX_LOCALDB_SERVER` o en `(localdb)\MSSQLLocalDB` si la variable está vacía. La eliminación es permanente.

## 8. Limitaciones y problemas conocidos

- El guardado captura mapa, coordenadas e integridad; enemigos, registros narrativos y otros estados transitorios no se restauran.
- LocalDB es local y por usuario. Cada cuenta de Windows puede tener su propia base; no sirve como base central en red.
- La solución de RC1 añade NexusCore, pero NU1105 no está validado todavía dentro del IDE Visual Studio.
- Las advertencias de nulabilidad heredadas permanecen. RC1.2 no las corrige.
- No se distribuyen pistas comerciales ni otros archivos musicales de terceros. El audio ambiental depende de archivos locales opcionales; si faltan, el juego sigue sin esa música. El jingle de la cinemática tampoco está empaquetado en esta rama y la cinemática visual continúa si el recurso no está disponible.
- Esta guía no afirma una prueba manual externa: cada equipo debe registrar sus resultados.

## 9. Errores frecuentes

| Síntoma | Qué comprobar |
|---|---|
| `dotnet` no se reconoce o falta `net10.0` | Instale .NET 10 SDK y abra una nueva terminal; confirme `dotnet --list-sdks`. |
| Visual Studio muestra `NU1105` | Abra la solución RC1 correcta, confirme que `NexusCore` está cargado y ejecute Restore. En RC1.2 la solución incorpora el proyecto, pero el resultado en Visual Studio sigue pendiente de verificación. Como diagnóstico separado, pruebe los comandos CLI anteriores. |
| No se encuentra `NOCTRYX_H4` o falla la consulta | Instale/inicie LocalDB con la misma cuenta de Windows y ejecute el script desde SSMS o `sqlcmd`. Confirme que el servidor coincide con la variable de entorno. |
| Error de conexión en el primer intento | Espere unos segundos a que se cree/inicie la instancia automática y vuelva a probar con `sqllocaldb info MSSQLLocalDB`. No elimine la instancia si contiene datos. |
| No aparecen o no se cargan partidas | Revise que el script terminó correctamente, que la variable de instancia es la esperada y que el registro tiene coordenadas. La carga rechaza posiciones o integridad fuera de límites. |
| La música no suena | No es un fallo de juego: los archivos opcionales no se distribuyen. No descargue ni redistribuya música sin autorización. |
| Restauración NuGet falla | Compruebe conexión a Internet y vuelva a ejecutar `dotnet restore`; no cambie versiones de paquetes para una prueba RC1. |

## RC1.6 — Registro de pruebas externas e Issues propuestos

### Matriz manual aprobada

El usuario confirmó el **06/12/2026** la aprobación de las nueve pruebas locales del ZIP autocontenido `NOCTRYX-v1.0.0-rc.1-win-x64.zip`, ejecutado fuera de Visual Studio. El artefacto de referencia tiene SHA-256 `DED63DFB9B899D26D522C96797CBF9436C434AB732F4DD7AD69A59F69CD1B85A`. **Estado local: APROBADAS EN ENTORNO LOCAL. Las pruebas en otro equipo permanecen PENDIENTES; esta guía no afirma ejecuciones externas.**

Extraiga el ZIP en una carpeta independiente del repositorio y ejecute `NexusGUI.exe` desde allí. Para las pruebas SQL, instale/inicie LocalDB y cree la base siguiendo la sección 4 de esta guía. Para repetirlas en otro equipo, registre fecha, equipo y evidencia por prueba; esos resultados externos siguen pendientes. No borre registros que no sean propios.

| # | Prueba aprobada | Procedimiento y resultado esperado | Estado |
|---|---|---|---|
| 1 | Arranque independiente | Ejecutar `NexusGUI.exe` extraído fuera del repositorio y sin Visual Studio; debe abrir la cinemática/menú sin requerir instalación separada de .NET Desktop Runtime. | APROBADAS EN ENTORNO LOCAL |
| 2 | Cinemática, menú e introducción | Omitir la cinemática con Espacio, Enter o clic; desde JUGAR avanzar la introducción con Enter/Espacio y comprobar que Esc permite omitirla. Debe llegar al mapa 1. Audio ausente no debe bloquear la secuencia. | APROBADAS EN ENTORNO LOCAL |
| 3 | Movimiento y recorrido del mapa 1 | Probar controles, salto, plataformas y seguimiento de cámara en la ciudad. ECHO-0 debe moverse y permanecer jugable. | APROBADAS EN ENTORNO LOCAL |
| 4 | Combate, daño y derrota | Encontrar Centinela/Anomalía, atacar con J, recibir daño y comprobar derrota/reintento. | APROBADAS EN ENTORNO LOCAL |
| 5 | Pausa y reanudación | Pausar con Esc, reanudar y abrir/cerrar Guardar/Cargar. La simulación debe detenerse en pausa y no conservar teclas mantenidas al reanudar. | APROBADAS EN ENTORNO LOCAL |
| 6 | Cruce dimensional | Alcanzar e interactuar con la grieta en el mapa 1. Debe comenzar el mapa 2 en una posición segura y la cámara debe seguir a ECHO-0. | APROBADAS EN ENTORNO LOCAL |
| 7 | Mapa 2 y final de demo | Recorrer plataformas y peligros de Realidad hostil y activar el objetivo final. Debe aparecer el final y funcionar reinicio/menú. | APROBADAS EN ENTORNO LOCAL |
| 8 | SQL y CRUD | Con `NOCTRYX_H4` creada, crear una partida de prueba, verla en la lista, actualizarla, cargarla y eliminar solo esa partida con confirmación. | APROBADAS EN ENTORNO LOCAL |
| 9 | Persistencia tras cerrar | Guardar mapa, posición e integridad; cerrar completamente el proceso, volver a abrir el EXE y cargar el registro. Esos campos deben restaurarse. El estado de enemigos y narrativa no forma parte del snapshot actual. | APROBADAS EN ENTORNO LOCAL |

### Propuestas de Issues (no creados)

Las siguientes propuestas sirven para crear Issues posteriormente; no se han enviado a GitHub.

#### Issue 1 — Resolver NU1105 al abrir la solución RC1 en Visual Studio

- **Prioridad:** P1 — alta.
- **Descripción:** verificar la solución con NexusCore incluido en Visual Studio; el restore/build CLI previo pasó, pero NU1105 en el IDE sigue sin validarse.
- **Criterios de aceptación:** abrir la solución RC1 en Visual Studio 2026 con .NET Desktop; los tres proyectos deben cargar y restaurar sin NU1105; compilar NexusGUI en Release y adjuntar logs/versiones del IDE y SDK.

#### Issue 2 — Reducir advertencias heredadas de nulabilidad

- **Prioridad:** P2 — media.
- **Descripción:** revisar advertencias CS8618, CS8622 y otras de nulabilidad identificadas en las compilaciones, separando código heredado de warnings de RC1.
- **Criterios de aceptación:** inventario antes/después por proyecto y código; resolver advertencias justificadas sin ocultarlas globalmente; Release compila sin errores y no altera jugabilidad.

#### Issue 3 — Ampliar el snapshot de persistencia de partida

- **Prioridad:** P2 — media.
- **Descripción:** el snapshot restaura mapa, posición e integridad, pero no estado de enemigos, registros narrativos ni otros estados de progreso.
- **Criterios de aceptación:** definir explícitamente el alcance del guardado; migrar el esquema de manera compatible y sin perder registros; probar guardar/cerrar/reabrir/cargar y verificar los campos acordados.

#### Issue 4 — Validar el paquete autocontenido en otro equipo Windows x64

- **Prioridad:** P1 — alta, bloqueante para distribución externa.
- **Descripción:** el paquete fue verificado estáticamente, pero todavía no se ha ejecutado en otro equipo. Validar arranque fuera de Visual Studio, dependencias de LocalDB, rutas relativas y matriz RC1.6.
- **Criterios de aceptación:** registrar modelo/versión de Windows y hash del ZIP; ejecutar las nueve pruebas y adjuntar evidencia; confirmar ejecución sin Visual Studio/.NET Runtime separado, LocalDB para CRUD y ausencia de rutas o archivos personales.

#### Issue 5 — Evaluar migración de LocalDB a SQL Server remoto

- **Prioridad:** P3 — baja, fuera del alcance RC1.
- **Descripción:** LocalDB es por usuario/equipo y no funciona como base compartida para varios clientes; evaluar una instancia SQL remota solo si la siguiente etapa requiere persistencia centralizada.
- **Criterios de aceptación:** propuesta aprobada de topología, autenticación, TLS y permisos mínimos; configuración externa sin secretos en el repositorio; plan de backup/restore y pruebas de conexión/CRUD; conservar un camino local para desarrollo.

---
## Fuentes oficiales

- [.NET en Windows: instalación, sistemas admitidos y versiones de Visual Studio](https://learn.microsoft.com/en-us/dotnet/core/install/windows)
- [SQL Server Express LocalDB: instalación, conexión y solución de problemas](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb?view=sql-server-ver17)
- [Utilidad SqlLocalDB](https://learn.microsoft.com/en-us/sql/tools/sqllocaldb-utility?view=sql-server-ver17)
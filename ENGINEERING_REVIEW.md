# ABC Software Engineering Bootcamp 2026

## Jornada 01 — Engineering Review
### Misión 01 — Technical Assessment

**Proyecto:** NOCTRYX: SYSTEM COLLAPSE  
**Rama analizada:** `develop-noctryx`  
**Versión del código analizada:** commit `ff52a5c65c01c70afcb1b9b9d7f457eb6d5945e7` (`ff52a5c`)  
**Alcance:** evaluación técnica de cinco fragmentos extraídos de ese commit. Los cambios locales pendientes no forman parte del análisis.

Los fragmentos de código se reproducen sin modificaciones y con las líneas que ocupaban en el commit señalado.

## 1. Lógica de programación: salto y condicionales

**Ruta:** `ConsoleApp3/NexusGUI/Gameplay/GameSurface.Interfaz.cs`  
**Clase y método:** `GameSurface.OnKeyDown`  
**Líneas:** 223–231

```csharp
                case Keys.Space:
                    if (PuedeMoverse && !saltoPulsado && !bloquearSaltoHastaSoltar)
                    {
                        saltoPulsado = true;
                        SolicitarSalto();
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
```

El manejador procesa la tecla Espacio. La condición comprueba que el personaje pueda moverse y que la pulsación no esté ya registrada ni bloqueada hasta soltar la tecla. Si se cumplen las condiciones, registra la pulsación y solicita el salto. Después marca el evento como atendido y evita que la tecla produzca el comportamiento predeterminado del control.

La solicitud se integra con el buffer y el tiempo de coyote en `GameSurface.JugadorFisica.cs`, método `IntentarConsumirSaltoEnBuffer`, líneas 29–39. Allí, una condición verifica `tiempoSaltoEnBuffer`, `enSuelo` y `tiempoCoyoteRestante`; si el salto puede consumirse, se asigna `ImpulsoSalto` a `velocidadY` y se reinician los temporizadores. Es una referencia complementaria, no un segundo fragmento principal.

El fragmento principal usa variables/estado (`PuedeMoverse`, `saltoPulsado`, `bloquearSaltoHastaSoltar`) y muestra condicionales. No contiene un ciclo ni declaraciones de variables locales. El ciclo está implementado en `GameSurface.JugadorFisica.cs`, método `ActualizarFisica`, líneas 102–114, donde `foreach` recorre `PlataformasActivas` para evaluar aterrizajes. Se cita como complemento textual para mantener exactamente cinco fragmentos principales; no se reproduce su código aquí.

## 2. Arreglos: plataformas de la ciudad

**Ruta:** `ConsoleApp3/NexusGUI/Gameplay/GameSurface.DatosMapas.cs`  
**Clase y miembro:** `GameSurface.plataformasCiudad`  
**Líneas:** 22–40

```csharp
    private readonly RectangleF[] plataformasCiudad =
    {
        new(0f, 612f, 740f, 108f),
        new(900f, 612f, 620f, 108f),
        new(1660f, 612f, 740f, 108f),
        new(2580f, 612f, 1020f, 108f),
        new(440f, 520f, 220f, 22f),
        new(730f, 445f, 200f, 22f),
        new(1060f, 520f, 190f, 22f),
        new(1280f, 450f, 190f, 22f),
        new(1430f, 520f, 200f, 22f),
        new(1610f, 510f, 190f, 22f),
        new(1800f, 440f, 200f, 22f),
        new(2070f, 520f, 190f, 22f),
        new(2320f, 520f, 280f, 22f),
        new(2630f, 520f, 200f, 22f),
        new(2860f, 450f, 190f, 22f),
        new(3090f, 520f, 200f, 22f)
    };
```

El arreglo contiene rectángulos (`RectangleF`) que describen las plataformas de la ciudad mediante posición y dimensiones. La colección permite recorrer y consultar la geometría del nivel para dibujarla y resolver las interacciones espaciales. Es relevante porque define el terreno y los puntos de apoyo que estructuran la exploración y los saltos.

## 3. POO: herencia y responsabilidades de `GameSurface`

**Ruta:** `ConsoleApp3/NexusGUI/Gameplay/GameSurface.cs`  
**Clase:** declaración de `GameSurface`  
**Línea:** 10

```csharp
    public sealed partial class GameSurface : Control
```

En `GameSurface.Renderizado.cs`, `GameSurface.OnPaint` sobrescribe el dibujo heredado, limpia el fondo, calcula escala y márgenes y delega la escena a `DibujarEscena` (líneas 12–29). Esta es una referencia complementaria textual; no se reproduce como un segundo fragmento principal. `partial` permite distribuir la misma clase entre archivos, no crea clases distintas. `GameSurface` concentra la superficie de juego y coordina la presentación de la escena.

## 4. Windows Forms: eventos de gestión de partidas

**Ruta:** `ConsoleApp3/NexusGUI/Database/SaveRecordsForm.cs`  
**Clase y método:** constructor `SaveRecordsForm.SaveRecordsForm`  
**Líneas:** 80–89

```csharp
        listaPartidas.DrawItem += DibujarPartida;
        listaPartidas.SelectedIndexChanged += (_, _) => ActualizarSeleccion();
        botonGuardar.Click += (_, _) => GuardarPartida();
        botonCargar.Click += (_, _) => CargarPartidaSeleccionada();
        botonEliminar.Click += (_, _) => EliminarPartida();
        botonNueva.Click += (_, _) => PrepararNuevaPartida();
        botonActualizar.Click += (_, _) => CargarPartidas(selectedId);
        nombrePartida.TextChanged += (_, _) => ActualizarEstadoBotones();
        KeyDown += ManejarTeclas;
        Shown += (_, _) => CargarPartidas(null);
```

El constructor suscribe manejadores a eventos de los controles. Por ejemplo, `Click` llama las operaciones de guardar, cargar o eliminar; `SelectedIndexChanged` actualiza la selección; y `Shown` carga las partidas cuando aparece el formulario. Este patrón conecta las acciones de la interfaz con la lógica de gestión de guardados.

## 5. C# y SQL Server: consultas parametrizadas

**Ruta:** `ConsoleApp3/NexusGUI/Database/SaveRecordsRepository.cs`  
**Clase y método:** `SaveRecordsRepository.Save`  
**Líneas:** 59–72

```csharp
            if (selectedId.HasValue)
            {
                command.CommandText = "UPDATE dbo.RegistrosPartida SET Nombre=@nombre, Mapa=@mapa, Integridad=@integridad, PosicionX=@x, PosicionY=@y, FechaGuardado=SYSUTCDATETIME() WHERE RegistroId=@id;";
                command.Parameters.Add("@id", SqlDbType.Int).Value = selectedId.Value;
            }
            else
            {
                command.CommandText = "INSERT INTO dbo.RegistrosPartida (Nombre, Mapa, Integridad, PosicionX, PosicionY) VALUES (@nombre, @mapa, @integridad, @x, @y); SELECT CONVERT(int, SCOPE_IDENTITY());";
            }
            command.Parameters.Add("@nombre", SqlDbType.NVarChar, 60).Value = nombre;
            command.Parameters.Add("@mapa", SqlDbType.NVarChar, 30).Value = snapshot.Map;
            command.Parameters.Add("@integridad", SqlDbType.Int).Value = snapshot.Integrity;
            command.Parameters.Add("@x", SqlDbType.Real).Value = snapshot.PositionX;
            command.Parameters.Add("@y", SqlDbType.Real).Value = snapshot.PositionY;
```

El método elige entre actualizar el registro indicado por `selectedId` o insertar uno nuevo. Los datos se asignan mediante parámetros con tipos SQL definidos, en vez de concatenarse dentro de la consulta. Esto separa instrucciones y valores y permite guardar nombre, mapa, integridad y coordenadas. El repositorio también administra la conexión y la transacción en el método completo.

## Estado de las funcionalidades y alcance

**Implementado en el commit analizado:** entrada de salto con condiciones de control; buffer y tiempo de coyote; plataformas de ciudad representadas en un arreglo; superficie WinForms derivada de `Control` con dibujo sobrescrito; eventos para gestionar partidas; y guardado/actualización SQL con parámetros y transacción.

**Mejora pendiente identificada:** la persistencia no reconstruye el estado completo del videojuego. En el fragmento del repositorio se guardan el nombre, mapa, integridad y posición del personaje, además de la fecha de guardado. Eso no constituye por sí solo una instantánea completa del mundo ni demuestra la restauración de todos los estados transitorios o de progreso de la partida. Ampliar ese modelo requeriría definir qué estado adicional debe persistirse y cómo restaurarlo de forma coherente.

Este documento evalúa únicamente los cinco fragmentos indicados; no afirma una validación de compilación o ejecución.

---

# Misión 02 — Database Assessment

## Paso 2.1 — Auditoría técnica

**Versión analizada:** commit `ff52a5c65c01c70afcb1b9b9d7f457eb6d5945e7` de `develop-noctryx`.  
**Alcance:** análisis estático del script y del código presente en ese commit. No se ejecutó SQL ni se conectó a una instancia durante esta auditoría.

## Motor, conexión y base de datos

El repositorio usa SQL Server mediante `Microsoft.Data.SqlClient`. En `ConsoleApp3/NexusGUI/Database/SaveRecordsRepository.cs:14–23`, `DataSource` usa la variable de entorno `NOCTRYX_LOCALDB_SERVER` o, si no está definida, `(localdb)\MSSQLLocalDB`. `InitialCatalog` es `NOCTRYX_H4`; la autenticación es integrada de Windows (`IntegratedSecurity = true`). La conexión configura `Encrypt = true`, pero `TrustServerCertificate = true` omite la validación del certificado presentado por el servidor; también establece un timeout de cuatro segundos.

El script `sql/crear_base_noctryx_h4.sql:3–8` crea `NOCTRYX_H4` solo si no existe y luego la selecciona. Es una definición del código de instalación, no una consulta del estado de una instancia real.

## Tabla y restricciones definidas

El script define una tabla: `dbo.RegistrosPartida` (`sql/crear_base_noctryx_h4.sql:10–24`).

| Columna | Tipo | Regla definida |
|---|---|---|
| `RegistroId` | `INT IDENTITY(1,1)` | `NOT NULL`, clave primaria `PK_RegistrosPartida` |
| `Nombre` | `NVARCHAR(60)` | `NOT NULL` |
| `Mapa` | `NVARCHAR(30)` | `NOT NULL`; `CHECK` restringido a los dos mapas del juego |
| `Integridad` | `INT` | `NOT NULL`; `CHECK` de 0 a 100 |
| `PosicionX`, `PosicionY` | `REAL` | Permiten `NULL` |
| `FechaGuardado` | `DATETIME2(0)` | `NOT NULL`; default `SYSUTCDATETIME()` |

No se definen claves foráneas ni unicidad para `Nombre`. El script agrega las columnas de posición si faltan (`:27–31`), pero no reconcilia todas las diferencias posibles en una tabla preexistente.

## Operaciones CRUD

La matriz refleja el código de `ConsoleApp3/NexusGUI/Database/SaveRecordsRepository.cs`:

| Tabla | Create | Read | Update | Delete |
|---|---|---|---|---|
| `dbo.RegistrosPartida` | **Implementado:** `Save`, `INSERT`, líneas 50–85 y 64–76 | **Implementado:** `GetAll`, `SELECT`, líneas 25–48 | **Implementado:** `Save`, `UPDATE`, líneas 50–85 y 59–63 | **Implementado:** `Delete`, `DELETE`, líneas 87–105 |

Las operaciones de escritura parametrizan los valores y usan transacciones. `SaveRecordsForm.cs:283–319`, `:321–338` y `:340–361` conecta guardar, cargar y eliminar con el repositorio; la consulta de la lista se invoca en `:212–246`. El script solo define esta tabla, por lo que otras tablas no aplican a esta matriz.

## Datos guardados y recuperados

`GameProgressSnapshot.cs:3` modela cuatro valores: mapa, posición X, posición Y e integridad. El nombre se proporciona en el formulario. El repositorio inserta o actualiza esos campos; `FechaGuardado` se completa con el valor predeterminado en una inserción y se renueva en una actualización. `GetAll` lee identificador, nombre, mapa, integridad, coordenadas y fecha (`SaveRecordsRepository.cs:25–48`) para mostrar las partidas.

`GameSurface.Persistencia.cs:12–20` captura mapa, posición e integridad. `:22–60` valida el mapa, integridad y límites numéricos de la posición, y restaura esos valores, la cámara y algunos estados de control. La partida se marca como cargable solo si ambas coordenadas existen (`SavedGameRecord.Cargable`, `SaveRecordsRepository.cs:6–10`).

La persistencia **no reconstruye el estado completo del videojuego**. El esquema y el snapshot no incluyen estados individuales de enemigos, progreso narrativo u objetivos, ni estados temporales de combate, movimiento o animación. Tampoco se guarda la velocidad del jugador. Esos datos no pueden restaurarse desde el snapshot actual.

## Riesgos y mejoras pendientes

- `Save` no comprueba filas afectadas por el `UPDATE`; un identificador obsoleto podría no actualizar ningún registro y aun así finalizar la transacción. `Delete` tampoco comprueba el resultado de `ExecuteNonQuery`.
- La restauración comprueba límites numéricos, pero no confirma que la posición caiga en una zona segura o sobre una plataforma.
- La instalación idempotente agrega las columnas de posición faltantes, pero una base existente con otras diferencias puede conservar un esquema incompatible.
- Si se requiere continuar una partida con el estado completo del mundo, habrá que ampliar el modelo de guardado y definir cómo capturar y restaurar esos estados.

## Implementación frente a verificación

**Confirmado en el código del commit:** definición de conexión, script de una tabla con restricciones, operaciones CRUD, parámetros SQL, transacciones, captura y restauración del snapshot descrito.

**Pruebas reales en esta auditoría:** ninguna. No se ejecutó el script, no se abrió una conexión ni se probó el ciclo de guardado/cierre/carga. Por ello, el análisis confirma presencia de implementación, no funcionamiento en una instancia activa.

**Evidencias pendientes según la documentación H4 incluida en el commit:** `Docs/H4-guia-ejecucion.md:61` afirma que se hicieron comprobaciones manuales, pero esta auditoría no las repitió ni verificó de manera independiente. La misma guía señala en `:63–68` que no hay registro verificable de ActivityWatch y que faltan capturas propias de SELECT, INSERT, UPDATE, DELETE, validaciones, recuperación tras desconexión, rama de pruebas y Release. Las imágenes bajo `docs/evidencias` se identifican como bocetos conceptuales de NEXUS V2.0, no como capturas de NOCTRYX ejecutándose.

---

# Misión 03 — Infrastructure Request

## Evaluación de infraestructura propuesta

**Código de referencia:** commit `ff52a5c65c01c70afcb1b9b9d7f457eb6d5945e7` de `develop-noctryx`.  
**Estado:** esta infraestructura es una propuesta y no está implementada. Los recursos son estimaciones preliminares; deben validarse con carga, número de clientes y capacidad real del host Proxmox.

### Infraestructura actual y destino propuesto

En el commit analizado, `SaveRecordsRepository.cs:14–23` conecta con `(localdb)\MSSQLLocalDB` salvo que la variable `NOCTRYX_LOCALDB_SERVER` especifique otro destino. La base configurada es `NOCTRYX_H4`, con autenticación integrada de Windows. LocalDB es una instancia local asociada al usuario y no es un servicio compartido de red.

La propuesta es una VM única sobre Proxmox VE, con Windows Server 2022 y SQL Server 2022 Express como servicio central. NOCTRYX seguiría ejecutándose en los equipos Windows Forms de los usuarios y accedería a SQL por una red privada. No hay evidencia en el repositorio de que esa VM, servidor o red existan.

### Componentes y dimensionamiento preliminar

- **Proxmox VE:** hipervisor y almacenamiento para la VM; el host debe conservar recursos para el propio Proxmox además de los asignados al invitado. La guía oficial recomienda dimensionar memoria de host y huéspedes por separado y favorece almacenamiento rápido, como SSD. [Proxmox VE Administration Guide](https://pve.proxmox.com/pve-docs/pve-admin-guide.pdf)
- **VM:** 2 vCPU, 6 GB RAM recomendados para margen operativo; 4 GB es una alternativa ajustada para baja concurrencia. 60 GB SSD se estiman suficientes para un entorno pequeño si se controla el crecimiento y los backups se guardan fuera de la VM. Estos valores no sustituyen pruebas de carga.
- **Sistema operativo:** Windows Server 2022. SQL Server 2022 Express figura como compatible. Para administración gráfica puede utilizarse Desktop Experience; Server Core reduce la carga si el equipo puede administrarlo así. Microsoft indica 4 GB recomendados para Windows Server con Desktop Experience y 32 GB como mínimo absoluto de partición de sistema. [Requisitos de Windows Server](https://learn.microsoft.com/en-us/windows-server/get-started/hardware-requirements)
- **Base de datos:** SQL Server 2022 Express, componente Database Engine. El límite de Express es 4 cores por instancia, 1.410 MB de buffer pool y 10 GB de tamaño relacional máximo por base, suficiente inicialmente para el esquema pequeño observado. [Requisitos y compatibilidad SQL Server 2022](https://learn.microsoft.com/en-us/sql/sql-server/install/hardware-and-software-requirements-for-installing-sql-server-2022?view=sql-server-ver17) · [Límites por edición](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2022/)
- **Administración:** SQL Server Configuration Manager para red y certificado. SSMS puede residir en una estación administrativa; no es requisito de ejecución para el juego. La aplicación cliente requiere Windows y .NET 10 Desktop Runtime si se distribuye dependiente del framework.

### Conectividad, autenticación y seguridad

Habilitar TCP/IP en SQL Server y asignar DNS/IP estable. Configurar puerto TCP fijo —1433 o uno aprobado por la red— y permitirlo en el firewall únicamente desde las direcciones de clientes autorizados. En una instancia Express nombrada los puertos pueden ser dinámicos; un puerto fijo permite evitar depender del servicio SQL Server Browser/UDP 1434. No exponer el puerto SQL directamente a Internet; usar VLAN, VPN o red privada con reglas explícitas. [Firewall para Database Engine](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/configure-a-windows-firewall-for-database-engine-access?view=sql-server-ver17)

La cadena actual usa `IntegratedSecurity = true`, por lo que Windows Authentication es la vía natural si los clientes y servidor están en el mismo dominio o dominios confiables y las cuentas reciben permisos en SQL Server. Para Kerberos se requiere dominio confiable y SPN registrado. Si los clientes están en grupo de trabajo, debe resolverse la identidad antes de desplegar; SQL Authentication es una alternativa, con secreto protegido fuera del código y permiso mínimo sobre `dbo.RegistrosPartida`. [Requisitos de SPN/Kerberos](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/register-a-service-principal-name-for-kerberos-connections)

El código actual tiene `Encrypt = true` y `TrustServerCertificate = true`. Para uso centralizado debe instalarse un certificado TLS confiable y validarlo en el cliente (`TrustServerCertificate = false`); confiar ciegamente en el certificado cifra el canal pero no valida la identidad del servidor. [Opciones de cifrado en SqlClient](https://learn.microsoft.com/en-us/sql/connect/ado-net/connection-options?view=sql-server-ver17)

### Migración desde LocalDB

1. Instalar el Database Engine y crear `NOCTRYX_H4` en el servidor con `sql/crear_base_noctryx_h4.sql`, ejecutado por una cuenta administrativa.
2. Crear login/usuario y rol de aplicación con solo los permisos CRUD necesarios; el script actual no provisiona esos permisos.
3. Configurar `NOCTRYX_LOCALDB_SERVER` en cada cliente antes de iniciar el programa, con el endpoint remoto, por ejemplo `tcp:sql-noctryx,1433`. El código ya usa esta variable como `DataSource`, pero conserva base, autenticación integrada, cifrado y timeout de cuatro segundos.
4. Ajustar la cadena según el modelo de identidad y certificado; para SQL Authentication habría que incorporar un mecanismo seguro de credenciales. Probar la conexión desde cada tipo de cliente y comprobar altas, consultas, actualizaciones y eliminaciones.
5. Mantener los datos existentes mediante un proceso planificado de backup/restore o exportación/importación; la VM propuesta no los migra automáticamente.

### Respaldos y requisitos pendientes

SQL Server Express no incluye SQL Server Agent. Los respaldos programados deben ejecutarse con una alternativa como Windows Task Scheduler y `sqlcmd`, y guardarse fuera del disco único de la VM; también debe probarse la restauración. [Programar respaldos para SQL Server Express](https://learn.microsoft.com/en-us/troubleshoot/sql/admin/schedule-automate-backup-database)

Pendiente antes de considerar despliegue: verificar derechos/licencias de Windows Server y capacidad del host; definir VLAN/VPN, DNS/IP, puerto y certificados; decidir dominio/Windows Authentication o SQL Authentication; crear permisos de mínimo privilegio; ejecutar y validar el script; definir migración de datos y estrategia de backup/restore; medir latencia y concurrencia; y probar desconexiones y recuperación. La VM única sería un punto único de falla y no proporciona alta disponibilidad por sí sola.

**Conclusión:** la propuesta es viable como servicio pequeño de baja concurrencia, con 6 GB como recomendación preliminar y 4 GB como opción limitada. Su viabilidad final depende de la red, identidad, certificados, capacidad física y pruebas operativas; no se afirma que exista una instalación configurada.

---

# Evidencias de NOCTRYX Bootcamp 2026

## Capturas

Las nueve capturas se conservaron como archivos PNG. Las dos fuentes con sufijo duplicado `.webp.png` se copiaron con extensión `.png`, de acuerdo con su firma real; los originales en `Evidencias_Work` no se modificaron.

Por privacidad, la copia de `01_Compilacion_Release.png` oculta los prefijos de las rutas locales personales que aparecían en la consola y en el prompt. El original se conserva sin cambios fuera del repositorio. La redacción no cubre el resultado de compilación: `Compilación correcto con 25 advertencias`.

1. [Compilación Release y advertencias](Docs/evidencias/bootcamp-2026/01_Compilacion_Release.png)
2. [Menú principal](Docs/evidencias/bootcamp-2026/02_Menu_Principal.png)
3. [Mapa 01](Docs/evidencias/bootcamp-2026/03_Mapa_01.png)
4. [Mapa 02](Docs/evidencias/bootcamp-2026/04_Mapa_02.png)
5. [Combate](Docs/evidencias/bootcamp-2026/05_Combate.png)
6. [SQL: creación y lectura](Docs/evidencias/bootcamp-2026/06_SQL_Create_Read.png)
7. [SQL: actualización](Docs/evidencias/bootcamp-2026/07_SQL_Update.png)
8. [Recuperación de progreso](Docs/evidencias/bootcamp-2026/08_SQL_Recuperacion.png)
9. [SQL: eliminación](Docs/evidencias/bootcamp-2026/09_SQL_Delete.png)

## Pruebas manuales posteriores

Este registro corresponde a las pruebas manuales reportadas para el **06/12/2026**, sobre el commit `ff52a5c` en el entorno de pruebas `NOCTRYX-BOOTCAMP-TEST`. No forma parte de la auditoría estática original de las misiones 01–03 y no se repitieron aquí.

- **Compilación Release desde PowerShell:** exitosa, con 25 advertencias. La captura 01 muestra el resultado. También deja visible `NU1105` en la lista de errores de Visual Studio; ese problema de Visual Studio continúa pendiente y no invalida por sí solo el resultado de la compilación por PowerShell.
- **Jugabilidad:** 7/7 pruebas reportadas.
- **CRUD:** 4/4 pruebas reportadas.
- **Persistencia tras reiniciar:** el progreso se recuperó después de cerrar y volver a ejecutar; resultado confirmado por el desarrollador. La persistencia sigue siendo parcial y solo restaura los campos descritos en la Misión 02.
- **Validación general:** 9/9 pruebas planificadas reportadas. No se infiere un desglose adicional a partir de este total.

## Hallazgos que siguen pendientes

- Error `NU1105` de Visual Studio y las 25 advertencias observadas en la compilación Release.
- Persistencia parcial: no reconstruye el estado completo del mundo y de sus entidades.
- Infraestructura SQL remota no implementada; el servidor Proxmox/Windows Server/SQL Express descrito en la Misión 03 es solo una propuesta.
- No existe evidencia verificable de ActivityWatch, según la documentación H4 revisada anteriormente.

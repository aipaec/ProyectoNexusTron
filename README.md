# NOCTRYX: SYSTEM COLLAPSE — Release Candidate 1

Prototipo académico de plataformas 2D para Windows, creado con C#, .NET 10, Windows Forms y GDI+. ECHO-0 recorre la Ciudad en colapso y la Realidad hostil, combate Centinelas y Anomalías, y busca recuperar una señal al otro lado de una grieta dimensional.

## Funcionalidades

- Cinemática de arranque, menú principal y secuencia narrativa.
- Dos mapas, plataformas, transición dimensional y final de demo.
- Movimiento, salto, vida, ataque, enemigos, pausa, derrota y reinicio.
- Registros narrativos y gestión de partidas guardadas.
- SQL Server Express LocalDB con operaciones de consulta, creación, actualización, carga y eliminación.

La persistencia actual recupera mapa, posición e integridad; no reconstruye todos los estados del mundo. RC1 mantiene advertencias de nulabilidad y NU1105 en Visual Studio sigue pendiente de verificación en el IDE.

## Inicio rápido

Consulta la [Guía de instalación y pruebas externas RC1](Docs/RC1-guia-pruebas-externas.md) para requisitos, configuración de LocalDB, creación de `NOCTRYX_H4`, comandos de compilación, controles, prueba CRUD y solución de errores frecuentes.

La solución está en `ConsoleApp3/ConsoleApp3/ConsoleApp3.slnx`; el proyecto ejecutable es `ConsoleApp3/NexusGUI/NexusGUI.csproj`.

No se distribuye música comercial o de terceros. El juego puede iniciarse sin los archivos musicales opcionales.
## Paquete autocontenido RC1

La publicación `win-x64` incluye el runtime .NET 10 y se ejecuta en Windows x64 sin instalar .NET Desktop Runtime. La persistencia requiere SQL Server Express LocalDB y la base `NOCTRYX_H4` creada con el script indicado en la guía. El paquete no incluye música de terceros ni archivos personales.

> Este `README.md` describe NOCTRYX RC1. El archivo raíz `README` sin extensión se conserva como documentación histórica del proyecto NEXUS.
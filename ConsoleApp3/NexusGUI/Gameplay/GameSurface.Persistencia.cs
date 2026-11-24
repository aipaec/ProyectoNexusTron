using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NexusGUI.Database;

namespace NexusGUI.Gameplay
{
    public sealed partial class GameSurface
    {
        public GameProgressSnapshot CapturarProgreso()
        {
            if (derrotado || demoCompletada || transicionMapaEnCurso || integridadJugador <= 0)
                throw new InvalidOperationException("Solo se puede guardar durante una partida activa o en pausa.");

            return new GameProgressSnapshot(
                mapaActual == MapaActivo.CiudadEnColapso ? "CIUDAD EN COLAPSO" : "REALIDAD HOSTIL",
                jugadorX, jugadorY, integridadJugador);
        }

        public bool RestaurarProgreso(GameProgressSnapshot snapshot, out string error)
        {
            MapaActivo nuevoMapa;
            if (snapshot.Map == "CIUDAD EN COLAPSO") nuevoMapa = MapaActivo.CiudadEnColapso;
            else if (snapshot.Map == "REALIDAD HOSTIL") nuevoMapa = MapaActivo.RealidadHostil;
            else { error = "El mapa guardado no es válido."; return false; }

            float ancho = nuevoMapa == MapaActivo.CiudadEnColapso ? AnchoNivel : AnchoMapaRealidadHostil;
            if (snapshot.Integrity is < 1 or > IntegridadMaximaJugador ||
                !float.IsFinite(snapshot.PositionX) || !float.IsFinite(snapshot.PositionY) ||
                snapshot.PositionX < 0f || snapshot.PositionX > ancho - AnchoJugador ||
                snapshot.PositionY < 0f || snapshot.PositionY > AltoVista - AltoJugador)
            { error = "La posición o integridad guardada está fuera de los límites permitidos."; return false; }

            mapaActual = nuevoMapa;
            jugadorX = snapshot.PositionX;
            jugadorY = snapshot.PositionY;
            integridadJugador = snapshot.Integrity;
            velocidadY = 0f;
            enSuelo = false;
            camaraX = Math.Clamp(jugadorX + AnchoJugador / 2f - AnchoVista * 0.42f, 0f, ancho - AnchoVista);
            transicionMapaEnCurso = false;
            transicionMapaRealizada = nuevoMapa == MapaActivo.RealidadHostil;
            tiempoTransicionMapa = 0f;
            derrotado = false;
            demoCompletada = false;
            invulnerabilidadRestante = 0f;
            ataqueActivoRestante = 0f;
            reutilizacionAtaqueRestante = 0f;
            ataqueImpactoResuelto = false;
            LimpiarTeclasDeJuego();
            estadoInterfaz = EstadoInterfaz.Jugando;
            acumulador = 0d;
            reloj.Restart();
            MusicaMenuSolicitada?.Invoke(false);
            NotificarMusicaMapaActual();
            Invalidate();
            error = string.Empty;
            return true;
        }

    }
}

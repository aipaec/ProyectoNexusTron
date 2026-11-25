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
        private void ActualizarCombate(float delta)
        {
            invulnerabilidadRestante = Math.Max(0f, invulnerabilidadRestante - delta);
            ataqueActivoRestante = Math.Max(0f, ataqueActivoRestante - delta);
            reutilizacionAtaqueRestante = Math.Max(0f, reutilizacionAtaqueRestante - delta);
        }

        private void IniciarAtaque()
        {
            if (derrotado || demoCompletada || reutilizacionAtaqueRestante > 0f)
                return;

            ataqueMirandoDerecha = mirandoDerecha;
            ataqueImpactoResuelto = false;
            ataqueActivoRestante = DuracionAtaque;
            reutilizacionAtaqueRestante = TiempoReutilizacionAtaque;
        }

        /// <summary>
        /// Aplica daño al jugador. Invulnerabilidad evita más de un impacto por ventana temporal.
        /// Los sistemas de enemigos futuros pueden llamar a este método desde el hilo de UI.
        /// </summary>

        internal void RecibirDano(int cantidad)
        {
            if (cantidad <= 0 || derrotado || demoCompletada || invulnerabilidadRestante > 0f)
                return;

            integridadJugador = Math.Max(0, integridadJugador - cantidad);
            invulnerabilidadRestante = DuracionInvulnerabilidad;

            if (integridadJugador == 0)
            {
                derrotado = true;
                izquierdaPulsada = false;
                derechaPulsada = false;
                saltoPulsado = false;
                teclaAtaquePulsada = false;
                ataqueActivoRestante = 0f;
                velocidadY = 0f;
                ecoEnZonaGrieta = false;
                RestablecerTemporizadoresSalto();
            }
        }

        private RectangleF ObtenerZonaAtaque()
        {
            float x = ataqueMirandoDerecha
                ? jugadorX + AnchoJugador - 3f
                : jugadorX - AlcanceAtaque + 3f;
            return new RectangleF(x, jugadorY + 18f, AlcanceAtaque, 42f);
        }

        /// <summary>
        /// Registra como máximo un impacto por ataque cuando el objetivo cruza el alcance frontal.
        /// </summary>

        internal bool IntentarRegistrarImpactoAtaque(RectangleF limitesObjetivo)
        {
            if (ataqueActivoRestante <= 0f || ataqueImpactoResuelto || derrotado || demoCompletada)
                return false;

            if (!ObtenerZonaAtaque().IntersectsWith(limitesObjetivo))
                return false;

            ataqueImpactoResuelto = true;
            return true;
        }

        private void DibujarAtaqueJugador(Graphics g)
        {
            if (ataqueActivoRestante <= 0f)
                return;

            RectangleF zona = ObtenerZonaAtaque();
            float direccion = ataqueMirandoDerecha ? 1f : -1f;
            float progreso = 1f - ataqueActivoRestante / DuracionAtaque;
            float inicioX = ataqueMirandoDerecha ? zona.Left : zona.Right;
            float finX = inicioX + direccion * zona.Width * (0.68f + progreso * 0.32f);
            float inicioY = jugadorY + 47f;
            float controlUnoX = inicioX + direccion * zona.Width * 0.28f;
            float controlDosX = inicioX + direccion * zona.Width * 0.72f;
            float controlUnoY = inicioY + 9f - progreso * 4f;
            float controlDosY = inicioY - 21f - progreso * 7f;
            float finY = inicioY - 13f + progreso * 5f;

            g.DrawBezier(ataqueHaloPen, inicioX, inicioY,
                controlUnoX, controlUnoY, controlDosX, controlDosY, finX, finY);
            g.DrawBezier(ataqueCianPen, inicioX, inicioY,
                controlUnoX, controlUnoY, controlDosX, controlDosY, finX, finY);
        }
    }
}

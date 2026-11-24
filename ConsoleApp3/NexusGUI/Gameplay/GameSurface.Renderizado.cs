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
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(Color.FromArgb(7, 10, 22));

            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            float escala = Math.Min(ClientSize.Width / AnchoVista, ClientSize.Height / AltoVista);
            float margenX = (ClientSize.Width - AnchoVista * escala) / 2f;
            float margenY = (ClientSize.Height - AltoVista * escala) / 2f;

            var estado = e.Graphics.Save();
            e.Graphics.TranslateTransform(margenX, margenY);
            e.Graphics.ScaleTransform(escala, escala);
            DibujarEscena(e.Graphics);
            e.Graphics.Restore(estado);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                temporizador.Stop();
                temporizador.Tick -= Temporizador_Tick;
                temporizador.Dispose();
                reloj.Stop();

                fondoBrush.Dispose();
                atmosferaBrush.Dispose();
                neblinaBrush.Dispose();
                sombraBrush.Dispose();
                panelBrush.Dispose();
                metalBrush.Dispose();
                detalleBrush.Dispose();
                sueloBrush.Dispose();
                pisoInteriorBrush.Dispose();
                ruinaLejanaBrush.Dispose();
                arquitecturaMediaBrush.Dispose();
                edificioLejanoBrush.Dispose();
                fachadaMediaBrush.Dispose();
                fachadaOscuraBrush.Dispose();
                residuoCianBrush.Dispose();
                residuoVioletaBrush.Dispose();
                residuoBlancoBrush.Dispose();
                residuoAzulBrush.Dispose();
                residuoCianTenueBrush.Dispose();
                residuoVioletaTenueBrush.Dispose();
                filtracionCianBrush.Dispose();
                filtracionVioletaBrush.Dispose();
                realidadBrumaBrush.Dispose();
                realidadFondoBrush.Dispose();
                realidadEstructuraBrush.Dispose();
                realidadFragmentoBrush.Dispose();
                vacioRealidadBrush.Dispose();
                plataformaRealidadBrush.Dispose();
                caraRealidadBrush.Dispose();
                peligroRealidadBrush.Dispose();
                overlayTransicionBrush.Dispose();
                fragmentoCianPen.Dispose();
                fragmentoVioletaPen.Dispose();
                filtracionCianPen.Dispose();
                filtracionVioletaPen.Dispose();
                realidadCianPen.Dispose();
                realidadVioletaPen.Dispose();
                realidadBlancoPen.Dispose();
                distorsionTransicionPen.Dispose();
                bordePlataformaRealidadPen.Dispose();
                peligroRealidadPen.Dispose();
                haloGrietaMenuPen.Dispose();
                grietaMenuCianPen.Dispose();
                grietaMenuVioletaPen.Dispose();
                recorteRealidadGrieta.Dispose();
                obsidianaBrush.Dispose();
                armaduraBrush.Dispose();
                placaBrush.Dispose();
                cianBrush.Dispose();
                cianLuzBrush.Dispose();
                violetaBrush.Dispose();
                blancoBrush.Dispose();
                cianPen.Dispose();
                violetaPen.Dispose();
                tenuePen.Dispose();
                grietaPen.Dispose();
                fachadaPen.Dispose();
                ataqueHaloPen.Dispose();
                ataqueCianPen.Dispose();
                destelloCombatePen.Dispose();
                haloVioletaGrietaPen.Dispose();
                haloCianGrietaPen.Dispose();
                bordeVioletaGrietaPen.Dispose();
                bordeCianGrietaPen.Dispose();
                nucleoGrietaPen.Dispose();
                siluetaPen.Dispose();
                extremidadPen.Dispose();
                articulacionPen.Dispose();
                filoCianPen.Dispose();
                filoVioletaPen.Dispose();
                visorInteriorPen.Dispose();
                tituloFont.Dispose();
                hudFont.Dispose();
                identificadorFont.Dispose();
                finalFont.Dispose();
                tituloMenuFont.Dispose();
                subtituloMenuFont.Dispose();
                opcionMenuFont.Dispose();
                controlesMenuFont.Dispose();
                overlayMenuBrush.Dispose();
                rellenoBotonBrush.Dispose();
                rellenoBotonSeleccionadoBrush.Dispose();
            }

            base.Dispose(disposing);
        }

        private void DibujarEscena(Graphics g)
        {
            if (estadoInterfaz == EstadoInterfaz.MenuPrincipal)
            {
                DibujarMenuPrincipal(g);
                return;
            }
            if (estadoInterfaz == EstadoInterfaz.Controles)
            {
                DibujarMenuControles(g);
                return;
            }
            if (estadoInterfaz == EstadoInterfaz.Introduccion)
            {
                DibujarIntroduccion(g);
                return;
            }

            g.FillRectangle(fondoBrush, 0, 0, AnchoVista, AltoVista);
            if (mapaActual == MapaActivo.CiudadEnColapso)
                DibujarFondoTecnologico(g);
            else
                DibujarFondoRealidadHostil(g);

            var estadoMundo = g.Save();
            g.TranslateTransform(-camaraX, 0f);
            if (mapaActual == MapaActivo.CiudadEnColapso)
            {
                DibujarSuelo(g);
                DibujarPuerta(g);
            }
            else
            {
                DibujarPlataformasHostiles(g);
                DibujarPeligrosHostiles(g);
                DibujarObjetivoFinal(g);
            }
            DibujarEnemigos(g);
            DibujarJugador(g);
            DibujarAtaqueJugador(g);
            g.Restore(estadoMundo);

            DibujarTransicionDimensional(g);
            DibujarInterfaz(g);
        }

        private static void DibujarTextoCentrado(Graphics g, string texto, Font fuente,
            Brush color, float y)
        {
            SizeF medida = g.MeasureString(texto, fuente);
            g.DrawString(texto, fuente, color, (AnchoVista - medida.Width) * 0.5f, y);
        }
    }
}

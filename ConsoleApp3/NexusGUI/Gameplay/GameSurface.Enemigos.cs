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
        private void ActualizarEnemigos(float delta)
        {
            if (!PuedeMoverse)
                return;

            RectangleF limitesJugador = new(jugadorX, jugadorY, AnchoJugador, AltoJugador);
            float centroJugadorX = limitesJugador.Left + limitesJugador.Width * 0.5f;
            float centroJugadorY = limitesJugador.Top + limitesJugador.Height * 0.5f;

            foreach (Enemigo enemigo in EnemigosActivos)
            {
                enemigo.TiempoDestello = Math.Max(0f, enemigo.TiempoDestello - delta);

                if (!enemigo.Vivo)
                {
                    if (enemigo.TiempoDesintegracion > 0f)
                    {
                        enemigo.TiempoDesintegracion = Math.Max(0f,
                            enemigo.TiempoDesintegracion - delta);
                        enemigo.Fase += delta;
                    }
                    continue;
                }

                enemigo.Fase += delta;
                if (enemigo.Tipo == TipoEnemigo.Centinela)
                    ActualizarCentinela(enemigo, centroJugadorX, centroJugadorY, delta);
                else
                    ActualizarAnomalia(enemigo, centroJugadorX, centroJugadorY, delta);

                if (IntentarRegistrarImpactoAtaque(enemigo.Limites))
                    enemigo.RecibirDano(DanioAtaqueJugador);

                if (enemigo.Vivo && EnemigoAlcanzaJugador(enemigo, limitesJugador))
                {
                    int dano = enemigo.Tipo == TipoEnemigo.Centinela ? 15 : 10;
                    RecibirDano(dano);
                    if (derrotado)
                        return;
                }
            }

            if (mapaActual == MapaActivo.RealidadHostil)
            {
                RectangleF limitesActuales = new(jugadorX, jugadorY, AnchoJugador, AltoJugador);
                foreach (RectangleF peligro in peligrosRealidadHostil)
                {
                    if (limitesActuales.IntersectsWith(peligro))
                    {
                        RecibirDano(12);
                        break;
                    }
                }
            }
        }

        private static void ActualizarCentinela(Enemigo enemigo, float jugadorCentroX,
            float jugadorCentroY, float delta)
        {
            float enemigoCentroX = enemigo.X + enemigo.Ancho * 0.5f;
            float enemigoCentroY = enemigo.Y + enemigo.Alto * 0.5f;
            float diferenciaX = jugadorCentroX - enemigoCentroX;
            float diferenciaY = jugadorCentroY - enemigoCentroY;
            bool perseguir = Math.Abs(diferenciaY) <= 90f &&
                diferenciaX * diferenciaX + diferenciaY * diferenciaY <=
                    RadioDeteccionCentinela * RadioDeteccionCentinela;
            enemigo.EnAlerta = perseguir;

            if (perseguir && Math.Abs(diferenciaX) > 5f)
            {
                enemigo.Direccion = Math.Sign(diferenciaX);
                enemigo.X += enemigo.Direccion * 112f * delta;
            }
            else
            {
                float siguienteX = enemigo.X + enemigo.Direccion * 58f * delta;
                if (siguienteX < enemigo.LimiteIzquierdo ||
                    siguienteX + enemigo.Ancho > enemigo.LimiteDerecho)
                {
                    enemigo.Direccion *= -1f;
                    siguienteX = enemigo.X + enemigo.Direccion * 58f * delta;
                }

                enemigo.X = siguienteX;
            }

            enemigo.X = Math.Clamp(enemigo.X, enemigo.LimiteIzquierdo,
                enemigo.LimiteDerecho - enemigo.Ancho);
        }

        private void ActualizarAnomalia(Enemigo enemigo, float jugadorCentroX,
            float jugadorCentroY, float delta)
        {
            float centroX = enemigo.X + enemigo.Ancho * 0.5f;
            float centroY = enemigo.Y + enemigo.Alto * 0.5f;
            float diferenciaX = jugadorCentroX - centroX;
            float diferenciaY = jugadorCentroY - centroY;
            bool perseguir = diferenciaX * diferenciaX + diferenciaY * diferenciaY <= 430f * 430f;
            enemigo.EnAlerta = false;

            if (perseguir)
            {
                float vaivenX = (float)Math.Sin(enemigo.Fase * 2.1f) * 11f;
                float vaivenY = (float)Math.Sin(enemigo.Fase * 1.7f + 0.8f) * 9f;
                MoverHacia(ref centroX, jugadorCentroX + vaivenX, 92f * delta);
                MoverHacia(ref centroY, jugadorCentroY - 18f + vaivenY, 78f * delta);
                enemigo.X = centroX - enemigo.Ancho * 0.5f;
                enemigo.Y = centroY - enemigo.Alto * 0.5f;
            }
            else
            {
                enemigo.X = enemigo.PosicionInicialX
                    + (float)Math.Sin(enemigo.Fase * 0.43f) * 25f;
                enemigo.Y = enemigo.PosicionInicialY
                    + (float)Math.Sin(enemigo.Fase * 1.23f) * 22f
                    + (float)Math.Sin(enemigo.Fase * 0.61f + 1.2f) * 7f;
            }

            enemigo.X = Math.Clamp(enemigo.X, 0f, AnchoMapaActual - enemigo.Ancho);
            enemigo.Y = Math.Clamp(enemigo.Y, 115f, SueloY - enemigo.Alto - 10f);
        }

        private static void MoverHacia(ref float actual, float objetivo, float pasoMaximo)
        {
            actual += Math.Clamp(objetivo - actual, -pasoMaximo, pasoMaximo);
        }

        private static bool EnemigoAlcanzaJugador(Enemigo enemigo, RectangleF limitesJugador)
        {
            if (enemigo.Tipo == TipoEnemigo.Anomalia)
                return enemigo.Limites.IntersectsWith(limitesJugador);

            RectangleF zonaProximidad = limitesJugador;
            zonaProximidad.Inflate(14f, 3f);
            return enemigo.Limites.IntersectsWith(zonaProximidad);
        }

        private void DibujarEnemigos(Graphics g)
        {
            foreach (Enemigo enemigo in EnemigosActivos)
            {
                if (!enemigo.Vivo)
                {
                    if (enemigo.TiempoDesintegracion > 0f)
                        DibujarDesintegracionEnemigo(g, enemigo);
                    continue;
                }

                if (enemigo.Tipo == TipoEnemigo.Centinela)
                    DibujarCentinela(g, enemigo);
                else
                    DibujarAnomalia(g, enemigo);

                if (enemigo.TiempoDestello > 0f)
                {
                    float intensidad = enemigo.TiempoDestello / 0.14f;
                    destelloCombatePen.Color = Color.FromArgb(
                        (int)(90f + intensidad * 165f), 205, 245, 255);
                    g.DrawRectangle(destelloCombatePen, enemigo.X - 2f, enemigo.Y - 2f,
                        enemigo.Ancho + 4f, enemigo.Alto + 4f);
                }

                DibujarEstadoEnemigo(g, enemigo);
            }
        }

        private void DibujarDesintegracionEnemigo(Graphics g, Enemigo enemigo)
        {
            float progreso = 1f - enemigo.TiempoDesintegracion / 0.52f;
            float centroX = enemigo.X + enemigo.Ancho * 0.5f;
            float centroY = enemigo.Y + enemigo.Alto * 0.5f;

            for (int i = 0; i < 6; i++)
            {
                float angulo = i * (MathF.PI / 3f) + enemigo.Fase * 1.8f;
                float distancia = 4f + progreso * (15f + (i % 3) * 4f);
                float x = centroX + MathF.Cos(angulo) * distancia;
                float y = centroY + MathF.Sin(angulo) * distancia - progreso * 7f;
                float tamano = (4f + (i % 2) * 2f) * (1f - progreso * 0.35f);
                Brush particula = i % 3 == 0 ? residuoBlancoBrush
                    : i % 2 == 0 ? residuoCianBrush : residuoVioletaBrush;
                g.FillRectangle(particula, x - tamano * 0.5f, y - tamano * 0.5f,
                    tamano, tamano);
            }
        }

        private void DibujarCentinela(Graphics g, Enemigo enemigo)
        {
            float x = enemigo.X;
            float y = enemigo.Y;
            float ojoX = enemigo.Direccion >= 0f ? x + 28f : x + 12f;

            g.FillEllipse(sombraBrush, x + 2f, y + 44f, 42f, 8f);
            g.DrawLine(articulacionPen, x + 14f, y + 36f, x + 11f, y + 48f);
            g.DrawLine(articulacionPen, x + 32f, y + 36f, x + 35f, y + 48f);
            g.DrawLine(filoCianPen, x + 7f, y + 49f, x + 16f, y + 49f);
            g.DrawLine(filoCianPen, x + 30f, y + 49f, x + 39f, y + 49f);

            g.FillRectangle(obsidianaBrush, x + 7f, y + 13f, 32f, 27f);
            g.FillRectangle(metalBrush, x + 10f, y + 16f, 26f, 20f);
            g.DrawRectangle(articulacionPen, x + 7f, y + 13f, 32f, 27f);
            g.DrawLine(tenuePen, x + 12f, y + 28f, x + 34f, y + 28f);
            g.FillRectangle(panelBrush, x + 9f, y + 2f, 28f, 18f);
            g.DrawRectangle(articulacionPen, x + 9f, y + 2f, 28f, 18f);
            g.DrawLine(enemigo.EnAlerta ? violetaPen : filoCianPen,
                ojoX, y + 9f, ojoX + enemigo.Direccion * 5f, y + 9f);
            g.DrawLine(grietaPen, x + 22f, y - 3f, x + 22f, y + 2f);
            g.FillEllipse(enemigo.EnAlerta ? cianLuzBrush : violetaBrush,
                x + 20f, y - 6f, 5f, 5f);
            if (enemigo.EnAlerta)
                g.DrawEllipse(violetaPen, x + 17f, y - 9f, 11f, 11f);
            g.DrawLine(articulacionPen, x + 8f, y + 20f, x + 2f, y + 31f);
            g.DrawLine(articulacionPen, x + 38f, y + 20f, x + 44f, y + 31f);
        }

        private void DibujarAnomalia(Graphics g, Enemigo enemigo)
        {
            float centroX = enemigo.X + enemigo.Ancho * 0.5f;
            float centroY = enemigo.Y + enemigo.Alto * 0.5f;
            PointF[] forma = enemigo.Forma;
            forma[0] = new PointF(-14f, -5f);
            forma[1] = new PointF(-7f, -19f);
            forma[2] = new PointF(3f, -11f);
            forma[3] = new PointF(16f, -15f);
            forma[4] = new PointF(18f, 1f);
            forma[5] = new PointF(8f, 7f);
            forma[6] = new PointF(12f, 17f);
            forma[7] = new PointF(-8f, 13f);

            var estado = g.Save();
            g.TranslateTransform(centroX, centroY);
            g.RotateTransform((float)Math.Sin(enemigo.Fase * 0.7f) * 12f);
            g.FillEllipse(residuoVioletaBrush, -21f, -21f, 42f, 42f);
            g.FillPolygon(realidadFragmentoBrush, forma);
            g.DrawPolygon(realidadVioletaPen, forma);
            g.FillEllipse(cianLuzBrush, -4f, -4f, 8f, 8f);
            g.DrawLine(realidadBlancoPen, -9f, -2f, 1f, -12f);
            g.DrawLine(realidadCianPen, 5f, 5f, 13f, 1f);
            g.Restore(estado);
        }

        private void DibujarEstadoEnemigo(Graphics g, Enemigo enemigo)
        {
            string nombre = enemigo.Tipo == TipoEnemigo.Centinela ? "CENTINELA" : "ANOMALIA";
            Brush color = enemigo.Tipo == TipoEnemigo.Centinela ? cianBrush : violetaBrush;
            float centroX = enemigo.X + enemigo.Ancho * 0.5f;
            float yTexto = enemigo.Y - 28f;
            float anchoBarra = 48f;

            g.DrawString(nombre, identificadorFont, color, centroX - 36f, yTexto);
            g.FillRectangle(obsidianaBrush, centroX - anchoBarra * 0.5f, enemigo.Y - 13f,
                anchoBarra, 5f);
            float relleno = anchoBarra * enemigo.Integridad / enemigo.IntegridadMaxima;
            if (relleno > 0f)
                g.FillRectangle(color, centroX - anchoBarra * 0.5f, enemigo.Y - 13f,
                    relleno, 5f);
            g.DrawRectangle(tenuePen, centroX - anchoBarra * 0.5f, enemigo.Y - 13f,
                anchoBarra, 5f);
        }
    }
}

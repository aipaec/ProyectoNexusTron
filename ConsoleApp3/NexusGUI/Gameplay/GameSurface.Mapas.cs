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
        private void NotificarMusicaMapaActual() =>
            MusicaMapaSolicitada?.Invoke(mapaActual == MapaActivo.CiudadEnColapso ? 1 : 2);

        private void ActualizarInteraccionGrieta(float delta)
        {
            var limitesJugador = new RectangleF(jugadorX, jugadorY, AnchoJugador, AltoJugador);
            ecoEnZonaGrieta = !demoCompletada && limitesJugador.IntersectsWith(zonaInteraccionGrieta);

            float objetivoProximidad = ecoEnZonaGrieta ? 1f : 0f;
            float mezcla = Math.Min(1f, delta * 2.7f);
            factorProximidadGrieta += (objetivoProximidad - factorProximidadGrieta) * mezcla;

            switch (estadoTransicionGrieta)
            {
                case EstadoTransicionGrieta.Inactiva:
                    factorSecuenciaGrieta = 0f;
                    break;

                case EstadoTransicionGrieta.Activacion:
                    tiempoEtapaGrieta += delta;
                    factorSecuenciaGrieta = SuavizarProgreso(tiempoEtapaGrieta / 0.9f) * 0.26f;
                    if (tiempoEtapaGrieta >= 0.9f)
                    {
                        estadoTransicionGrieta = EstadoTransicionGrieta.Resonancia;
                        tiempoEtapaGrieta = 0f;
                    }
                    break;

                case EstadoTransicionGrieta.Resonancia:
                    tiempoEtapaGrieta += delta;
                    factorSecuenciaGrieta = 0.26f + SuavizarProgreso(tiempoEtapaGrieta / 1.8f) * 0.36f;
                    if (tiempoEtapaGrieta >= 1.8f)
                    {
                        estadoTransicionGrieta = EstadoTransicionGrieta.Convergencia;
                        tiempoEtapaGrieta = 0f;
                    }
                    break;

                case EstadoTransicionGrieta.Convergencia:
                    tiempoEtapaGrieta += delta;
                    factorSecuenciaGrieta = 0.62f + SuavizarProgreso(tiempoEtapaGrieta / 2.1f) * 0.38f;
                    if (tiempoEtapaGrieta >= 2.1f)
                    {
                        estadoTransicionGrieta = EstadoTransicionGrieta.Estabilizacion;
                        tiempoEtapaGrieta = 0f;
                        factorSecuenciaGrieta = 1f;
                    }
                    break;

                case EstadoTransicionGrieta.Estabilizacion:
                    factorSecuenciaGrieta = 1f;
                    if (mapaActual == MapaActivo.CiudadEnColapso && !transicionMapaRealizada)
                        IniciarTransicionMapa();
                    break;
            }

            respuestaVisualGrieta = Math.Max(factorSecuenciaGrieta, factorProximidadGrieta * 0.12f);
        }

        private void IniciarTransicionMapa()
        {
            if (mapaActual != MapaActivo.CiudadEnColapso || transicionMapaEnCurso || transicionMapaRealizada)
                return;

            transicionMapaEnCurso = true;
            tiempoTransicionMapa = 0f;
            izquierdaPulsada = false;
            derechaPulsada = false;
            saltoPulsado = false;
            teclaAtaquePulsada = false;
            velocidadY = 0f;
            RestablecerTemporizadoresSalto();
            ataqueActivoRestante = 0f;
            reloj.Restart();
        }

        private void ActualizarTransicionMapa(float delta)
        {
            if (!transicionMapaEnCurso)
                return;

            tiempoTransicionMapa += delta;
            if (!transicionMapaRealizada && tiempoTransicionMapa >= 0.65f)
            {
                transicionMapaRealizada = true;
                mapaActual = MapaActivo.RealidadHostil;
                NotificarMusicaMapaActual();
                jugadorX = 80f;
                jugadorY = plataformasRealidadHostil[0].Top - AltoJugador;
                velocidadY = 0f;
                enSuelo = true;
                camaraX = 0f;
                mirandoDerecha = true;
                mezclaFrontal = 1f;
                teclaInteraccionPulsada = false;
                ataqueActivoRestante = 0f;
                reutilizacionAtaqueRestante = 0f;
                ataqueImpactoResuelto = false;
                ecoEnZonaGrieta = false;
                ecoEnZonaObjetivo = false;
                ecoEnZonaRegistro = false;
                estadoTransicionGrieta = EstadoTransicionGrieta.Inactiva;
                tiempoEtapaGrieta = 0f;
                factorProximidadGrieta = 0f;
                factorSecuenciaGrieta = 0f;
                respuestaVisualGrieta = 0f;
                foreach (Enemigo enemigo in enemigosRealidadHostil)
                    enemigo.Reiniciar();
                acumulador = 0d;
                reloj.Restart();
            }

            if (tiempoTransicionMapa >= 1.3f)
            {
                transicionMapaEnCurso = false;
                tiempoTransicionMapa = 0f;
                reloj.Restart();
            }
        }

        private void CompletarDemo()
        {
            demoCompletada = true;
            izquierdaPulsada = false;
            derechaPulsada = false;
            saltoPulsado = false;
            teclaAtaquePulsada = false;
            velocidadY = 0f;
            ataqueActivoRestante = 0f;
            reutilizacionAtaqueRestante = 0f;
            enSuelo = true;
        }

        private void MostrarRegistroNarrativo(MapaActivo mapa)
        {
            if (mapa == MapaActivo.CiudadEnColapso)
            {
                if (registroCiudadLeido)
                    return;
                registroCiudadLeido = true;
                registroNarrativoVisible = 1;
            }
            else
            {
                if (registroRealidadLeido)
                    return;
                registroRealidadLeido = true;
                registroNarrativoVisible = 2;
            }

            tiempoRegistroVisible = DuracionRegistro;
        }

        private static float SuavizarProgreso(float progreso)
        {
            float t = Math.Clamp(progreso, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private void DibujarFondoRealidadHostil(Graphics g)
        {
            g.FillRectangle(vacioRealidadBrush, 0f, 0f, AnchoVista, AltoVista);
            g.FillRectangle(atmosferaBrush, 0f, 0f, AnchoVista, AltoVista);
            g.FillRectangle(residuoVioletaTenueBrush, 0f, 180f, AnchoVista, 220f);

            var estadoLejano = g.Save();
            g.TranslateTransform(-camaraX * 0.12f, 0f);
            for (int i = 0; i < fragmentosHostiles.Length; i++)
            {
                float deriva = (float)Math.Sin(tiempoAnimacion * (0.22f + i * 0.025f) + i * 1.7f);
                float x = fragmentoHostilX[i] + deriva * 18f;
                float y = fragmentoHostilY[i] + (float)Math.Sin(tiempoAnimacion * 0.31f + i) * 11f;
                PointF[] forma = fragmentosHostiles[i];
                forma[0] = new PointF(x - 34f, y + 15f);
                forma[1] = new PointF(x - 10f, y - 30f);
                forma[2] = new PointF(x + 16f, y - 17f);
                forma[3] = new PointF(x + 39f, y + 12f);
                forma[4] = new PointF(x + 4f, y + 29f);
                g.FillPolygon(realidadFondoBrush, forma);
                g.DrawPolygon(i % 2 == 0 ? realidadCianPen : realidadVioletaPen, forma);
            }

            // Pilares invertidos y planos quebrados distinguen esta dimensión de la ciudad.
            for (int i = 0; i < 5; i++)
            {
                float x = 170f + i * 250f;
                float fase = (float)Math.Sin(tiempoAnimacion * 0.24f + i * 1.3f) * 9f;
                PointF[] columna = columnasHostiles[i];
                columna[0] = new PointF(x + fase, 74f);
                columna[1] = new PointF(x + 48f, 106f);
                columna[2] = new PointF(x + 24f, 318f);
                columna[3] = new PointF(x - 12f, 279f);
                g.FillPolygon(realidadEstructuraBrush, columna);
                g.DrawLine(realidadBlancoPen, x + fase, 74f, x + 48f, 106f);
                g.DrawLine(realidadCianPen, x + 24f, 318f, x - 12f, 279f);
            }
            g.Restore(estadoLejano);

            var estadoMedio = g.Save();
            g.TranslateTransform(-camaraX * 0.38f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = 260f + i * 390f;
                float desplazamiento = (float)Math.Sin(tiempoAnimacion * 0.42f + i) * 7f;
                g.DrawLine(i % 2 == 0 ? realidadVioletaPen : realidadCianPen,
                    x, 330f + desplazamiento, x + 86f, 275f - desplazamiento);
                g.DrawLine(realidadBlancoPen, x + 86f, 275f - desplazamiento,
                    x + 138f, 306f + desplazamiento);
                g.DrawLine(realidadCianPen, x + 138f, 306f + desplazamiento,
                    x + 196f, 232f);
            }
            g.Restore(estadoMedio);
            g.FillRectangle(neblinaBrush, 0f, 350f, AnchoVista, 250f);
        }

        private void DibujarPlataformasHostiles(Graphics g)
        {
            foreach (RectangleF plataforma in plataformasRealidadHostil)
            {
                g.FillRectangle(plataformaRealidadBrush, plataforma);
                g.FillRectangle(caraRealidadBrush, plataforma.Left + 5f, plataforma.Top + 4f,
                    plataforma.Width - 10f, Math.Max(8f, plataforma.Height - 4f));
                g.DrawLine(bordePlataformaRealidadPen, plataforma.Left, plataforma.Top,
                    plataforma.Right - 12f, plataforma.Top);
                g.DrawLine(realidadVioletaPen, plataforma.Right - 12f, plataforma.Top,
                    plataforma.Right, plataforma.Top + 8f);
                g.DrawLine(realidadCianPen, plataforma.Left + 8f, plataforma.Bottom,
                    plataforma.Left + 28f, plataforma.Bottom + 11f);
                g.DrawLine(realidadVioletaPen, plataforma.Right - 9f, plataforma.Bottom,
                    plataforma.Right - 28f, plataforma.Bottom + 13f);
            }
        }

        private void DibujarPeligrosHostiles(Graphics g)
        {
            foreach (RectangleF peligro in peligrosRealidadHostil)
            {
                g.FillRectangle(peligroRealidadBrush, peligro);
                g.DrawLine(peligroRealidadPen, peligro.Left, peligro.Bottom,
                    peligro.Left + 12f, peligro.Top);
                g.DrawLine(peligroRealidadPen, peligro.Left + 12f, peligro.Top,
                    peligro.Left + 25f, peligro.Bottom);
                g.DrawLine(peligroRealidadPen, peligro.Left + 25f, peligro.Bottom,
                    peligro.Right, peligro.Top + 2f);
            }
        }

        private void DibujarObjetivoFinal(Graphics g)
        {
            RectangleF objetivo = objetivoFinalRealidad;
            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 1.15f);
            g.FillRectangle(residuoVioletaTenueBrush, objetivo.X - 12f, objetivo.Y - 10f,
                objetivo.Width + 24f, objetivo.Height + 20f);
            g.FillRectangle(obsidianaBrush, objetivo);
            g.DrawRectangle(violetaPen, objetivo.X, objetivo.Y, objetivo.Width, objetivo.Height);
            g.DrawLine(realidadCianPen, objetivo.Left + 13f, objetivo.Top + 18f,
                objetivo.Left + 38f, objetivo.Top + 48f);
            g.DrawLine(realidadBlancoPen, objetivo.Left + 38f, objetivo.Top + 48f,
                objetivo.Left + 22f, objetivo.Top + 79f);
            g.DrawLine(realidadVioletaPen, objetivo.Left + 22f, objetivo.Top + 79f,
                objetivo.Right - 12f, objetivo.Bottom - 15f);
            if (pulso > 0.55f)
                g.FillRectangle(cianLuzBrush, objetivo.Left + 9f, objetivo.Bottom - 22f,
                    objetivo.Width - 18f, 3f);
            g.DrawString("SEÑAL", identificadorFont, blancoBrush,
                objetivo.Left + 7f, objetivo.Top - 24f);
        }

        private void DibujarTransicionDimensional(Graphics g)
        {
            if (!transicionMapaEnCurso)
                return;

            float progreso = Math.Clamp(tiempoTransicionMapa / 1.3f, 0f, 1f);
            float intensidad = progreso < 0.5f ? progreso * 2f : (1f - progreso) * 2f;
            int alfa = (int)(Math.Clamp(intensidad, 0f, 1f) * 150f);
            overlayTransicionBrush.Color = Color.FromArgb(alfa, 8, 9, 31);
            distorsionTransicionPen.Color = Color.FromArgb(Math.Min(230, alfa + 50), 84, 210, 255);
            g.FillRectangle(overlayTransicionBrush, 0f, 0f, AnchoVista, AltoVista);
            for (int i = 0; i < 9; i++)
            {
                float y = 135f + i * 57f;
                float onda = (float)Math.Sin(tiempoAnimacion * 9f + i * 1.8f) * 18f * intensidad;
                g.DrawLine(distorsionTransicionPen, -30f + onda, y,
                    AnchoVista * 0.42f, y - onda * 0.35f);
                g.DrawLine(distorsionTransicionPen, AnchoVista * 0.58f, y + onda * 0.35f,
                    AnchoVista + 30f - onda, y);
            }

            DibujarTextoCentrado(g, "FRACTURA DIMENSIONAL DETECTADA",
                opcionMenuFont, cianLuzBrush, 500f);
            DibujarTextoCentrado(g, "Sincronizando realidad...",
                controlesMenuFont, blancoBrush, 532f);
            DibujarTextoCentrado(g, "ADVERTENCIA: IDENTIDAD INESTABLE",
                opcionMenuFont, violetaBrush, 560f);
        }

        private void DibujarFondoTecnologico(Graphics g)
        {
            g.FillRectangle(atmosferaBrush, 0, 0, AnchoVista, AltoVista);
            g.FillRectangle(sombraBrush, 0, 500f, AnchoVista, 220f);

            var estadoLejano = g.Save();
            g.TranslateTransform(-camaraX * 0.12f, 0f);
            DibujarGrietaDimensional(g);
            DibujarEscombrosSuspendidos(g);
            DibujarDistorsionesEspaciales(g);
            DibujarHorizonteIndustrial(g);
            DibujarReflejoGrietaEnEdificios(g);
            DibujarPuentesLejanos(g);
            DibujarHitoResonador(g);
            g.Restore(estadoLejano);

            // La niebla cae entre la megainstalación lejana y el plano de maquinaria.
            g.FillRectangle(neblinaBrush, 0, 205f, AnchoVista, 350f);

            var estadoMedio = g.Save();
            g.TranslateTransform(-camaraX * 0.38f, 0f);
            DibujarArmazonAbandonado(g);
            DibujarCamaraContencion(g);
            g.Restore(estadoMedio);

            // Una segunda veladura tenue separa los conductos cercanos del conjunto central.
            g.FillRectangle(neblinaBrush, 0, 285f, AnchoVista, 270f);

            var estadoParticulas = g.Save();
            g.TranslateTransform(-camaraX * 0.38f, 0f);
            DibujarResiduosDigitales(g);
            DibujarFiltracionesDimension(g);
            g.Restore(estadoParticulas);

            var estadoCercano = g.Save();
            g.TranslateTransform(-camaraX * 0.72f, 0f);
            DibujarConducciones(g);
            g.Restore(estadoCercano);
        }

        private void DibujarGrietaDimensional(Graphics g)
        {
            // Abertura asimétrica en el plano distante; las fachadas la ocluyen de forma natural.
            const float centroX = 790f;
            const float arribaY = 12f;
            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.72f);
            float amplitud = 0.96f + pulso * 0.04f;
            const float centroY = 262f;

            for (int i = 0; i < grietaAlturas.Length; i++)
            {
                float y = arribaY + grietaAlturas[i];
                bordeIzquierdoGrieta[i] = new PointF(centroX + grietaIzquierdaX[i] * amplitud, y);
                bordeDerechoGrieta[i] = new PointF(centroX + grietaDerechaX[i] * amplitud, y);
                contornoGrieta[i] = bordeIzquierdoGrieta[i];
                contornoGrieta[contornoGrieta.Length - 1 - i] = bordeDerechoGrieta[i];

                cavidadProfundaGrieta[i] = new PointF(
                    centroX + grietaIzquierdaX[i] * amplitud * 0.56f,
                    centroY + (y - centroY) * 0.91f);
                cavidadProfundaGrieta[cavidadProfundaGrieta.Length - 1 - i] = new PointF(
                    centroX + grietaDerechaX[i] * amplitud * 0.56f,
                    centroY + (y - centroY) * 0.91f);
            }

            // Dos vacíos superpuestos dan profundidad y un borde de anchura cambiante.
            g.FillPolygon(sombraBrush, contornoGrieta);
            g.FillPolygon(obsidianaBrush, cavidadProfundaGrieta);
            DibujarRealidadAlternativaDentroDeGrieta(g, centroX);

            // Halo por tramos: evita el contorno uniforme y deja ver pliegues oscuros.
            haloVioletaGrietaPen.Width = 88f + pulso * 14f + respuestaVisualGrieta * 28f;
            haloCianGrietaPen.Width = 38f + pulso * 8f + respuestaVisualGrieta * 14f;
            haloVioletaGrietaPen.Color = Color.FromArgb(
                24 + (int)(respuestaVisualGrieta * 34f), 165, 70, 255);
            haloCianGrietaPen.Color = Color.FromArgb(
                30 + (int)(respuestaVisualGrieta * 32f), 0, 195, 255);
            bordeVioletaGrietaPen.Color = Color.FromArgb(
                175 + (int)(respuestaVisualGrieta * 24f), 178, 78, 255);
            bordeCianGrietaPen.Color = Color.FromArgb(
                190 + (int)(respuestaVisualGrieta * 24f), 0, 205, 255);
            for (int i = 0; i < bordeIzquierdoGrieta.Length - 1; i++)
            {
                if (i == 0 || i == 1 || i == 6 || i == 7)
                    g.DrawLine(haloVioletaGrietaPen, bordeIzquierdoGrieta[i], bordeIzquierdoGrieta[i + 1]);
                else if (i == 3 || i == 4)
                    g.DrawLine(haloCianGrietaPen, bordeIzquierdoGrieta[i], bordeIzquierdoGrieta[i + 1]);

                if (i == 1 || i == 2 || i == 8 || i == 9)
                    g.DrawLine(haloCianGrietaPen, bordeDerechoGrieta[i], bordeDerechoGrieta[i + 1]);
                else if (i == 5 || i == 6)
                    g.DrawLine(haloVioletaGrietaPen, bordeDerechoGrieta[i], bordeDerechoGrieta[i + 1]);
            }

            // Pliegues angulosos y discontinuos en las dos orillas.
            for (int i = 0; i < bordeIzquierdoGrieta.Length - 1; i++)
            {
                if (i != 2 && i != 6 && i != 9)
                {
                    Pen borde = (i % 3 == 0) ? bordeCianGrietaPen : bordeVioletaGrietaPen;
                    g.DrawLine(borde, bordeIzquierdoGrieta[i], bordeIzquierdoGrieta[i + 1]);
                }

                if (i != 1 && i != 5 && i != 8)
                {
                    Pen borde = (i % 4 == 1) ? bordeCianGrietaPen : bordeVioletaGrietaPen;
                    g.DrawLine(borde, bordeDerechoGrieta[i], bordeDerechoGrieta[i + 1]);
                }
            }

            // Finas caras internas cruzan el vacío de forma desigual, como planos desplazados.
            g.DrawLine(nucleoGrietaPen, bordeIzquierdoGrieta[2], bordeDerechoGrieta[3]);
            g.DrawLine(bordeCianGrietaPen, bordeDerechoGrieta[5], bordeIzquierdoGrieta[6]);
            g.DrawLine(bordeVioletaGrietaPen, bordeIzquierdoGrieta[8], bordeDerechoGrieta[9]);

            // Fragmentos de geometría separados del borde; tamaños y orientaciones no repetidos.
            PrepararFragmentoGrieta(fragmentoGrietaUno, centroX - 205f, arribaY + 126f, 1.00f, pulso, false);
            PrepararFragmentoGrieta(fragmentoGrietaDos, centroX + 214f, arribaY + 92f, 0.72f, pulso, true);
            PrepararFragmentoGrieta(fragmentoGrietaTres, centroX + 236f, arribaY + 278f, 1.18f, pulso, false);
            PrepararFragmentoGrieta(fragmentoGrietaCuatro, centroX - 194f, arribaY + 338f, 0.62f, pulso, true);
            PrepararFragmentoGrieta(fragmentoGrietaCinco, centroX + 93f, arribaY + 452f, 0.58f, pulso, false);
            DibujarFragmentoGrieta(g, fragmentoGrietaUno, bordeVioletaGrietaPen);
            DibujarFragmentoGrieta(g, fragmentoGrietaDos, bordeCianGrietaPen);
            DibujarFragmentoGrieta(g, fragmentoGrietaTres, bordeCianGrietaPen);
            DibujarFragmentoGrieta(g, fragmentoGrietaCuatro, bordeVioletaGrietaPen);
            DibujarFragmentoGrieta(g, fragmentoGrietaCinco, bordeVioletaGrietaPen);
        }

        private void DibujarRealidadAlternativaDentroDeGrieta(Graphics g, float centroX)
        {
            // El paisaje ajeno queda recortado al vacío ya aprobado de la fractura.
            recorteRealidadGrieta.Reset();
            recorteRealidadGrieta.AddPolygon(cavidadProfundaGrieta);
            var estado = g.Save();
            g.SetClip(recorteRealidadGrieta, CombineMode.Intersect);
            g.FillRectangle(realidadBrumaBrush, centroX - 190f, 0f, 380f, 520f);
            realidadFondoBrush.Color = Color.FromArgb(
                72 + (int)(respuestaVisualGrieta * 16f), 35, 68, 126);
            realidadEstructuraBrush.Color = Color.FromArgb(
                116 + (int)(respuestaVisualGrieta * 40f), 41, 98, 166);
            realidadFragmentoBrush.Color = Color.FromArgb(
                104 + (int)(respuestaVisualGrieta * 36f), 94, 74, 180);
            realidadCianPen.Width = 1.2f + respuestaVisualGrieta * 0.5f;
            realidadVioletaPen.Width = 1f + respuestaVisualGrieta * 0.4f;
            realidadBlancoPen.Width = 0.8f + respuestaVisualGrieta * 0.3f;
            realidadCianPen.Color = Color.FromArgb(
                150 + (int)(respuestaVisualGrieta * 32f), 82, 211, 241);
            realidadVioletaPen.Color = Color.FromArgb(
                125 + (int)(respuestaVisualGrieta * 34f), 158, 129, 242);
            realidadBlancoPen.Color = Color.FromArgb(
                120 + (int)(respuestaVisualGrieta * 36f), 175, 216, 239);

            // Planos lejanos: obeliscos y cintas suspendidas, sin fachadas ni retícula industrial.
            for (int indice = 0; indice < formasRealidadAlternativa.Length; indice++)
            {
                float fase = (float)tiempoAnimacion;
                float angulo = (float)Math.Sin(fase * 0.16f + indice * 1.37f)
                    * (0.07f + respuestaVisualGrieta * 0.05f);
                float coseno = (float)Math.Cos(angulo);
                float seno = (float)Math.Sin(angulo);
                float derivaX = (float)Math.Sin(fase * 0.21f + indice * 1.6f)
                    * (3.2f + respuestaVisualGrieta * 3f);
                float derivaY = (float)Math.Sin(fase * 0.18f + indice * 0.9f)
                    * (4.5f + respuestaVisualGrieta * 3.5f);
                PointF[] forma = formasRealidadAlternativa[indice];

                for (int vertice = 0; vertice < forma.Length; vertice++)
                {
                    float localX = realidadFormaX[indice][vertice] * realidadAncho[indice];
                    float localY = realidadFormaY[indice][vertice] * realidadAlto[indice];
                    forma[vertice] = new PointF(
                        realidadX[indice] + derivaX + localX * coseno - localY * seno,
                        realidadY[indice] + derivaY + localX * seno + localY * coseno);
                }

                Brush material = indice < 2 ? realidadFondoBrush
                    : indice == 3 ? realidadFragmentoBrush : realidadEstructuraBrush;
                g.FillPolygon(material, forma);
                if (indice == 0 || indice == 2 || indice == 4)
                    g.DrawPolygon(indice == 2 ? realidadVioletaPen : realidadCianPen, forma);
                if (indice == 1 || indice == 3)
                    g.DrawLine(realidadBlancoPen, forma[0], forma[2]);
            }

            // Una deriva luminosa tenue separa el plano más profundo de los prismas próximos.
            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.39f);
            g.DrawLine(realidadBlancoPen,
                centroX - 8f, 106f + pulso * 3f, centroX + 11f, 79f + pulso * 3f);
            g.DrawLine(realidadCianPen,
                centroX + 18f, 291f - pulso * 4f, centroX - 12f, 316f - pulso * 4f);
            g.Restore(estado);
        }

        private static void PrepararFragmentoGrieta(PointF[] fragmento, float x, float y,
            float escala, float pulso, bool inclinado)
        {
            float deriva = (pulso - 0.5f) * 3f;
            if (inclinado)
            {
                fragmento[0] = new PointF(x - 5f * escala, y - 10f * escala + deriva);
                fragmento[1] = new PointF(x + 13f * escala, y - 3f * escala);
                fragmento[2] = new PointF(x + 4f * escala, y + 15f * escala - deriva);
                fragmento[3] = new PointF(x - 12f * escala, y + 5f * escala);
            }
            else
            {
                fragmento[0] = new PointF(x - 11f * escala, y - 5f * escala);
                fragmento[1] = new PointF(x + 5f * escala, y - 13f * escala + deriva);
                fragmento[2] = new PointF(x + 12f * escala, y + 7f * escala);
                fragmento[3] = new PointF(x - 3f * escala, y + 12f * escala - deriva);
            }
        }

        private void DibujarFragmentoGrieta(Graphics g, PointF[] fragmento, Pen borde)
        {
            g.FillPolygon(obsidianaBrush, fragmento);
            g.DrawPolygon(borde, fragmento);
        }

        private void DibujarReflejoGrietaEnEdificios(Graphics g)
        {
            // Velos violetas muy tenues en las fachadas próximas a la fractura.
            reflejoGrietaEdificioIzquierdo[0] = new PointF(674f, 220f);
            reflejoGrietaEdificioIzquierdo[1] = new PointF(709f, 210f);
            reflejoGrietaEdificioIzquierdo[2] = new PointF(709f, 407f);
            reflejoGrietaEdificioIzquierdo[3] = new PointF(689f, 384f);
            g.FillPolygon(residuoVioletaTenueBrush, reflejoGrietaEdificioIzquierdo);

            reflejoGrietaEdificioDerecho[0] = new PointF(849f, 238f);
            reflejoGrietaEdificioDerecho[1] = new PointF(902f, 246f);
            reflejoGrietaEdificioDerecho[2] = new PointF(902f, 414f);
            reflejoGrietaEdificioDerecho[3] = new PointF(849f, 400f);
            g.FillPolygon(residuoCianTenueBrush, reflejoGrietaEdificioDerecho);
        }

        private void DibujarHorizonteIndustrial(Graphics g)
        {
            // Bloques urbanos de perfil variable: cada torre se lee como edificio independiente.
            int indice = 0;
            for (float x = -340f; x < AnchoNivel + 700f; indice++)
            {
                // Alterna torres estrechas y altas con bloques anchos de varios cuerpos.
                float ancho = indice % 5 == 1 ? 112f + (indice * 17 % 38)
                    : indice % 5 == 3 ? 286f + (indice * 29 % 72)
                    : 166f + (indice * 43 % 104);
                float alto = indice % 5 == 1 ? 344f + (indice * 31 % 108)
                    : indice % 5 == 3 ? 238f + (indice * 23 % 82)
                    : 222f + (indice * 67 % 206);
                float cima = 520f - alto;
                int pisos = Math.Max(4, (int)(alto / (indice % 5 == 1 ? 42f : 53f)));
                int bahias = ancho < 160f ? 2 : ancho > 280f ? 5 : 3 + indice % 2;

                DibujarFachadaUrbana(g, x, cima, ancho, alto, pisos, bahias,
                    indice, edificioLejanoBrush, true);

                if (indice % 5 == 2)
                {
                    // Una esquina de cubierta arrancada deja un perfil quebrado, no una cornisa limpia.
                    g.FillPolygon(arquitecturaMediaBrush, new[]
                    {
                        new PointF(x + ancho * 0.57f, cima - 1f),
                        new PointF(x + ancho * 0.68f, cima + 8f),
                        new PointF(x + ancho * 0.77f, cima + 3f),
                        new PointF(x + ancho * 0.84f, cima + 23f),
                        new PointF(x + ancho, cima + 15f),
                        new PointF(x + ancho, cima - 1f)
                    });
                    // La placa desplazada queda inclinada sobre el vacío del edificio.
                    g.FillPolygon(fachadaMediaBrush, new[]
                    {
                        new PointF(x + ancho * 0.76f, cima + 20f),
                        new PointF(x + ancho * 0.98f, cima + 28f),
                        new PointF(x + ancho * 0.96f, cima + 39f),
                        new PointF(x + ancho * 0.73f, cima + 30f)
                    });
                }

                // Algunos edificios tienen núcleo de ascensores o una torre de comunicaciones.
                if (indice % 3 == 1)
                {
                    float nucleoW = 30f + indice % 3 * 8f;
                    float nucleoH = alto * 0.66f;
                    float nucleoY = 520f - nucleoH;
                    g.FillRectangle(edificioLejanoBrush, x + ancho - nucleoW * 0.72f,
                        nucleoY, nucleoW, nucleoH);
                    g.FillRectangle(fachadaOscuraBrush, x + ancho - nucleoW * 0.46f,
                        nucleoY + 14f, 7f, nucleoH - 28f);
                    g.DrawLine(grietaPen, x + ancho - nucleoW * 0.72f,
                        nucleoY, x + ancho - nucleoW * 0.72f + nucleoW, nucleoY);
                }

                if (indice % 4 == 0)
                {
                    float antenaX = x + ancho * 0.68f;
                    g.FillRectangle(edificioLejanoBrush, antenaX, cima - 24f, 9f, 24f);
                    g.DrawLine(grietaPen, antenaX + 4f, cima - 24f,
                        antenaX + 4f, cima - 43f);
                    g.DrawLine(grietaPen, antenaX - 6f, cima - 37f,
                        antenaX + 14f, cima - 37f);
                }

                // Pasarelas técnicas de cubierta, depósitos y ménsulas distinguen los perfiles.
                if (indice % 3 == 0)
                {
                    float moduloX = x + ancho * 0.16f;
                    float moduloW = ancho * 0.32f;
                    g.FillRectangle(fachadaMediaBrush, moduloX, cima - 18f, moduloW, 18f);
                    g.DrawRectangle(grietaPen, moduloX, cima - 18f, moduloW, 18f);
                    g.FillRectangle(fachadaOscuraBrush, moduloX + 6f, cima - 13f,
                        Math.Max(8f, moduloW - 12f), 7f);
                }

                if (indice % 6 == 2)
                {
                    float balconX = x + ancho * 0.58f;
                    float balconY = cima + alto * 0.58f;
                    g.DrawLine(fachadaPen, balconX - 12f, balconY, balconX + 34f, balconY + 4f);
                    g.DrawLine(grietaPen, balconX - 12f, balconY, balconX - 12f, balconY + 12f);
                    g.DrawLine(grietaPen, balconX + 34f, balconY + 4f, balconX + 34f, balconY + 16f);
                }

                // Huecos irregulares de cielo dejan leer los volúmenes por separado.
                x += ancho + (indice % 4 == 0 ? 96f : indice % 4 == 1 ? 142f : indice % 4 == 2 ? 74f : 118f);
            }

            // Una línea residual y tenue separa la megaciudad del complejo.
            g.FillRectangle(residuoVioletaTenueBrush, 0f, 500f, AnchoNivel, 2f);
            g.DrawLine(tenuePen, 0f, 512f, AnchoNivel, 512f);
        }

        private void DibujarFachadaUrbana(Graphics g, float x, float techo, float ancho, float alto,
            int pisos, int bahias, int semilla, Brush estructuraBrush, bool lucesDiscretas)
        {
            float baseY = techo + alto;
            float margen = Math.Max(5f, ancho * 0.045f);
            float caraX = x + margen;
            float caraW = ancho - margen * 2f;
            float altoPiso = alto / Math.Max(1, pisos);

            // Cuerpo, cara en sombra y plano frontal crean volumen sin perfilar cada bloque.
            g.FillRectangle(arquitecturaMediaBrush, x, techo, ancho, alto);
            g.FillRectangle(estructuraBrush, caraX, techo + 5f, caraW, alto - 10f);
            g.FillRectangle(fachadaOscuraBrush, x + ancho * 0.78f, techo + 5f,
                ancho * 0.22f, alto - 10f);
            g.FillRectangle(panelBrush, caraX, techo + 5f, caraW * 0.10f, alto - 10f);
            g.FillRectangle(sombraBrush, x, baseY - Math.Max(8f, alto * 0.045f), ancho,
                Math.Max(8f, alto * 0.045f));
            g.FillRectangle(fachadaMediaBrush, x + ancho * 0.08f, techo,
                ancho * 0.84f, Math.Max(5f, alto * 0.025f));

            int estilo = Math.Abs(semilla) % 5;
            float anchoBahia = caraW / Math.Max(1, bahias);
            bool fachadaDeVentanas = estilo == 0 || estilo == 1 || estilo == 4;

            if (fachadaDeVentanas)
            {
                for (int piso = 0; piso < pisos; piso++)
                {
                    float y = techo + piso * altoPiso + altoPiso * 0.24f;
                    if (piso % 2 == 0)
                        g.FillRectangle(arquitecturaMediaBrush, caraX, y - 2f, caraW, 2f);

                    for (int bahia = 0; bahia < bahias; bahia++)
                    {
                        int clave = semilla + piso * 7 + bahia * 11;
                        // Vanos anchos y huecos negros alternan con ventanas cegadas.
                        float ventanaX = caraX + bahia * anchoBahia + anchoBahia * 0.16f;
                        float ventanaY = y + 2f;
                        float ventanaW = anchoBahia * ((clave % 4 == 0) ? 0.69f : 0.48f);
                        float ventanaH = altoPiso * ((clave % 6 == 2) ? 0.53f : 0.34f);
                        Brush vanoBrush = (clave % 7 == 3 || estilo == 4)
                            ? arquitecturaMediaBrush : sombraBrush;
                        g.FillRectangle(vanoBrush, ventanaX, ventanaY, ventanaW, ventanaH);

                        bool luzActiva = clave % (lucesDiscretas ? 23 : 17) == 0;
                        if (luzActiva)
                        {
                            float pulso = 0.5f + 0.5f * (float)Math.Sin(
                                tiempoAnimacion * 0.45f + semilla + piso * 1.4f + bahia);
                            if (pulso > 0.62f)
                                g.FillRectangle((semilla + piso) % 3 == 0
                                        ? residuoVioletaTenueBrush : residuoCianTenueBrush,
                                    ventanaX + 2f, ventanaY + 2f,
                                    Math.Max(2f, ventanaW - 4f), 2f);
                        }
                    }
                }
            }
            else
            {
                // Fachada técnica: grandes registros, shafts y salas apagadas en bloques.
                for (int modulo = 0; modulo < 3; modulo++)
                {
                    float moduloY = techo + alto * (0.17f + modulo * 0.24f);
                    float moduloX = caraX + caraW * ((modulo + estilo) % 2 == 0 ? 0.12f : 0.56f);
                    float moduloW = caraW * (modulo == 1 ? 0.32f : 0.25f);
                    float moduloH = Math.Max(14f, altoPiso * 0.82f);
                    g.FillRectangle(arquitecturaMediaBrush, moduloX, moduloY, moduloW, moduloH);
                    g.FillRectangle(fachadaMediaBrush, moduloX, moduloY,
                        Math.Max(4f, moduloW * 0.10f), moduloH);
                    g.FillRectangle(sombraBrush, moduloX + moduloW * 0.2f,
                        moduloY + 5f, moduloW * 0.65f, Math.Max(5f, moduloH - 10f));
                }
            }

            // Grandes pérdidas de revestimiento y losas desplazadas: daño legible a distancia.
            if (estilo == 2 || estilo == 3)
            {
                float dañoX = caraX + caraW * (estilo == 2 ? 0.18f : 0.58f);
                float dañoY = techo + alto * 0.23f;
                float dañoW = caraW * (estilo == 2 ? 0.38f : 0.28f);
                float dañoH = alto * 0.48f;
                g.FillRectangle(arquitecturaMediaBrush, dañoX, dañoY, dañoW, dañoH);
                g.FillRectangle(sombraBrush, dañoX + dañoW * 0.18f, dañoY + 5f,
                    dañoW * 0.68f, dañoH * 0.78f);
                g.FillRectangle(fachadaMediaBrush, dañoX - 5f, dañoY + dañoH * 0.29f,
                    dañoW * 0.42f, Math.Max(5f, altoPiso * 0.20f));
                g.FillRectangle(panelBrush, dañoX + dañoW * 0.64f,
                    dañoY + dañoH * 0.72f, dañoW * 0.52f, Math.Max(5f, altoPiso * 0.16f));
            }

            // Pocas juntas estructurales, relegadas a las esquinas y a los shafts.
            g.FillRectangle(fachadaMediaBrush, caraX, techo + alto * 0.12f,
                Math.Max(3f, ancho * 0.025f), alto * 0.72f);
            g.FillRectangle(arquitecturaMediaBrush, x + ancho * 0.91f,
                techo + alto * 0.08f, Math.Max(4f, ancho * 0.035f), alto * 0.82f);

            if (semilla % 4 == 1)
            {
                // Un borde de cubierta escalonado sugiere un coronamiento colapsado.
                g.FillRectangle(arquitecturaMediaBrush, x + ancho * 0.55f, techo - 10f,
                    ancho * 0.17f, 14f);
                g.FillRectangle(fachadaMediaBrush, x + ancho * 0.72f, techo - 4f,
                    ancho * 0.12f, 8f);
            }
        }

        private void DibujarPuentesLejanos(Graphics g)
        {
            // Tableros macizos partidos en vanos; vigas inferiores y soportes caídos dan escala.
            for (int indice = 0, x = -420; x < AnchoNivel + 500f; indice++, x += 920)
            {
                float y = 326f + (indice % 3) * 17f;
                g.FillRectangle(arquitecturaMediaBrush, x, y, 112f, 17f);
                g.FillRectangle(fachadaMediaBrush, x, y, 112f, 4f);
                g.FillRectangle(arquitecturaMediaBrush, x + 150f, y + 3f, 108f, 18f);
                g.FillRectangle(fachadaMediaBrush, x + 150f, y + 3f, 108f, 4f);
                g.FillRectangle(arquitecturaMediaBrush, x + 292f, y + 1f, 60f, 16f);
                g.FillRectangle(fachadaMediaBrush, x + 292f, y + 1f, 60f, 4f);
                g.FillRectangle(sombraBrush, x + 12f, y + 17f, 87f, 8f);
                g.FillRectangle(sombraBrush, x + 163f, y + 21f, 78f, 8f);
                g.FillRectangle(fachadaMediaBrush, x + 22f, y + 17f, 11f, 38f);
                g.FillRectangle(arquitecturaMediaBrush, x + 318f, y + 17f, 12f, 46f);
                // Viga doblada y tramo suspendido bajo el extremo roto.
                g.FillRectangle(fachadaMediaBrush, x + 104f, y + 12f, 32f, 9f);
                g.FillRectangle(arquitecturaMediaBrush, x + 128f, y + 20f, 9f, 25f);
                g.FillRectangle(arquitecturaMediaBrush, x + 312f, y + 61f, 10f, 28f);
                g.FillRectangle(fachadaMediaBrush, x + 303f, y + 85f, 30f, 8f);
                if (indice % 2 == 0)
                {
                    g.FillRectangle(arquitecturaMediaBrush, x + 184f, y + 21f, 9f, 34f);
                    g.FillRectangle(fachadaMediaBrush, x + 178f, y + 53f, 20f, 7f);
                }
            }
        }

        private void DibujarArmazonAbandonado(Graphics g)
        {
            // Campus urbano del Sector 01: grupos compactos de fachadas, shafts y alas técnicas.
            for (int indice = 0, x = -220; x < AnchoNivel + 560f; indice++)
            {
                float cima = 112f + (indice * 29 % 58);
                float ancho = 490f + (indice * 47 % 130);
                switch (indice % 3)
                {
                    case 0:
                        DibujarComplejoServidores(g, x, cima, ancho, indice);
                        break;
                    case 1:
                        DibujarComplejoRefrigeracion(g, x, cima, ancho, indice);
                        break;
                    default:
                        DibujarTorreContencion(g, x, cima, ancho, indice);
                        break;
                }

                // Ala técnica a distinta altura; deja un vacío abierto antes del siguiente bloque.
                float alaX = x + ancho * 0.64f;
                float alaTop = cima + 84f + (indice % 2) * 32f;
                float alaW = ancho * 0.32f;
                float alaH = 432f - alaTop;
                DibujarFachadaUrbana(g, alaX, alaTop, alaW, alaH,
                    Math.Max(3, (int)(alaH / 43f)), 3, indice + 7, fachadaMediaBrush, false);

                // Haces y cableado suspendido entre cubiertas, sin formar una superficie jugable.
                float cableX = x + ancho * (0.34f + (indice % 3) * 0.12f);
                float largo = 82f + (indice * 19 % 82);
                g.DrawBezier(grietaPen,
                    new PointF(cableX, cima + 6f),
                    new PointF(cableX - 34f, cima + 42f),
                    new PointF(cableX + 26f, cima + largo - 18f),
                    new PointF(cableX + 8f, cima + largo));
                if (indice % 2 == 0)
                {
                    float segundoCableX = x + ancho * 0.83f;
                    g.DrawBezier(tenuePen,
                        new PointF(segundoCableX, cima + 18f),
                        new PointF(segundoCableX + 25f, cima + 52f),
                        new PointF(segundoCableX - 21f, cima + 92f),
                        new PointF(segundoCableX + 4f, cima + 134f));
                }

                // Pórtico desconectado: tramo corto de viga con dos tirantes asimétricos.
                if (indice % 3 != 1)
                {
                    float puenteX = x + ancho * 0.76f;
                    float puenteY = cima + 168f + (indice % 2) * 24f;
                    g.DrawLine(fachadaPen, puenteX, puenteY, puenteX + 72f, puenteY + 3f);
                    g.DrawLine(grietaPen, puenteX + 4f, puenteY + 4f, puenteX + 4f, puenteY + 22f);
                    g.DrawLine(grietaPen, puenteX + 61f, puenteY + 3f, puenteX + 61f, puenteY + 31f);
                    g.DrawLine(grietaPen, puenteX + 61f, puenteY + 31f, puenteX + 74f, puenteY + 38f);
                    g.DrawLine(fachadaPen, puenteX + 72f, puenteY + 3f,
                        puenteX + 86f, puenteY + 9f);
                }

                x += indice % 3 == 0 ? 690 : indice % 3 == 1 ? 735 : 660;
            }
        }

        private void DibujarComplejoServidores(Graphics g, float x, float cima, float ancho, int indice)
        {
            float baseY = 432f;
            float torreW = ancho * 0.48f;
            float torreX = x + ancho * (indice % 2 == 0 ? 0.07f : 0.18f);
            float alto = 274f + (indice % 3) * 31f;
            float techo = baseY - alto;

            DibujarFachadaUrbana(g, torreX, techo, torreW, alto, 6, 4,
                indice, fachadaMediaBrush, false);

            // Bloque de racks expuestos y montantes de servidor a través de una fachada rota.
            float vanoX = torreX + torreW * 0.55f;
            float vanoY = techo + 54f;
            float vanoW = torreW * 0.34f;
            float vanoH = alto * 0.68f;
            g.FillRectangle(fachadaOscuraBrush, vanoX, vanoY, vanoW, vanoH);
            g.DrawRectangle(fachadaPen, vanoX, vanoY, vanoW, vanoH);
            for (int rack = 0; rack < 5; rack++)
            {
                float rackY = vanoY + 10f + rack * (vanoH - 22f) / 5f;
                g.FillRectangle(sombraBrush, vanoX + 5f, rackY, vanoW - 10f, 17f);
                g.DrawLine(grietaPen, vanoX + 8f, rackY + 5f, vanoX + vanoW - 8f, rackY + 5f);
                g.DrawLine(grietaPen, vanoX + 8f, rackY + 11f, vanoX + vanoW - 8f, rackY + 11f);
                if ((rack + indice) % 3 == 0)
                    g.FillRectangle(residuoCianTenueBrush, vanoX + 8f, rackY + 14f, 8f, 2f);
            }

            // Núcleo vertical de refrigeración y antena rota sobre la torre de datos.
            float shaftX = torreX + torreW - 29f;
            g.FillRectangle(edificioLejanoBrush, shaftX, techo - 35f, 22f, 35f);
            g.DrawLine(grietaPen, shaftX + 11f, techo - 35f, shaftX + 11f, techo - 62f);
            g.DrawLine(grietaPen, shaftX + 1f, techo - 54f, shaftX + 21f, techo - 54f);
            g.FillRectangle(fachadaOscuraBrush, torreX + 12f, baseY - 46f, torreW * 0.34f, 27f);
            g.DrawRectangle(grietaPen, torreX + 12f, baseY - 46f, torreW * 0.34f, 27f);
            g.DrawString("SECTOR 01", identificadorFont, residuoCianTenueBrush,
                torreX + 17f, baseY - 41f);
        }

        private void DibujarComplejoRefrigeracion(Graphics g, float x, float cima, float ancho, int indice)
        {
            float baseY = 432f;
            float shaftW = 88f + (indice % 2) * 18f;
            float shaftH = 246f + (indice % 3) * 25f;
            float shaft1X = x + ancho * 0.08f;
            float shaft2X = x + ancho * 0.76f;

            // Torres de refrigeración rectilíneas con registros de ventilación por nivel.
            DibujarFachadaUrbana(g, shaft1X, baseY - shaftH, shaftW, shaftH,
                6, 2, indice + 2, fachadaMediaBrush, false);
            DibujarFachadaUrbana(g, shaft2X, baseY - shaftH + 42f, shaftW, shaftH - 42f,
                5, 2, indice + 5, fachadaMediaBrush, false);

            for (int rejilla = 0; rejilla < 7; rejilla++)
            {
                float y = baseY - shaftH + 48f + rejilla * 31f;
                g.DrawLine(grietaPen, shaft1X + 12f, y, shaft1X + shaftW - 12f, y);
                g.DrawLine(grietaPen, shaft2X + 12f, y + 7f, shaft2X + shaftW - 12f, y + 7f);
            }

            // Sala de turbina cuadrada, encajada entre los dos conductos verticales.
            float maquinaX = x + ancho * 0.34f;
            float maquinaY = 278f + (indice % 2) * 24f;
            float maquinaW = ancho * 0.34f;
            g.FillRectangle(fachadaMediaBrush, maquinaX, maquinaY, maquinaW, 142f);
            g.FillRectangle(fachadaOscuraBrush, maquinaX + 10f, maquinaY + 12f,
                maquinaW - 20f, 93f);
            g.DrawRectangle(fachadaPen, maquinaX, maquinaY, maquinaW, 142f);
            float fanX = maquinaX + (maquinaW - 70f) * 0.5f;
            g.DrawEllipse(tenuePen, fanX, maquinaY + 22f, 70f, 70f);
            g.DrawEllipse(grietaPen, fanX + 9f, maquinaY + 31f, 52f, 52f);
            g.DrawLine(grietaPen, fanX + 35f, maquinaY + 22f,
                fanX + 35f, maquinaY + 92f);
            g.DrawLine(grietaPen, fanX, maquinaY + 57f,
                fanX + 70f, maquinaY + 57f);
            g.FillRectangle(residuoVioletaTenueBrush, maquinaX + 14f,
                maquinaY + 120f, 17f, 2f);
            g.FillRectangle(residuoCianTenueBrush, maquinaX + 39f,
                maquinaY + 120f, 27f, 2f);

            // Tubo cuadrado de presión conecta turbina y shafts; los codos son verticales.
            g.FillRectangle(edificioLejanoBrush, maquinaX + 18f, maquinaY - 23f,
                maquinaW - 36f, 14f);
            g.DrawLine(grietaPen, maquinaX + 18f, maquinaY - 23f,
                maquinaX + maquinaW - 18f, maquinaY - 23f);
            g.DrawLine(grietaPen, shaft1X + shaftW * 0.5f, maquinaY - 9f,
                shaft1X + shaftW * 0.5f, maquinaY + 16f);
            g.DrawLine(grietaPen, shaft2X + shaftW * 0.5f, maquinaY - 9f,
                shaft2X + shaftW * 0.5f, maquinaY + 16f);
        }

        private void DibujarTorreContencion(Graphics g, float x, float cima, float ancho, int indice)
        {
            float baseY = 432f;
            float torreX = x + ancho * (indice % 2 == 0 ? 0.12f : 0.20f);
            float torreW = ancho * 0.66f;
            float torreH = 284f + (indice % 2) * 22f;
            float torreTop = baseY - torreH;

            DibujarFachadaUrbana(g, torreX, torreTop, torreW, torreH,
                6, 4, indice + 4, fachadaMediaBrush, false);

            // Cámara de observación de varios pisos con marcos reforzados y cristal roto.
            float ventanaX = torreX + torreW * 0.20f;
            float ventanaY = torreTop + 57f;
            float ventanaW = torreW * 0.54f;
            float ventanaH = torreH * 0.57f;
            g.FillRectangle(fachadaOscuraBrush, ventanaX, ventanaY, ventanaW, ventanaH);
            g.DrawRectangle(tenuePen, ventanaX, ventanaY, ventanaW, ventanaH);
            g.DrawLine(fachadaPen, ventanaX + ventanaW * 0.33f, ventanaY,
                ventanaX + ventanaW * 0.33f, ventanaY + ventanaH);
            g.DrawLine(fachadaPen, ventanaX + ventanaW * 0.66f, ventanaY,
                ventanaX + ventanaW * 0.66f, ventanaY + ventanaH);
            for (int piso = 1; piso < 4; piso++)
            {
                float y = ventanaY + ventanaH * piso / 4f;
                g.DrawLine(fachadaPen, ventanaX, y, ventanaX + ventanaW, y);
            }
            g.DrawLine(grietaPen, ventanaX + ventanaW * 0.18f, ventanaY + ventanaH * 0.15f,
                ventanaX + ventanaW * 0.43f, ventanaY + ventanaH * 0.48f);
            g.DrawLine(grietaPen, ventanaX + ventanaW * 0.43f, ventanaY + ventanaH * 0.48f,
                ventanaX + ventanaW * 0.31f, ventanaY + ventanaH * 0.75f);
            g.DrawLine(grietaPen, ventanaX + ventanaW * 0.43f, ventanaY + ventanaH * 0.48f,
                ventanaX + ventanaW * 0.79f, ventanaY + ventanaH * 0.66f);

            // Consola de seguridad en un lateral de la torre.
            float consolaX = torreX + torreW - 44f;
            g.FillRectangle(fachadaOscuraBrush, consolaX, torreTop + 92f, 34f, 72f);
            g.DrawRectangle(grietaPen, consolaX, torreTop + 92f, 34f, 72f);
            float estado = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.78f + indice);
            if (estado > 0.2f)
                g.FillRectangle(estado > 0.78f ? residuoVioletaBrush : residuoVioletaTenueBrush,
                    consolaX + 6f, torreTop + 102f, 12f, 3f);
        }

        private void DibujarCamaraContencion(Graphics g)
        {
            // Ventana de observación vertical: identidad del antiguo sector de investigación.
            const float x = 2220f;
            const float y = 214f;
            g.FillRectangle(sombraBrush, x, y, 248f, 212f);
            g.FillRectangle(arquitecturaMediaBrush, x + 12f, y + 10f, 224f, 192f);
            g.DrawRectangle(tenuePen, x, y, 248f, 212f);
            g.DrawRectangle(grietaPen, x + 18f, y + 18f, 212f, 176f);
            g.FillEllipse(ruinaLejanaBrush, x + 57f, y + 40f, 134f, 118f);
            g.DrawEllipse(tenuePen, x + 57f, y + 40f, 134f, 118f);
            g.DrawEllipse(grietaPen, x + 66f, y + 49f, 116f, 100f);
            g.DrawLine(grietaPen, x + 106f, y + 68f, x + 91f, y + 102f);
            g.DrawLine(grietaPen, x + 91f, y + 102f, x + 123f, y + 119f);
            g.DrawLine(grietaPen, x + 123f, y + 119f, x + 147f, y + 83f);
            g.DrawLine(grietaPen, x + 147f, y + 83f, x + 170f, y + 112f);

            float estadoAlerta = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.8f + 2.4f);
            if (estadoAlerta > 0.18f)
                g.FillRectangle(estadoAlerta > 0.78f ? residuoVioletaBrush : residuoVioletaTenueBrush,
                    x + 26f, y + 24f, 18f, 3f);
            g.FillRectangle(ruinaLejanaBrush, x + 198f, y + 28f, 22f, 66f);
            g.DrawRectangle(grietaPen, x + 198f, y + 28f, 22f, 66f);
            g.FillRectangle(residuoCianTenueBrush, x + 204f, y + 40f, 10f, 2f);
            g.FillRectangle(residuoCianTenueBrush, x + 204f, y + 51f, 10f, 2f);
            g.FillRectangle(residuoCianTenueBrush, x + 204f, y + 62f, 10f, 2f);
            g.DrawLine(grietaPen, x + 28f, y + 177f, x + 77f, y + 177f);
            g.DrawLine(grietaPen, x + 171f, y + 177f, x + 219f, y + 177f);
        }

        private void DibujarConducciones(Graphics g)
        {
            for (int x = -240; x < AnchoNivel + 640f; x += 640)
            {
                // Ductos anchos del plano cercano: segmentos separados y codos visibles.
                g.FillRectangle(arquitecturaMediaBrush, x, 106f, 210f, 16f);
                g.FillRectangle(arquitecturaMediaBrush, x + 252f, 106f, 258f, 16f);
                g.DrawLine(grietaPen, x, 106f, x + 210f, 106f);
                g.DrawLine(grietaPen, x + 252f, 106f, x + 510f, 106f);
                g.DrawLine(tenuePen, x + 8f, 119f, x + 201f, 119f);
                g.DrawLine(tenuePen, x + 260f, 119f, x + 502f, 119f);
                g.FillRectangle(sombraBrush, x + 88f, 101f, 30f, 26f);
                g.DrawRectangle(grietaPen, x + 88f, 101f, 30f, 26f);
                g.FillRectangle(sombraBrush, x + 365f, 101f, 30f, 26f);
                g.DrawRectangle(grietaPen, x + 365f, 101f, 30f, 26f);

                g.DrawLine(tenuePen, x, 116f, x + 210f, 116f);
                g.DrawLine(tenuePen, x + 252f, 116f, x + 510f, 116f);
                g.DrawLine(grietaPen, x + 208f, 108f, x + 208f, 124f);
                g.DrawLine(grietaPen, x + 510f, 108f, x + 510f, 124f);
                g.DrawBezier(grietaPen,
                    new PointF(x + 120f, 116f), new PointF(x + 140f, 148f),
                    new PointF(x + 175f, 151f), new PointF(x + 194f, 183f));
                g.DrawBezier(tenuePen,
                    new PointF(x + 430f, 122f), new PointF(x + 424f, 155f),
                    new PointF(x + 398f, 166f), new PointF(x + 400f, 211f));
                g.DrawLine(grietaPen, x + 112f, 127f, x + 112f, 145f);
                g.DrawLine(grietaPen, x + 402f, 126f, x + 402f, 148f);

                // Un pulso recorre lentamente la conducción sin afectar al espacio jugable.
                float avance = (float)((tiempoAnimacion * 34f + (x + 240) * 0.37f) % 462f);
                float pulsoX = x + 30f + avance;
                g.FillRectangle(residuoCianTenueBrush, pulsoX - 5f, 113f, 11f, 6f);
                g.FillRectangle(residuoCianBrush, pulsoX - 1f, 114f, 3f, 3f);
            }
        }

        private void DibujarResiduosDigitales(Graphics g)
        {
            // Luciérnagas débiles en torno a la fractura, con deriva determinista y lenta.
            for (int indice = 0; indice < luciernagaX.Length; indice++)
            {
                double fase = tiempoAnimacion * (0.13f + (indice % 4) * 0.018f) + indice * 1.73f;
                float deriva = luciernagaDeriva[indice];
                float x = luciernagaX[indice] + (float)Math.Sin(fase) * deriva
                    + (float)Math.Sin(fase * 0.43f + indice) * 2f;
                float y = luciernagaY[indice] + (float)Math.Sin(fase * 0.77f + indice * 0.61f) * deriva;
                float intensidad = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.42f + indice * 1.37f);
                float tamano = 1.7f + (indice % 3) * 0.55f;

                Brush luz = indice % 9 == 0
                    ? (intensidad > 0.82f ? residuoBlancoBrush : residuoCianTenueBrush)
                    : indice % 5 == 1
                        ? (intensidad > 0.78f ? residuoVioletaBrush : residuoVioletaTenueBrush)
                        : indice % 4 == 2
                            ? (intensidad > 0.80f ? residuoAzulBrush : residuoCianTenueBrush)
                            : (intensidad > 0.80f ? residuoCianBrush : residuoCianTenueBrush);
                g.FillEllipse(luz, x, y, tamano, tamano);
            }

            DibujarFragmentosDimensionales(g);

            // Tres destellos breves y desfasados; el umbral alto los hace poco frecuentes.
            for (int indice = 0; indice < 3; indice++)
            {
                float pulso = (float)Math.Sin(tiempoAnimacion * 0.72f + indice * 2.31f);
                if (pulso > 0.985f)
                {
                    float x = 704f + indice * 127f + (float)Math.Sin(tiempoAnimacion * 0.31f + indice) * 5f;
                    float y = 146f + indice * 71f;
                    g.DrawLine(nucleoGrietaPen, x, y, x + 6f, y - 3f);
                    g.FillEllipse(residuoBlancoBrush, x + 4f, y - 4f, 2f, 2f);
                }
            }
        }

        private void DibujarFragmentosDimensionales(Graphics g)
        {
            for (int indice = 0; indice < fragmentosDimensionales.Length; indice++)
            {
                float fase = (float)tiempoAnimacion;
                float angulo = fase * (0.075f + indice * 0.009f) + indice * 1.17f;
                float coseno = (float)Math.Cos(angulo);
                float seno = (float)Math.Sin(angulo);
                float centroX = fragmentoResiduoX[indice] + (float)Math.Sin(fase * 0.16f + indice) * 4f;
                float centroY = fragmentoResiduoY[indice] + (float)Math.Sin(fase * 0.13f + indice * 0.8f) * 5f;
                float tamano = fragmentoResiduoTamano[indice];
                float[] forma = formaFragmentoResiduo[indice];
                PointF[] puntos = fragmentosDimensionales[indice];

                for (int vertice = 0; vertice < puntos.Length; vertice++)
                {
                    float localX = forma[vertice * 2] * tamano;
                    float localY = forma[vertice * 2 + 1] * tamano;
                    puntos[vertice] = new PointF(
                        centroX + localX * coseno - localY * seno,
                        centroY + localX * seno + localY * coseno);
                }

                g.FillPolygon(indice % 2 == 0 ? residuoVioletaTenueBrush : residuoAzulBrush, puntos);
                g.DrawPolygon(indice % 2 == 0 ? fragmentoVioletaPen : fragmentoCianPen, puntos);
            }
        }

        private void DibujarEscombrosSuspendidos(Graphics g)
        {
            // Restos pequeños de maquinaria flotan junto a la grieta en el plano lejano.
            for (int indice = 0; indice < escombrosSuspendidos.Length; indice++)
            {
                float fase = (float)tiempoAnimacion;
                float angulo = fase * (0.045f + indice * 0.008f) + indice * 1.41f;
                float coseno = (float)Math.Cos(angulo);
                float seno = (float)Math.Sin(angulo);
                float centroX = escombroX[indice] + (float)Math.Sin(fase * 0.17f + indice * 1.6f) * 4f;
                float centroY = escombroY[indice] + (float)Math.Sin(fase * 0.14f + indice * 0.9f) * 6f;
                float escala = escombroTamano[indice] * (0.96f + 0.04f * (float)Math.Sin(fase * 0.32f + indice));
                float[] forma = formaEscombro[indice];
                PointF[] puntos = escombrosSuspendidos[indice];

                for (int vertice = 0; vertice < puntos.Length; vertice++)
                {
                    float localX = forma[vertice * 2] * escala;
                    float localY = forma[vertice * 2 + 1] * escala;
                    puntos[vertice] = new PointF(
                        centroX + localX * coseno - localY * seno,
                        centroY + localX * seno + localY * coseno);
                }

                g.FillPolygon(indice % 2 == 0 ? residuoAzulBrush : residuoVioletaTenueBrush, puntos);
                g.DrawPolygon(indice % 2 == 0 ? fragmentoCianPen : fragmentoVioletaPen, puntos);
                g.DrawLine(nucleoGrietaPen, puntos[0], puntos[2]);
            }
        }

        private void DibujarDistorsionesEspaciales(Graphics g)
        {
            // Pliegues de refracción separados e irregulares; no forman anillos cerrados.
            float onda = (float)Math.Sin(tiempoAnimacion * 0.38f)
                * (3f + respuestaVisualGrieta * 4f);
            float contrafase = (float)Math.Sin(tiempoAnimacion * 0.31f + 1.7f)
                * (2f + respuestaVisualGrieta * 3f);

            g.DrawBezier(nucleoGrietaPen,
                629f, 138f + onda, 650f, 117f + contrafase,
                675f, 151f + onda, 698f, 125f + contrafase);
            g.DrawBezier(tenuePen,
                708f, 137f + onda, 721f, 126f + contrafase,
                738f, 151f + onda, 751f, 132f + contrafase);

            g.DrawBezier(tenuePen,
                912f, 211f + contrafase, 931f, 188f + onda,
                954f, 223f + contrafase, 978f, 199f + onda);
            g.DrawBezier(nucleoGrietaPen,
                957f, 310f + onda, 976f, 287f + contrafase,
                1004f, 324f + onda, 1028f, 301f + contrafase);

            // Cortes cortos dan la impresión de líneas de fachada desviadas por la lente.
            g.DrawLine(tenuePen, 613f, 178f + onda, 654f, 178f + onda);
            g.DrawLine(nucleoGrietaPen, 659f, 181f + contrafase, 689f, 181f + contrafase);
            g.DrawLine(nucleoGrietaPen, 929f, 265f + onda, 960f, 265f + onda);
            g.DrawLine(tenuePen, 967f, 269f + contrafase, 1001f, 269f + contrafase);

            if (respuestaVisualGrieta > 0.02f)
            {
                int intensidad = (int)(respuestaVisualGrieta * 92f);
                distorsionTransicionPen.Color = Color.FromArgb(intensidad, 102, 220, 255);
                g.DrawBezier(distorsionTransicionPen,
                    667f, 216f + onda, 686f, 195f + contrafase,
                    706f, 229f + onda, 725f, 207f + contrafase);
                g.DrawBezier(distorsionTransicionPen,
                    895f, 335f + contrafase, 916f, 313f + onda,
                    941f, 348f + contrafase, 963f, 326f + onda);
            }
        }

        private void DibujarFiltracionesDimension(Graphics g)
        {
            // Tres apariciones de borde alfa suave, con fases distintas y cerca de la abertura.
            for (int indice = 0; indice < filtracionX.Length; indice++)
            {
                float fase = (float)tiempoAnimacion * 0.48f + indice * 2.17f;
                float vida = Math.Max(0f, (float)Math.Sin(fase));
                int alpha = (int)(vida * (88f + respuestaVisualGrieta * 30f));
                if (alpha < 3)
                    continue;

                float centroX = filtracionX[indice] + (float)Math.Sin(fase * 0.53f) * 3f;
                float centroY = filtracionY[indice] + (float)Math.Sin(fase * 0.71f + indice) * 4f;
                float ancho = filtracionTamano[indice] * (0.65f + vida * 0.55f);
                PointF[] puntos = formasFiltracion[indice];
                puntos[0] = new PointF(centroX - ancho * 0.72f, centroY - ancho * 0.18f);
                puntos[1] = new PointF(centroX - ancho * 0.04f, centroY - ancho * 0.62f);
                puntos[2] = new PointF(centroX + ancho * 0.80f, centroY + ancho * 0.12f);
                puntos[3] = new PointF(centroX + ancho * 0.08f, centroY + ancho * 0.46f);

                bool violeta = indice == 1;
                SolidBrush relleno = violeta ? filtracionVioletaBrush : filtracionCianBrush;
                Pen borde = violeta ? filtracionVioletaPen : filtracionCianPen;
                relleno.Color = Color.FromArgb(alpha, violeta ? 157 : 0, violeta ? 93 : 196, 242);
                borde.Color = Color.FromArgb(Math.Min(150, alpha + 24), violeta ? 180 : 88,
                    violeta ? 112 : 214, 255);
                g.FillPolygon(relleno, puntos);
                g.DrawPolygon(borde, puntos);
            }
        }

        private void DibujarHitoResonador(Graphics g)
        {
            // Gran anillo de comunicaciones roto, alto y lejano: funciona como silueta de referencia.
            const float centroX = 660f;
            const float centroY = 282f;
            g.DrawArc(tenuePen, centroX - 142f, centroY - 104f, 284f, 208f, 198f, 104f);
            g.DrawArc(tenuePen, centroX - 142f, centroY - 104f, 284f, 208f, 18f, 62f);
            g.DrawArc(grietaPen, centroX - 112f, centroY - 82f, 224f, 164f, 42f, 104f);
            g.DrawLine(tenuePen, centroX - 118f, centroY + 20f, centroX - 178f, 408f);
            g.DrawLine(tenuePen, centroX + 118f, centroY + 20f, centroX + 174f, 408f);
            g.DrawLine(grietaPen, centroX - 178f, 408f, centroX + 174f, 408f);
            g.DrawLine(grietaPen, centroX, centroY - 100f, centroX, 171f);
            g.FillRectangle(arquitecturaMediaBrush, centroX - 8f, 337f, 16f, 71f);

            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 0.72f);
            Brush nucleo = pulso > 0.62f ? residuoCianBrush : residuoCianTenueBrush;
            g.FillEllipse(nucleo, centroX - 7f, centroY - 7f, 14f, 14f);
            g.FillRectangle(residuoVioletaTenueBrush, centroX - 2f, centroY - 112f, 4f, 18f);
        }

        private void DibujarSuelo(Graphics g)
        {
            foreach (RectangleF plataforma in PlataformasActivas)
            {
                if (plataforma.Top >= SueloY)
                {
                    g.FillRectangle(sueloBrush, plataforma);
                    g.FillRectangle(pisoInteriorBrush, plataforma.Left,
                        plataforma.Top + 4f, plataforma.Width, 14f);
                    g.FillRectangle(cianBrush, plataforma.Left, plataforma.Top,
                        plataforma.Width, 3f);

                    for (float x = plataforma.Left + 24f; x < plataforma.Right; x += 128f)
                    {
                        g.DrawLine(tenuePen, x, plataforma.Top + 4f, x, plataforma.Top + 18f);
                        g.FillRectangle(detalleBrush, x + 8f, plataforma.Top + 8f, 3f, 2f);
                        g.DrawLine(grietaPen, x + 7f, SueloY + 22f,
                            x - 38f, AltoVista);
                        g.DrawLine(tenuePen, x + 2f, SueloY + 25f,
                            x + 28f, SueloY + 25f);
                    }
                }
                else
                {
                    g.FillRectangle(arquitecturaMediaBrush, plataforma);
                    g.FillRectangle(metalBrush, plataforma.Left + 1f,
                        plataforma.Top + 4f, plataforma.Width - 2f, plataforma.Height - 5f);
                    g.FillRectangle(cianBrush, plataforma.Left, plataforma.Top,
                        plataforma.Width, 3f);
                    g.DrawLine(cianPen, plataforma.Left + 1f, plataforma.Top + 0.5f,
                        plataforma.Right - 1f, plataforma.Top + 0.5f);
                    g.FillRectangle(violetaBrush, plataforma.Left + 10f,
                        plataforma.Bottom - 2f, plataforma.Width - 20f, 1f);
                    g.FillRectangle(residuoCianTenueBrush, plataforma.Left + 8f,
                        plataforma.Bottom, plataforma.Width - 16f, 3f);

                    for (float x = plataforma.Left + 24f; x < plataforma.Right - 8f; x += 64f)
                    {
                        g.FillRectangle(sueloBrush, x, plataforma.Top + 9f, 20f, 5f);
                        g.DrawLine(tenuePen, x + 3f, plataforma.Top + 7f,
                            x + 18f, plataforma.Top + 7f);
                    }

                    g.DrawLine(tenuePen, plataforma.Left + 4f, plataforma.Bottom - 1f,
                        plataforma.Right - 4f, plataforma.Bottom - 1f);
                }
            }
        }

        private void DibujarPuerta(Graphics g)
        {
            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 1.1f);
            g.FillRectangle(residuoCianTenueBrush, puertaFinal.X - 5f, puertaFinal.Y - 5f,
                puertaFinal.Width + 10f, puertaFinal.Height + 10f);
            g.FillRectangle(panelBrush, puertaFinal);
            g.FillRectangle(obsidianaBrush, puertaFinal.X + 10f, puertaFinal.Y + 18f,
                puertaFinal.Width - 20f, puertaFinal.Height - 20f);
            g.DrawRectangle(cianPen, puertaFinal.X, puertaFinal.Y,
                puertaFinal.Width, puertaFinal.Height);
            g.DrawRectangle(tenuePen, puertaFinal.X + 8f, puertaFinal.Y + 8f,
                puertaFinal.Width - 16f, puertaFinal.Height - 8f);
            g.FillRectangle(pulso > 0.65f ? residuoCianBrush : residuoCianTenueBrush,
                puertaFinal.Left + 15f, puertaFinal.Top + 27f, puertaFinal.Width - 30f, 3f);
            g.FillRectangle(residuoVioletaTenueBrush, puertaFinal.Left + 15f,
                puertaFinal.Top + 38f, puertaFinal.Width - 30f, 2f);
            g.DrawLine(grietaPen, puertaFinal.Left + 18f, puertaFinal.Top + 63f,
                puertaFinal.Left + 35f, puertaFinal.Top + 80f);
            g.DrawLine(grietaPen, puertaFinal.Right - 18f, puertaFinal.Top + 63f,
                puertaFinal.Right - 35f, puertaFinal.Top + 80f);
            g.FillRectangle(residuoVioletaTenueBrush, puertaFinal.Left - 8f,
                puertaFinal.Top + 20f, 5f, 20f);
            g.FillRectangle(pulso > 0.6f ? residuoCianBrush : residuoCianTenueBrush,
                puertaFinal.Right + 3f, puertaFinal.Top + 20f, 5f, 20f);
            g.FillRectangle(violetaBrush, puertaFinal.Left + 8f,
                puertaFinal.Bottom - 20f, 6f, 12f);
            g.FillRectangle(cianBrush, puertaFinal.Right - 14f,
                puertaFinal.Bottom - 20f, 6f, 12f);
            g.FillRectangle(panelBrush, puertaFinal.Left + 7f, puertaFinal.Top - 25f,
                puertaFinal.Width - 14f, 18f);
            g.DrawString("01 // SALIDA", identificadorFont, blancoBrush,
                puertaFinal.Left + 5f, puertaFinal.Top - 23f);

            // Tres marcas discretas sobre el último tramo orientan hacia la compuerta.
            for (float marcaX = puertaFinal.Left - 112f; marcaX < puertaFinal.Left - 8f; marcaX += 36f)
            {
                float y = SueloY - 12f;
                g.DrawLine(tenuePen, marcaX, y, marcaX + 10f, y + 5f);
                g.DrawLine(tenuePen, marcaX + 10f, y + 5f, marcaX, y + 10f);
            }
        }
    }
}

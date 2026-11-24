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
        protected override bool IsInputKey(Keys keyData)
        {
            Keys tecla = keyData & Keys.KeyCode;
            if (tecla == Keys.Left || tecla == Keys.Right || tecla == Keys.Up ||
                tecla == Keys.Down || tecla == Keys.Escape || tecla == Keys.Enter || tecla == Keys.Space)
                return true;

            return base.IsInputKey(keyData);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            PointF punto = ConvertirPuntoCliente(e.Location);
            if (estadoInterfaz == EstadoInterfaz.MenuPrincipal)
            {
                for (int i = 0; i < botonesMenuPrincipal.Length; i++)
                {
                    if (!botonesMenuPrincipal[i].Contains(punto) || seleccionMenu == i)
                        continue;
                    seleccionMenu = i;
                    Invalidate();
                    break;
                }
            }
            else if (estadoInterfaz == EstadoInterfaz.Pausa)
            {
                for (int i = 0; i < botonesPausa.Length; i++)
                {
                    if (!botonesPausa[i].Contains(punto) || seleccionPausa == i)
                        continue;
                    seleccionPausa = i;
                    Invalidate();
                    break;
                }
            }
            else if (derrotado || demoCompletada)
            {
                RectangleF[] botones = demoCompletada ? botonesVictoria : botonesResultado;
                for (int i = 0; i < botones.Length; i++)
                {
                    if (!botones[i].Contains(punto) || seleccionResultado == i)
                        continue;
                    seleccionResultado = i;
                    Invalidate();
                    break;
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            PointF punto = ConvertirPuntoCliente(e.Location);
            if (estadoInterfaz == EstadoInterfaz.MenuPrincipal)
            {
                for (int i = 0; i < botonesMenuPrincipal.Length; i++)
                {
                    if (!botonesMenuPrincipal[i].Contains(punto))
                        continue;
                    seleccionMenu = i;
                    EjecutarOpcionMenuPrincipal(i);
                    break;
                }
            }
            else if (estadoInterfaz == EstadoInterfaz.Controles)
            {
                if (botonVolverControles.Contains(punto))
                    estadoInterfaz = EstadoInterfaz.MenuPrincipal;
            }
            else if (estadoInterfaz == EstadoInterfaz.Pausa)
            {
                for (int i = 0; i < botonesPausa.Length; i++)
                {
                    if (!botonesPausa[i].Contains(punto))
                        continue;
                    seleccionPausa = i;
                    EjecutarOpcionPausa(i);
                    break;
                }
            }
            else if (derrotado || demoCompletada)
            {
                RectangleF[] botones = demoCompletada ? botonesVictoria : botonesResultado;
                for (int i = 0; i < botones.Length; i++)
                {
                    if (!botones[i].Contains(punto))
                        continue;
                    seleccionResultado = i;
                    EjecutarOpcionResultado(i);
                    break;
                }
            }

            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && teclaEscapePulsada)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }
            if (e.KeyCode == Keys.Escape)
                teclaEscapePulsada = true;

            if (estadoInterfaz == EstadoInterfaz.MenuPrincipal)
            {
                ProcesarEntradaMenu(e, botonesMenuPrincipal.Length, ref seleccionMenu,
                    EjecutarOpcionMenuPrincipal);
                base.OnKeyDown(e);
                return;
            }

            if (estadoInterfaz == EstadoInterfaz.Introduccion)
            {
                if (e.KeyCode == Keys.Escape)
                    IniciarJuegoTrasIntroduccion();
                else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) &&
                    !teclaConfirmacionPulsada)
                {
                    teclaConfirmacionPulsada = true;
                    AvanzarIntroduccion();
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            if (estadoInterfaz == EstadoInterfaz.Controles)
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter)
                    estadoInterfaz = EstadoInterfaz.MenuPrincipal;
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            if (estadoInterfaz == EstadoInterfaz.Pausa)
            {
                if (e.KeyCode == Keys.Escape)
                    ReanudarPartida();
                else
                    ProcesarEntradaMenu(e, botonesPausa.Length, ref seleccionPausa,
                        EjecutarOpcionPausa);
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            if (derrotado || demoCompletada)
            {
                if (e.KeyCode == Keys.R)
                {
                    ReiniciarPartida();
                    NotificarMusicaMapaActual();
                }
                else if (e.KeyCode == Keys.Escape)
                    VolverAlMenu();
                else
                    ProcesarEntradaMenu(e, botonesResultado.Length, ref seleccionResultado,
                        EjecutarOpcionResultado);
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            if (e.KeyCode == Keys.Escape && estadoInterfaz == EstadoInterfaz.Jugando)
            {
                estadoInterfaz = EstadoInterfaz.Pausa;
                seleccionPausa = 0;
                CapturarTeclasMantenidas();
                LimpiarTeclasDeJuego();
                Invalidate();
                e.Handled = true;
                e.SuppressKeyPress = true;
                base.OnKeyDown(e);
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.A:
                case Keys.Left:
                    if (PuedeMoverse && !bloquearIzquierdaHastaSoltar)
                    {
                        izquierdaPulsada = true;
                        mirandoDerecha = false;
                    }
                    e.Handled = true;
                    break;

                case Keys.D:
                case Keys.Right:
                    if (PuedeMoverse && !bloquearDerechaHastaSoltar)
                    {
                        derechaPulsada = true;
                        mirandoDerecha = true;
                    }
                    e.Handled = true;
                    break;

                case Keys.Space:
                    if (PuedeMoverse && !saltoPulsado && !bloquearSaltoHastaSoltar)
                    {
                        saltoPulsado = true;
                        if (enSuelo)
                        {
                            velocidadY = ImpulsoSalto;
                            enSuelo = false;
                        }
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.J:
                    if (PuedeMoverse && !teclaAtaquePulsada && !bloquearAtaqueHastaSoltar)
                    {
                        teclaAtaquePulsada = true;
                        IniciarAtaque();
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.R:
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.E:
                    if (!teclaInteraccionPulsada && !bloquearInteraccionHastaSoltar)
                    {
                        teclaInteraccionPulsada = true;
                        if (PuedeMoverse && ecoEnZonaRegistro &&
                            ((mapaActual == MapaActivo.CiudadEnColapso && !registroCiudadLeido) ||
                             (mapaActual == MapaActivo.RealidadHostil && !registroRealidadLeido)))
                        {
                            MostrarRegistroNarrativo(mapaActual);
                        }
                        else if (PuedeMoverse && mapaActual == MapaActivo.CiudadEnColapso && ecoEnZonaGrieta &&
                            estadoTransicionGrieta == EstadoTransicionGrieta.Inactiva)
                        {
                            estadoTransicionGrieta = EstadoTransicionGrieta.Activacion;
                            tiempoEtapaGrieta = 0f;
                        }
                        else if (PuedeMoverse && mapaActual == MapaActivo.RealidadHostil && ecoEnZonaObjetivo)
                        {
                            CompletarDemo();
                        }
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
            }

            base.OnKeyDown(e);
        }

        private void ProcesarEntradaMenu(KeyEventArgs e, int cantidadOpciones,
            ref int seleccion, Action<int> ejecutar)
        {
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W)
                seleccion = (seleccion + cantidadOpciones - 1) % cantidadOpciones;
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S)
                seleccion = (seleccion + 1) % cantidadOpciones;
            else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && !teclaConfirmacionPulsada)
            {
                teclaConfirmacionPulsada = true;
                ejecutar(seleccion);
            }
            else if (e.KeyCode == Keys.Escape && estadoInterfaz == EstadoInterfaz.MenuPrincipal)
            {
                FindForm()?.Close();
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            Invalidate();
        }

        private void EjecutarOpcionMenuPrincipal(int opcion)
        {
            switch (opcion)
            {
                case 0:
                    MusicaMenuSolicitada?.Invoke(false);
                    ReiniciarPartida();
                    lineaIntroduccion = 0;
                    tiempoIntroduccion = 0f;
                    estadoInterfaz = EstadoInterfaz.Introduccion;
                    reloj.Restart();
                    break;
                case 1:
                    BaseDatosSolicitada?.Invoke();
                    break;
                case 2:
                    estadoInterfaz = EstadoInterfaz.Controles;
                    break;
                case 3:
                    FindForm()?.Close();
                    break;
            }
        }

        private void AvanzarIntroduccion()
        {
            if (lineaIntroduccion >= textoIntroduccion.Length - 1)
            {
                IniciarJuegoTrasIntroduccion();
                return;
            }

            lineaIntroduccion++;
            tiempoIntroduccion = lineaIntroduccion * DuracionLineaIntroduccion;
        }

        private void IniciarJuegoTrasIntroduccion()
        {
            estadoInterfaz = EstadoInterfaz.Jugando;
            tiempoIntroduccion = 0f;
            acumulador = 0d;
            reloj.Restart();
            NotificarMusicaMapaActual();
        }

        private void EjecutarOpcionPausa(int opcion)
        {
            switch (opcion)
            {
                case 0:
                    ReanudarPartida();
                    break;
                case 1:
                    ReiniciarPartida();
                    estadoInterfaz = EstadoInterfaz.Jugando;
                    reloj.Restart();
                    NotificarMusicaMapaActual();
                    break;
                case 2:
                    VolverAlMenu();
                    break;
                case 3:
                    GestionarPartidasSolicitada?.Invoke();
                    break;
            }
        }

        private void EjecutarOpcionResultado(int opcion)
        {
            if (opcion == 0)
            {
                ReiniciarPartida();
                estadoInterfaz = EstadoInterfaz.Jugando;
                reloj.Restart();
                NotificarMusicaMapaActual();
            }
            else
                VolverAlMenu();
        }

        private void ReanudarPartida()
        {
            LimpiarTeclasDeJuego();
            estadoInterfaz = EstadoInterfaz.Jugando;
            reloj.Restart();
        }

        private void VolverAlMenu()
        {
            ReiniciarPartida();
            LimpiarTeclasDeJuego();
            seleccionMenu = 0;
            estadoInterfaz = EstadoInterfaz.MenuPrincipal;
            reloj.Restart();
            MusicaMenuSolicitada?.Invoke(true);
        }

        private PointF ConvertirPuntoCliente(Point punto)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return PointF.Empty;

            float escala = Math.Min(ClientSize.Width / AnchoVista, ClientSize.Height / AltoVista);
            float margenX = (ClientSize.Width - AnchoVista * escala) / 2f;
            float margenY = (ClientSize.Height - AltoVista * escala) / 2f;
            return new PointF((punto.X - margenX) / escala, (punto.Y - margenY) / escala);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.A:
                case Keys.Left:
                    izquierdaPulsada = false;
                    bloquearIzquierdaHastaSoltar = false;
                    e.Handled = true;
                    break;

                case Keys.D:
                case Keys.Right:
                    derechaPulsada = false;
                    bloquearDerechaHastaSoltar = false;
                    e.Handled = true;
                    break;

                case Keys.Space:
                    saltoPulsado = false;
                    bloquearSaltoHastaSoltar = false;
                    teclaConfirmacionPulsada = false;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.J:
                    teclaAtaquePulsada = false;
                    bloquearAtaqueHastaSoltar = false;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.E:
                    teclaInteraccionPulsada = false;
                    bloquearInteraccionHastaSoltar = false;
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.Enter:
                    teclaConfirmacionPulsada = false;
                    e.Handled = true;
                    break;

                case Keys.Escape:
                    teclaEscapePulsada = false;
                    e.Handled = true;
                    break;
            }

            base.OnKeyUp(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            izquierdaPulsada = false;
            derechaPulsada = false;
            saltoPulsado = false;
            teclaAtaquePulsada = false;
            teclaInteraccionPulsada = false;
            teclaConfirmacionPulsada = false;
            teclaEscapePulsada = false;
            base.OnLostFocus(e);
        }

        private void DibujarFondoMenu(Graphics g)
        {
            overlayMenuBrush.Color = Color.FromArgb(206, 4, 7, 18);
            g.FillRectangle(fondoBrush, 0f, 0f, AnchoVista, AltoVista);
            DibujarFondoTecnologico(g);
            g.FillRectangle(overlayMenuBrush, 0f, 0f, AnchoVista, AltoVista);
            DibujarAmbienteMenu(g);
            g.DrawLine(cianPen, 98f, 302f, 1182f, 302f);
            g.DrawLine(violetaPen, 98f, 305f, 410f, 305f);
            g.DrawLine(tenuePen, 118f, 636f, 1162f, 636f);
            g.DrawString("NOCTRYX", tituloMenuFont, cianBrush, 118f, 116f);
            g.DrawString("SYSTEM COLLAPSE", subtituloMenuFont, blancoBrush, 126f, 204f);
            g.DrawString("PROTOCOLO DE SUPERVIVENCIA  //  SECTOR 01",
                hudFont, violetaBrush, 128f, 260f);
        }

        private void DibujarAmbienteMenu(Graphics g)
        {
            float pulso = 0.5f + 0.5f * (float)Math.Sin(tiempoAnimacion * 1.1);
            float centroX = 1015f + (float)Math.Sin(tiempoAnimacion * 0.17) * 9f;
            haloGrietaMenuPen.Width = 13f + pulso * 7f;
            haloGrietaMenuPen.Color = Color.FromArgb(15 + (int)(pulso * 17f), 0, 207, 255);

            for (int i = 0; i < trazadoGrietaMenu.Length; i++)
            {
                float t = i / (float)(trazadoGrietaMenu.Length - 1);
                float y = 42f + t * 286f;
                float zigzag = ((i & 1) == 0 ? -1f : 1f) * (17f + (i % 3) * 8f);
                float deriva = (float)Math.Sin(tiempoAnimacion * 0.42 + i * 1.3) * 3.5f;
                trazadoGrietaMenu[i] = new PointF(centroX + zigzag + deriva, y);
            }

            for (int i = 0; i < trazadoGrietaMenu.Length - 1; i++)
            {
                g.DrawLine(haloGrietaMenuPen, trazadoGrietaMenu[i], trazadoGrietaMenu[i + 1]);
                Pen borde = (i % 3 == 1) ? grietaMenuCianPen : grietaMenuVioletaPen;
                g.DrawLine(borde, trazadoGrietaMenu[i], trazadoGrietaMenu[i + 1]);
            }

            for (int i = 0; i < particulasMenuX.Length; i++)
            {
                float fase = (float)(tiempoAnimacion * 0.52) + particulasMenuFase[i];
                float x = particulasMenuX[i] + (float)Math.Sin(fase * 0.7f) * 5f;
                float y = particulasMenuY[i] + (float)Math.Sin(fase) * 8f;
                float tamano = 2f + (i % 3);
                Brush brillo = (i % 3) switch
                {
                    0 => residuoCianBrush,
                    1 => residuoVioletaBrush,
                    _ => residuoBlancoBrush
                };
                g.FillEllipse(brillo, x, y, tamano, tamano);
            }

            // Un fragmento angular de baja opacidad acompaña el pulso de la grieta.
            PointF fragmento = trazadoGrietaMenu[3];
            g.DrawLine(grietaMenuCianPen, fragmento.X - 20f, fragmento.Y - 13f,
                fragmento.X + 8f, fragmento.Y - 20f);
            g.DrawLine(grietaMenuVioletaPen, fragmento.X + 8f, fragmento.Y - 20f,
                fragmento.X + 18f, fragmento.Y + 7f);
            g.DrawLine(grietaMenuCianPen, fragmento.X + 18f, fragmento.Y + 7f,
                fragmento.X - 11f, fragmento.Y + 14f);
        }

        private void DibujarMenuPrincipal(Graphics g)
        {
            DibujarFondoMenu(g);
            DibujarBotonInterfaz(g, botonesMenuPrincipal[0], "JUGAR", seleccionMenu == 0);
            DibujarBotonInterfaz(g, botonesMenuPrincipal[1], "PARTIDAS GUARDADAS", seleccionMenu == 1);
            DibujarBotonInterfaz(g, botonesMenuPrincipal[2], "CONTROLES", seleccionMenu == 2);
            DibujarBotonInterfaz(g, botonesMenuPrincipal[3], "SALIR", seleccionMenu == 3);
            g.DrawString("ENTER / CLIC PARA SELECCIONAR    ↑ ↓ NAVEGAR",
                controlesMenuFont, blancoBrush, 430f, 658f);
        }

        private void DibujarMenuControles(Graphics g)
        {
            DibujarFondoMenu(g);
            g.DrawString("CONTROLES", subtituloMenuFont, cianBrush, 492f, 330f);
            g.DrawString("A / ←   MOVER A LA IZQUIERDA", controlesMenuFont, blancoBrush, 430f, 374f);
            g.DrawString("D / →   MOVER A LA DERECHA", controlesMenuFont, blancoBrush, 430f, 406f);
            g.DrawString("ESPACIO  SALTAR", controlesMenuFont, blancoBrush, 430f, 438f);
            g.DrawString("J        ATACAR", controlesMenuFont, blancoBrush, 430f, 470f);
            g.DrawString("E        INTERACTUAR", controlesMenuFont, blancoBrush, 430f, 502f);
            g.DrawString("ESC      PAUSAR / CONTINUAR", controlesMenuFont, blancoBrush, 430f, 534f);
            DibujarBotonInterfaz(g, botonVolverControles, "VOLVER", true);
        }

        private void DibujarIntroduccion(Graphics g)
        {
            g.FillRectangle(fondoBrush, 0f, 0f, AnchoVista, AltoVista);
            DibujarFondoTecnologico(g);
            overlayMenuBrush.Color = Color.FromArgb(218, 4, 7, 18);
            g.FillRectangle(overlayMenuBrush, 0f, 0f, AnchoVista, AltoVista);
            g.DrawLine(cianPen, 140f, 242f, 1140f, 242f);
            g.DrawLine(violetaPen, 140f, 245f, 420f, 245f);
            g.DrawString("SISTEMA NOCTRYX // PROTOCOLO DE EMERGENCIA",
                subtituloMenuFont, cianLuzBrush, 140f, 195f);

            string linea = textoIntroduccion[Math.Clamp(lineaIntroduccion, 0, textoIntroduccion.Length - 1)];
            SizeF medida = g.MeasureString(linea, subtituloMenuFont);
            g.DrawString(linea, subtituloMenuFont, blancoBrush,
                (AnchoVista - medida.Width) * 0.5f, 344f);

            float anchoProgreso = 1000f * Math.Clamp(tiempoIntroduccion / DuracionIntroduccion, 0f, 1f);
            g.FillRectangle(sombraBrush, 140f, 418f, 1000f, 4f);
            if (anchoProgreso > 0f)
                g.FillRectangle(cianBrush, 140f, 418f, anchoProgreso, 3f);
            g.DrawString("ENTER / ESPACIO  CONTINUAR       ESC  OMITIR",
                controlesMenuFont, violetaBrush, 386f, 474f);
        }

        private void DibujarBotonInterfaz(Graphics g, RectangleF limites, string texto, bool seleccionado)
        {
            g.FillRectangle(seleccionado ? rellenoBotonSeleccionadoBrush : rellenoBotonBrush, limites);
            g.DrawRectangle(seleccionado ? cianPen : tenuePen,
                limites.X, limites.Y, limites.Width, limites.Height);
            SizeF tamano = g.MeasureString(texto, opcionMenuFont);
            g.DrawString(texto, opcionMenuFont,
                seleccionado ? cianLuzBrush : blancoBrush,
                limites.Left + (limites.Width - tamano.Width) * 0.5f,
                limites.Top + (limites.Height - tamano.Height) * 0.5f);
        }

        private void DibujarPanelPausa(Graphics g)
        {
            overlayMenuBrush.Color = Color.FromArgb(188, 4, 7, 18);
            g.FillRectangle(overlayMenuBrush, 0f, 0f, AnchoVista, AltoVista);
            g.DrawString("PAUSA", subtituloMenuFont, cianBrush, 572f, 262f);
            DibujarBotonInterfaz(g, botonesPausa[0], "CONTINUAR", seleccionPausa == 0);
            DibujarBotonInterfaz(g, botonesPausa[1], "REINICIAR", seleccionPausa == 1);
            DibujarBotonInterfaz(g, botonesPausa[2], "VOLVER AL MENÚ", seleccionPausa == 2);
            DibujarBotonInterfaz(g, botonesPausa[3], "GUARDAR / CARGAR", seleccionPausa == 3);
        }

        private void DibujarInterfaz(Graphics g)
        {
            g.DrawString("NOCTRYX // SYSTEM COLLAPSE", tituloFont, cianBrush, 28, 22);
            g.DrawString(demoCompletada
                    ? "DEMO COMPLETADA"
                    : mapaActual == MapaActivo.CiudadEnColapso
                        ? "MAPA 1 // CIUDAD EN COLAPSO"
                        : "MAPA 2 // REALIDAD HOSTIL",
                hudFont, blancoBrush, 30, 48);
            g.DrawString("A / ← IZQUIERDA   D / → DERECHA   ESPACIO SALTAR   J ATACAR   E INTERACTUAR   ESC PAUSA",
                hudFont, violetaBrush, 30, AltoVista - 25);
            g.DrawString(derrotado
                    ? "ESTADO: DERROTADO"
                    : demoCompletada
                        ? "SEÑAL RECUPERADA"
                        : transicionMapaEnCurso
                            ? "ESTADO: CRUCE DIMENSIONAL"
                        : enSuelo ? "ESTADO: EN SUELO" : "ESTADO: EN AIRE",
                identificadorFont, blancoBrush, AnchoVista - 180, 26);

            g.DrawString("INTEGRIDAD", hudFont, blancoBrush, 30, 70);
            g.FillRectangle(sombraBrush, 30f, 88f, 204f, 13f);
            float anchoBarra = 200f * integridadJugador / IntegridadMaximaJugador;
            if (anchoBarra > 0f)
                g.FillRectangle(cianBrush, 32f, 90f, anchoBarra, 9f);
            g.DrawRectangle(tenuePen, 30f, 88f, 204f, 13f);
            g.DrawString($"{integridadJugador}/{IntegridadMaximaJugador}",
                hudFont, blancoBrush, 242f, 87f);
            g.DrawString(mapaActual == MapaActivo.CiudadEnColapso
                    ? "OBJETIVO // CRUZA LA GRIETA (E) O ALCANZA LA SALIDA"
                    : "OBJETIVO // RECUPERA LA SEÑAL (E)",
                hudFont, blancoBrush, 30f, 108f);
            if (invulnerabilidadRestante > 0f && !derrotado)
                g.DrawString("INVULNERABLE", identificadorFont, cianLuzBrush, 325f, 88f);

            bool registroDisponible = ecoEnZonaRegistro &&
                ((mapaActual == MapaActivo.CiudadEnColapso && !registroCiudadLeido) ||
                 (mapaActual == MapaActivo.RealidadHostil && !registroRealidadLeido));
            if (registroDisponible && !derrotado && !demoCompletada)
            {
                float avisoX = Math.Clamp(jugadorX - camaraX + 38f, 8f, AnchoVista - 200f);
                float avisoY = Math.Clamp(jugadorY - 18f, 112f, AltoVista - 30f);
                g.FillRectangle(sombraBrush, avisoX - 4f, avisoY - 2f, 190f, 18f);
                g.DrawString("E — LEER REGISTRO", hudFont, cianLuzBrush, avisoX, avisoY);
            }

            if (!registroDisponible && ecoEnZonaGrieta && !derrotado && !demoCompletada &&
                mapaActual == MapaActivo.CiudadEnColapso &&
                estadoTransicionGrieta == EstadoTransicionGrieta.Inactiva)
            {
                float avisoX = Math.Clamp(jugadorX - camaraX + 48f, 8f, AnchoVista - 150f);
                float avisoY = Math.Clamp(jugadorY + 10f, 58f, AltoVista - 30f);
                g.FillRectangle(sombraBrush, avisoX - 4f, avisoY - 2f, 142f, 18f);
                g.DrawString("E", hudFont, cianBrush, avisoX, avisoY);
                g.DrawString("— INTERACTUAR", hudFont, blancoBrush, avisoX + 10f, avisoY);
            }

            if (!registroDisponible && ecoEnZonaObjetivo && !derrotado && !demoCompletada && !transicionMapaEnCurso)
            {
                float avisoX = Math.Clamp(jugadorX - camaraX + 38f, 8f, AnchoVista - 150f);
                float avisoY = Math.Clamp(jugadorY - 18f, 112f, AltoVista - 30f);
                g.FillRectangle(sombraBrush, avisoX - 4f, avisoY - 2f, 142f, 18f);
                g.DrawString("E — RECUPERAR SEÑAL", hudFont, blancoBrush, avisoX, avisoY);
            }

            if (registroNarrativoVisible != 0 && tiempoRegistroVisible > 0f &&
                !derrotado && !demoCompletada)
            {
                RectangleF panelRegistro = new(170f, 140f, 940f, 130f);
                g.FillRectangle(panelBrush, panelRegistro);
                g.DrawRectangle(registroNarrativoVisible == 1 ? cianPen : violetaPen,
                    panelRegistro.X, panelRegistro.Y, panelRegistro.Width, panelRegistro.Height);
                string tituloRegistro = registroNarrativoVisible == 1
                    ? "REGISTRO 01 // CIUDAD EN COLAPSO"
                    : "REGISTRO 02 // REALIDAD HOSTIL";
                string textoRegistro = registroNarrativoVisible == 1
                    ? TextoRegistroCiudad : TextoRegistroRealidad;
                g.DrawString(tituloRegistro, hudFont,
                    registroNarrativoVisible == 1 ? cianLuzBrush : violetaBrush,
                    panelRegistro.X + 22f, panelRegistro.Y + 14f);
                g.DrawString(textoRegistro, controlesMenuFont, blancoBrush,
                    new RectangleF(panelRegistro.X + 22f, panelRegistro.Y + 44f,
                        panelRegistro.Width - 44f, panelRegistro.Height - 54f));
            }

            if (estadoInterfaz == EstadoInterfaz.Pausa)
            {
                DibujarPanelPausa(g);
                return;
            }

            if (derrotado)
            {
                RectangleF panelDerrota = new(350f, 225f, 580f, 330f);
                g.FillRectangle(sombraBrush, panelDerrota);
                g.DrawRectangle(violetaPen, panelDerrota.X, panelDerrota.Y,
                    panelDerrota.Width, panelDerrota.Height);
                g.DrawString("SISTEMA COMPROMETIDO", finalFont, violetaBrush,
                    panelDerrota.X + 25f, panelDerrota.Y + 30f);
                DibujarBotonInterfaz(g, botonesResultado[0], "REINTENTAR  (R)", seleccionResultado == 0);
                DibujarBotonInterfaz(g, botonesResultado[1], "VOLVER AL MENÚ", seleccionResultado == 1);
            }
            else if (demoCompletada)
            {
                RectangleF panelFinal = new(250f, 95f, 780f, 560f);
                g.FillRectangle(panelBrush, panelFinal);
                g.DrawRectangle(cianPen, panelFinal.X, panelFinal.Y,
                    panelFinal.Width, panelFinal.Height);
                DibujarTextoCentrado(g, "SEÑAL RECUPERADA", finalFont, cianBrush, 125f);
                DibujarTextoCentrado(g, "TRANSMISIÓN FRAGMENTADA", opcionMenuFont, violetaBrush, 202f);
                DibujarTextoCentrado(g, "ECHO... ¿puedes escucharme?", controlesMenuFont, blancoBrush, 244f);
                DibujarTextoCentrado(g, "No confíes en lo que recuerdas.", controlesMenuFont, blancoBrush, 275f);
                DibujarTextoCentrado(g, "El colapso no fue un accidente.", controlesMenuFont, blancoBrush, 306f);
                DibujarTextoCentrado(g, "Fuiste tú quien abrió la primera puerta.", controlesMenuFont, blancoBrush, 337f);
                DibujarTextoCentrado(g, "NOCTRYX: SYSTEM COLLAPSE", subtituloMenuFont, cianLuzBrush, 385f);
                DibujarTextoCentrado(g, "FIN DE LA DEMO", opcionMenuFont, blancoBrush, 419f);
                DibujarBotonInterfaz(g, botonesVictoria[0], "REINICIAR  (R)", seleccionResultado == 0);
                DibujarBotonInterfaz(g, botonesVictoria[1], "VOLVER AL MENÚ", seleccionResultado == 1);
            }
        }
    }
}

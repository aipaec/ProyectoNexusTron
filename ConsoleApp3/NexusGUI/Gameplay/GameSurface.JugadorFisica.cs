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
        private void LimpiarTeclasDeJuego()
        {
            izquierdaPulsada = false;
            derechaPulsada = false;
            saltoPulsado = false;
            teclaAtaquePulsada = false;
            teclaInteraccionPulsada = false;
            velocidadX = 0f;
            RestablecerTemporizadoresSalto();
        }

        private void SolicitarSalto()
        {
            tiempoSaltoEnBuffer = DuracionBufferSalto;
            IntentarConsumirSaltoEnBuffer();
        }

        private void IntentarConsumirSaltoEnBuffer()
        {
            if (tiempoSaltoEnBuffer <= 0f ||
                (!enSuelo && tiempoCoyoteRestante <= 0f))
                return;

            velocidadY = ImpulsoSalto;
            enSuelo = false;
            tiempoCoyoteRestante = 0f;
            tiempoSaltoEnBuffer = 0f;
        }

        private void RestablecerTemporizadoresSalto()
        {
            tiempoCoyoteRestante = 0f;
            tiempoSaltoEnBuffer = 0f;
        }

        private void CapturarTeclasMantenidas()
        {
            bloquearIzquierdaHastaSoltar |= izquierdaPulsada;
            bloquearDerechaHastaSoltar |= derechaPulsada;
            bloquearSaltoHastaSoltar |= saltoPulsado;
            bloquearAtaqueHastaSoltar |= teclaAtaquePulsada;
            bloquearInteraccionHastaSoltar |= teclaInteraccionPulsada;
        }

        private void ActualizarFisica(float delta)
        {
            if (!PuedeMoverse)
            {
                velocidadX = 0f;
                return;
            }

            bool estabaEnSuelo = enSuelo;
            tiempoCoyoteRestante = estabaEnSuelo
                ? DuracionCoyote
                : Math.Max(0f, tiempoCoyoteRestante - delta);
            tiempoSaltoEnBuffer = Math.Max(0f, tiempoSaltoEnBuffer - delta);

            float pieAnterior = jugadorY + AltoJugador;
            float direccion = (derechaPulsada ? 1f : 0f) - (izquierdaPulsada ? 1f : 0f);
            float velocidadObjetivo = direccion * VelocidadMaximaHorizontal;
            float tasaAjuste;
            if (direccion == 0f)
                tasaAjuste = enSuelo ? FrenadoHorizontalSuelo : FrenadoHorizontalAire;
            else if (velocidadX != 0f && Math.Sign(velocidadX) != Math.Sign(direccion))
                tasaAjuste = enSuelo ? CambioDireccionSuelo : CambioDireccionAire;
            else
                tasaAjuste = enSuelo ? AceleracionHorizontalSuelo : AceleracionHorizontalAire;

            float diferenciaVelocidad = velocidadObjetivo - velocidadX;
            velocidadX += Math.Clamp(diferenciaVelocidad,
                -tasaAjuste * delta, tasaAjuste * delta);

            float limiteHorizontal = AnchoMapaActual - AnchoJugador;
            jugadorX = Math.Clamp(jugadorX + velocidadX * delta, 0f, limiteHorizontal);
            if ((jugadorX <= 0f && velocidadX < 0f) ||
                (jugadorX >= limiteHorizontal && velocidadX > 0f))
                velocidadX = 0f;

            velocidadY += Gravedad * delta;
            jugadorY += velocidadY * delta;
            enSuelo = false;

            float pieActual = jugadorY + AltoJugador;
            float? alturaAterrizaje = null;
            float bordeIzquierdo = jugadorX;
            float bordeDerecho = jugadorX + AnchoJugador;

            if (velocidadY >= 0f)
            {
                foreach (RectangleF plataforma in PlataformasActivas)
                {
                    bool cruzaDesdeArriba = pieAnterior <= plataforma.Top &&
                                            pieActual >= plataforma.Top;
                    bool haySolapamientoHorizontal = bordeDerecho > plataforma.Left &&
                                                     bordeIzquierdo < plataforma.Right;

                    if (cruzaDesdeArriba && haySolapamientoHorizontal &&
                        (!alturaAterrizaje.HasValue || plataforma.Top < alturaAterrizaje.Value))
                    {
                        alturaAterrizaje = plataforma.Top;
                    }
                }
            }

            if (alturaAterrizaje.HasValue)
            {
                jugadorY = alturaAterrizaje.Value - AltoJugador;
                velocidadY = 0f;
                enSuelo = true;
                tiempoCoyoteRestante = DuracionCoyote;
            }
            else if (jugadorY > AltoVista + 160f)
            {
                if (mapaActual == MapaActivo.RealidadHostil)
                    RecibirDano(20);
                ReiniciarEnInicio();
                return;
            }

            IntentarConsumirSaltoEnBuffer();

            if (new RectangleF(jugadorX, jugadorY, AnchoJugador, AltoJugador)
                .IntersectsWith(puertaFinal))
            {
                if (mapaActual == MapaActivo.CiudadEnColapso && !transicionMapaRealizada)
                    IniciarTransicionMapa();
            }

            float camaraObjetivo = Math.Clamp(
                jugadorX + AnchoJugador / 2f - AnchoVista * 0.42f,
                0f,
                AnchoMapaActual - AnchoVista);
            camaraX += (camaraObjetivo - camaraX) * Math.Min(1f, delta * 8f);
            if (Math.Abs(camaraObjetivo - camaraX) < 0.5f)
                camaraX = camaraObjetivo;
        }

        private void ReiniciarEnInicio()
        {
            jugadorX = mapaActual == MapaActivo.CiudadEnColapso ? 150f : 80f;
            jugadorY = PlataformasActivas[0].Top - AltoJugador;
            velocidadX = 0f;
            velocidadY = 0f;
            RestablecerTemporizadoresSalto();
            enSuelo = true;
            camaraX = 0f;
        }

        private void ReiniciarPartida()
        {
            mapaActual = MapaActivo.CiudadEnColapso;
            transicionMapaEnCurso = false;
            transicionMapaRealizada = false;
            tiempoTransicionMapa = 0f;
            ReiniciarEnInicio();
            integridadJugador = IntegridadMaximaJugador;
            invulnerabilidadRestante = 0f;
            ataqueActivoRestante = 0f;
            reutilizacionAtaqueRestante = 0f;
            ataqueMirandoDerecha = true;
            ataqueImpactoResuelto = false;
            izquierdaPulsada = false;
            derechaPulsada = false;
            saltoPulsado = false;
            teclaAtaquePulsada = false;
            teclaInteraccionPulsada = false;
            mirandoDerecha = true;
            mezclaFrontal = 1f;
            demoCompletada = false;
            derrotado = false;
            foreach (Enemigo enemigo in enemigosCiudad)
                enemigo.Reiniciar();
            foreach (Enemigo enemigo in enemigosRealidadHostil)
                enemigo.Reiniciar();
            estadoTransicionGrieta = EstadoTransicionGrieta.Inactiva;
            tiempoEtapaGrieta = 0f;
            factorProximidadGrieta = 0f;
            factorSecuenciaGrieta = 0f;
            respuestaVisualGrieta = 0f;
            ecoEnZonaGrieta = false;
            ecoEnZonaObjetivo = false;
            ecoEnZonaRegistro = false;
            registroCiudadLeido = false;
            registroRealidadLeido = false;
            registroNarrativoVisible = 0;
            tiempoRegistroVisible = 0f;
            acumulador = 0d;
            tiempoAnimacion = 0d;
            reloj.Restart();
        }

        private void DibujarJugador(Graphics g)
        {
            float x = jugadorX;
            float y = jugadorY;
            bool caminando = enSuelo && izquierdaPulsada != derechaPulsada;
            bool ascendiendo = !enSuelo && velocidadY < 0f;
            bool descendiendo = !enSuelo && velocidadY >= 0f;
            float fase = (float)(tiempoAnimacion * 13f);
            float paso = caminando ? (float)Math.Sin(fase) : 0f;
            float balanceoReposo = caminando || !enSuelo
                ? 0f
                : (float)Math.Sin(tiempoAnimacion * 2.4f) * 1.5f;
            float desplazamientoY = balanceoReposo;

            if (caminando)
                desplazamientoY += Math.Abs(paso) * 1.1f;

            bool poseFrontal = mezclaFrontal >= 0.5f;
            float escalaPoseX = poseFrontal
                ? Math.Max(0.5f, mezclaFrontal)
                : Math.Max(0.5f, 1f - mezclaFrontal);

            if (!poseFrontal && !mirandoDerecha)
                escalaPoseX = -escalaPoseX;

            g.DrawString("ECHO-0", identificadorFont, cianBrush, x - 14, y - 24 + desplazamientoY);
            g.FillEllipse(sombraBrush, x + 5f, y + 70f, 32f, 8f);

            var estado = g.Save();
            g.TranslateTransform(x + AnchoJugador / 2f, y + desplazamientoY);
            g.ScaleTransform(escalaPoseX, 1f, System.Drawing.Drawing2D.MatrixOrder.Prepend);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            if (poseFrontal)
            {
                DibujarPoseFrontal(g);
                g.Restore(estado);
                DibujarDestelloJugador(g, x, y);
                return;
            }

            float movimientoEstela = caminando
                ? paso * 2.5f
                : !enSuelo
                    ? Math.Sign(velocidadY) * 2f
                    : (float)Math.Sin(tiempoAnimacion * 2.4f) * 1.2f;

            float brazoLejanoX;
            float brazoLejanoY;
            float brazoCercanoX;
            float brazoCercanoY;
            float piernaLejanaX;
            float piernaLejanaY;
            float piernaCercanaX;
            float piernaCercanaY;

            if (!enSuelo && ascendiendo)
            {
                brazoLejanoX = -10f; brazoLejanoY = 32f;
                brazoCercanoX = 14f; brazoCercanoY = 24f;
                piernaLejanaX = -9f; piernaLejanaY = 64f;
                piernaCercanaX = 7f; piernaCercanaY = 68f;
            }
            else if (descendiendo)
            {
                brazoLejanoX = -12f; brazoLejanoY = 36f;
                brazoCercanoX = 15f; brazoCercanoY = 43f;
                piernaLejanaX = -10f; piernaLejanaY = 72f;
                piernaCercanaX = 12f; piernaCercanaY = 75f;
            }
            else if (caminando)
            {
                brazoLejanoX = -9f + paso * 3f; brazoLejanoY = 48f - Math.Abs(paso);
                brazoCercanoX = 12f - paso * 4f; brazoCercanoY = 46f + Math.Abs(paso);
                piernaLejanaX = -2f - paso * 5f; piernaLejanaY = 75f - Math.Abs(paso) * 2f;
                piernaCercanaX = 3f + paso * 5f; piernaCercanaY = 75f - Math.Abs(paso) * 2f;
            }
            else
            {
                brazoLejanoX = -8f; brazoLejanoY = 48f;
                brazoCercanoX = 12f; brazoCercanoY = 49f;
                piernaLejanaX = -2f; piernaLejanaY = 75f;
                piernaCercanaX = 4f; piernaCercanaY = 75f;
            }

            // Manto digital posterior: se mueve detrás del cuerpo y se invierte con el perfil.
            estelaForma[0] = new PointF(-5f, 31f);
            estelaForma[1] = new PointF(-18f, 37f + movimientoEstela);
            estelaForma[2] = new PointF(-15f, 60f + movimientoEstela * 1.4f);
            estelaForma[3] = new PointF(-4f, 53f);
            g.FillPolygon(obsidianaBrush, estelaForma);
            g.DrawPolygon(articulacionPen, estelaForma);
            g.DrawLine(filoVioletaPen, -7f, 37f, -15f, 55f + movimientoEstela);
            g.DrawLine(filoCianPen, -9f, 42f, -14f, 49f + movimientoEstela * 0.5f);

            // Pierna lejana y brazo trasero quedan detrás del torso para dar profundidad lateral.
            g.DrawLine(siluetaPen, -1f, 51f, piernaLejanaX, piernaLejanaY);
            g.DrawLine(extremidadPen, -1f, 51f, piernaLejanaX, piernaLejanaY);
            g.DrawLine(articulacionPen, -1f, 59f, piernaLejanaX, 64f);
            g.DrawLine(filoVioletaPen, piernaLejanaX - 2f, piernaLejanaY - 5f,
                piernaLejanaX + 3f, piernaLejanaY - 5f);

            g.DrawLine(siluetaPen, -2f, 34f, brazoLejanoX, brazoLejanoY);
            g.DrawLine(extremidadPen, -2f, 34f, brazoLejanoX, brazoLejanoY);
            g.DrawEllipse(articulacionPen, brazoLejanoX - 2f, brazoLejanoY - 2f, 4f, 4f);

            // Torso estrecho, inclinado hacia delante y con un reactor lateral visible.
            torsoForma[0] = new PointF(-5f, 32f);
            torsoForma[1] = new PointF(3f, 30f);
            torsoForma[2] = new PointF(9f, 34f);
            torsoForma[3] = new PointF(11f, 43f);
            torsoForma[4] = new PointF(7f, 54f);
            torsoForma[5] = new PointF(2f, 57f);
            torsoForma[6] = new PointF(-6f, 53f);
            torsoForma[7] = new PointF(-7f, 40f);
            g.FillPolygon(obsidianaBrush, torsoForma);
            torsoInteriorForma[0] = new PointF(-3f, 34f);
            torsoInteriorForma[1] = new PointF(3f, 33f);
            torsoInteriorForma[2] = new PointF(7f, 36f);
            torsoInteriorForma[3] = new PointF(8f, 43f);
            torsoInteriorForma[4] = new PointF(5f, 51f);
            torsoInteriorForma[5] = new PointF(1f, 53f);
            torsoInteriorForma[6] = new PointF(-4f, 50f);
            torsoInteriorForma[7] = new PointF(-5f, 40f);
            g.FillPolygon(armaduraBrush, torsoInteriorForma);
            g.DrawPolygon(articulacionPen, torsoForma);
            g.DrawLine(filoCianPen, 3f, 36f, 7f, 38f);
            g.FillEllipse(cianLuzBrush, 5f, 39f, 4f, 4f);
            g.DrawLine(visorInteriorPen, 6f, 44f, 3f, 49f);
            g.DrawLine(filoVioletaPen, -4f, 49f, 4f, 52f);

            // Pierna y brazo cercanos se adelantan; su paso es opuesto y estilizado.
            g.DrawLine(siluetaPen, 4f, 52f, piernaCercanaX, piernaCercanaY);
            g.DrawLine(extremidadPen, 4f, 52f, piernaCercanaX, piernaCercanaY);
            g.DrawEllipse(articulacionPen, piernaCercanaX - 2f, 61f, 5f, 5f);
            g.DrawLine(filoCianPen, piernaCercanaX - 1f, piernaCercanaY - 4f,
                piernaCercanaX + 5f, piernaCercanaY - 4f);

            g.DrawLine(siluetaPen, 5f, 35f, brazoCercanoX, brazoCercanoY);
            g.DrawLine(extremidadPen, 5f, 35f, brazoCercanoX, brazoCercanoY);
            g.DrawEllipse(articulacionPen, brazoCercanoX - 2f, brazoCercanoY - 2f, 5f, 5f);
            g.DrawLine(filoVioletaPen, 9f, 41f, brazoCercanoX - 1f, brazoCercanoY - 2f);

            // Casco lateral de planos afilados, con una quilla posterior asimétrica.
            mascaraForma[0] = new PointF(-9f, 8f);
            mascaraForma[1] = new PointF(-6f, 4f);
            mascaraForma[2] = new PointF(1f, 2f);
            mascaraForma[3] = new PointF(7f, 5f);
            mascaraForma[4] = new PointF(11f, 9f);
            mascaraForma[5] = new PointF(14f, 15f);
            mascaraForma[6] = new PointF(13f, 20f);
            mascaraForma[7] = new PointF(10f, 24f);
            mascaraForma[8] = new PointF(5f, 28f);
            mascaraForma[9] = new PointF(-1f, 30f);
            mascaraForma[10] = new PointF(-7f, 27f);
            mascaraForma[11] = new PointF(-11f, 22f);
            mascaraForma[12] = new PointF(-13f, 15f);
            g.FillPolygon(obsidianaBrush, mascaraForma);
            g.DrawPolygon(articulacionPen, mascaraForma);
            mascaraInteriorForma[0] = new PointF(-7f, 9f);
            mascaraInteriorForma[1] = new PointF(-3f, 7f);
            mascaraInteriorForma[2] = new PointF(5f, 8f);
            mascaraInteriorForma[3] = new PointF(10f, 12f);
            mascaraInteriorForma[4] = new PointF(11f, 16f);
            mascaraInteriorForma[5] = new PointF(4f, 14f);
            mascaraInteriorForma[6] = new PointF(-8f, 17f);
            g.FillPolygon(armaduraBrush, mascaraInteriorForma);

            // Visor en chevrón, situado en el frente del perfil y sin rasgos humanos.
            g.DrawLine(filoVioletaPen, -7f, 11f, -5f, 19f);
            g.DrawLine(filoCianPen, 3f, 14f, 8f, 12f);
            g.DrawLine(filoCianPen, 8f, 12f, 13f, 15f);
            g.DrawLine(visorInteriorPen, 4f, 14f, 8f, 13f);
            g.DrawLine(visorInteriorPen, 9f, 13f, 12f, 15f);
            g.DrawLine(filoVioletaPen, 1f, 20f, 7f, 22f);
            g.DrawLine(articulacionPen, 2f, 26f, -2f, 28f);

            g.Restore(estado);
            DibujarDestelloJugador(g, x, y);
        }

        private void DibujarDestelloJugador(Graphics g, float x, float y)
        {
            if (invulnerabilidadRestante <= 0f)
                return;

            float transcurrido = DuracionInvulnerabilidad - invulnerabilidadRestante;
            float pulso = 0.55f + 0.45f * (float)Math.Sin(transcurrido * 38f);
            if (transcurrido > 0.18f && pulso < 0.42f)
                return;

            int alfa = (int)(95f + pulso * 130f);
            destelloCombatePen.Color = Color.FromArgb(alfa, 190, 245, 255);
            g.DrawRectangle(destelloCombatePen, x - 2f, y - 3f,
                AnchoJugador + 4f, AltoJugador + 5f);
        }

        private void DibujarPoseFrontal(Graphics g)
        {
            float balanceo = (float)Math.Sin(tiempoAnimacion * 2.4f);

            // Dos faldones cortos se abren detrás de la silueta frontal.
            estelaForma[0] = new PointF(-6f, 33f);
            estelaForma[1] = new PointF(-17f, 39f + balanceo * 1.2f);
            estelaForma[2] = new PointF(-14f, 60f + balanceo * 1.5f);
            estelaForma[3] = new PointF(-6f, 54f);
            g.FillPolygon(obsidianaBrush, estelaForma);
            g.DrawPolygon(articulacionPen, estelaForma);
            g.DrawLine(filoVioletaPen, -8f, 38f, -14f, 55f + balanceo);

            estelaForma[0] = new PointF(6f, 33f);
            estelaForma[1] = new PointF(16f, 40f - balanceo);
            estelaForma[2] = new PointF(13f, 57f - balanceo * 1.3f);
            estelaForma[3] = new PointF(6f, 53f);
            g.FillPolygon(armaduraBrush, estelaForma);
            g.DrawPolygon(articulacionPen, estelaForma);
            g.DrawLine(filoCianPen, 8f, 39f, 13f, 52f - balanceo);

            // Piernas separadas para una lectura clara incluso a escala pequeña.
            g.DrawLine(siluetaPen, -5f, 52f, -7f, 72f);
            g.DrawLine(extremidadPen, -5f, 52f, -7f, 72f);
            g.DrawLine(siluetaPen, 5f, 52f, 7f, 72f);
            g.DrawLine(extremidadPen, 5f, 52f, 7f, 72f);
            g.DrawEllipse(articulacionPen, -9f, 59f, 5f, 5f);
            g.DrawEllipse(articulacionPen, 4f, 59f, 5f, 5f);
            g.DrawLine(filoCianPen, -11f, 75f, -3f, 75f);
            g.DrawLine(filoCianPen, 3f, 75f, 11f, 75f);

            // Brazos visibles a ambos lados, con hombros y codos marcados.
            g.DrawLine(siluetaPen, -8f, 34f, -13f, 48f + balanceo * 0.4f);
            g.DrawLine(extremidadPen, -8f, 34f, -13f, 48f + balanceo * 0.4f);
            g.DrawLine(siluetaPen, 8f, 34f, 13f, 48f - balanceo * 0.4f);
            g.DrawLine(extremidadPen, 8f, 34f, 13f, 48f - balanceo * 0.4f);
            g.DrawEllipse(articulacionPen, -11f, 35f, 6f, 6f);
            g.DrawEllipse(articulacionPen, 5f, 35f, 6f, 6f);
            g.DrawLine(filoVioletaPen, -13f, 44f, -11f, 48f + balanceo * 0.4f);
            g.DrawLine(filoCianPen, 13f, 44f, 11f, 48f - balanceo * 0.4f);

            // Pecho blindado simétrico alrededor del reactor cian.
            torsoForma[0] = new PointF(-9f, 33f);
            torsoForma[1] = new PointF(-7f, 30f);
            torsoForma[2] = new PointF(7f, 30f);
            torsoForma[3] = new PointF(9f, 33f);
            torsoForma[4] = new PointF(8f, 49f);
            torsoForma[5] = new PointF(5f, 56f);
            torsoForma[6] = new PointF(-5f, 56f);
            torsoForma[7] = new PointF(-8f, 49f);
            g.FillPolygon(obsidianaBrush, torsoForma);
            torsoInteriorForma[0] = new PointF(-6f, 34f);
            torsoInteriorForma[1] = new PointF(-4f, 32f);
            torsoInteriorForma[2] = new PointF(4f, 32f);
            torsoInteriorForma[3] = new PointF(6f, 34f);
            torsoInteriorForma[4] = new PointF(5f, 48f);
            torsoInteriorForma[5] = new PointF(3f, 52f);
            torsoInteriorForma[6] = new PointF(-3f, 52f);
            torsoInteriorForma[7] = new PointF(-5f, 48f);
            g.FillPolygon(armaduraBrush, torsoInteriorForma);
            g.DrawPolygon(articulacionPen, torsoForma);
            g.DrawLine(filoCianPen, -5f, 37f, -2f, 35f);
            g.DrawLine(filoCianPen, 2f, 35f, 5f, 37f);
            g.FillEllipse(cianLuzBrush, -3f, 40f, 6f, 6f);
            g.DrawLine(visorInteriorPen, 0f, 46f, 0f, 51f);
            g.DrawLine(filoVioletaPen, -5f, 50f, 5f, 50f);

            // Máscara frontal geométrica con dos ranuras cian y una cresta central.
            mascaraForma[0] = new PointF(-9f, 8f);
            mascaraForma[1] = new PointF(-7f, 4f);
            mascaraForma[2] = new PointF(-3f, 2f);
            mascaraForma[3] = new PointF(3f, 2f);
            mascaraForma[4] = new PointF(7f, 4f);
            mascaraForma[5] = new PointF(9f, 8f);
            mascaraForma[6] = new PointF(11f, 15f);
            mascaraForma[7] = new PointF(9f, 22f);
            mascaraForma[8] = new PointF(5f, 27f);
            mascaraForma[9] = new PointF(0f, 30f);
            mascaraForma[10] = new PointF(-5f, 27f);
            mascaraForma[11] = new PointF(-9f, 22f);
            mascaraForma[12] = new PointF(-11f, 15f);
            g.FillPolygon(obsidianaBrush, mascaraForma);
            g.DrawPolygon(articulacionPen, mascaraForma);
            mascaraInteriorForma[0] = new PointF(-7f, 9f);
            mascaraInteriorForma[1] = new PointF(-4f, 7f);
            mascaraInteriorForma[2] = new PointF(4f, 7f);
            mascaraInteriorForma[3] = new PointF(7f, 9f);
            mascaraInteriorForma[4] = new PointF(8f, 15f);
            mascaraInteriorForma[5] = new PointF(0f, 17f);
            mascaraInteriorForma[6] = new PointF(-8f, 15f);
            g.FillPolygon(armaduraBrush, mascaraInteriorForma);
            g.DrawLine(filoVioletaPen, -4f, 7f, 0f, 4f);
            g.DrawLine(filoVioletaPen, 0f, 4f, 4f, 7f);
            g.DrawLine(filoCianPen, -7f, 13f, -2f, 15f);
            g.DrawLine(visorInteriorPen, -6f, 13.5f, -3f, 14.5f);
            g.DrawLine(filoCianPen, 2f, 15f, 7f, 13f);
            g.DrawLine(visorInteriorPen, 3f, 14.5f, 6f, 13.5f);
            g.DrawLine(filoVioletaPen, 0f, 17f, 0f, 22f);
            g.DrawLine(articulacionPen, -4f, 24f, 0f, 27f);
        }
    }
}

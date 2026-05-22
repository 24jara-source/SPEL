using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Microsoft.Xna.Framework.Audio;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SPEL
{
    public class Game1 : Game
    {
        GraphicsDeviceManager grafik;
        SpriteBatch bilder;
        SpriteFont font;

        Texture2D spelaren, monster, coin, health, extraspeed, skjut;// Texturer för alla bilder som används i spelet

        SoundEffect damage, deathsound; //deathsound och ljud när man tar skada
        Song marioLjud, pokemonLjud;// bakgrundsmusik för meny och under spelläge
       
        Vector2 s1position, s1fart, skottfart, b1position; //Spelarens(s1) position och hastighet samt bossen (b1)
       
        double lastShoot = 0; //Hur snabb skjuthastigheten är, kan ändras om man vill skjuta snabbare

        //Main lista
        List<Vector2> fiender = new List<Vector2>();
        List<Vector2> myntLista = new List<Vector2>();
        List<Vector2> healthpack = new List<Vector2>();
        List<Vector2> krafter = new List<Vector2>();
        List<Vector2> skottLista = new List<Vector2>();
        Random r = new Random();

        //alla variabler för spelelement och bool metod för tillstånd mellan lägen i spelet    
        int poang = 0, liv = 3, level = 1, bossLiv = 20, bossB1 = 1, speedTimer = 0; bool speletStart = false, speletSlut = false, extrafartAktiv = false, bossAktiv = false, bossFlyr = false;   float bossFart = 3f;

    
        
        public Game1()
        {
            grafik = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            s1position = new Vector2(300, 300); s1fart = new Vector2(5f, 5f); skottfart = new Vector2(0, 10f); // Vart spelarens startposition är och hur snabbt spelaren rör sig(ökar vid speedpowerup)
            base.Initialize();
        }

        protected override void LoadContent()
        {
            // här laddar programmet alla ljud och texturer från contentmgcb(health och extraspeed bonuserna använder samma textur som coins fast en annan färg)
            bilder = new SpriteBatch(GraphicsDevice);
            marioLjud = Content.Load<Song>("sounds/mario");
            pokemonLjud = Content.Load<Song>("sounds/theme");
            damage = Content.Load<SoundEffect>("sounds/damage");
            deathsound = Content.Load<SoundEffect>("sounds/death");
            font = Content.Load<SpriteFont>("GameFont");
            skjut = Content.Load<Texture2D>("Sprites/bullet");
            spelaren = Content.Load<Texture2D>("Sprites/ship");
            monster = Content.Load<Texture2D>("Sprites/zombie111");
            coin = Content.Load<Texture2D>("Sprites/coin");
            health = Content.Load<Texture2D>("Sprites/coin");
            extraspeed = Content.Load<Texture2D>("Sprites/coin");

            MediaPlayer.Play(marioLjud);  // Startar menymusiket direkt när spelet laddas
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = 0.5f; }

        void StartaSpel()
        {
            poang = 0; liv = 3; level = 1; speletStart = true; speletSlut = false; fiender.Clear(); myntLista.Clear(); healthpack.Clear(); krafter.Clear(); skottLista.Clear(); //  // Återställer alla variabler till startvärden och tömmer alla listor när man dör och start om spelet så inte det som hända innan tas med
            bossAktiv = true; bossFlyr = false; bossLiv = 12; // bossen har 12 liv
            b1position = new Vector2(GraphicsDevice.Viewport.Width / 2 - 127, -260);  bossB1 = 1;
            for (int i = 0; i < 5; i++) SkapaMynt(); } // skapar de första 5 mynten nånstans på skärmen

        void SkapaFiender()
        
        {
            for (int i = 0; i < level + 2; i++) // Antalet fiender som spawnar ökar med varje nivå
                fiender.Add(new Vector2(r.Next(0, GraphicsDevice.Viewport.Width - 50), r.Next(-600, -50)));  // Fiender placeras random
        }

      //Här skapas alla powerups (speed,health) på random plats
      void SkapaMynt() => myntLista.Add(new Vector2(r.Next(0, GraphicsDevice.Viewport.Width - 50), r.Next(0, GraphicsDevice.Viewport.Height - 50)));
      void SkapaLiv() => healthpack.Add(new Vector2(r.Next(0, GraphicsDevice.Viewport.Width - 50), r.Next(0, GraphicsDevice.Viewport.Height - 50)));
        void SkapaKraft() => krafter.Add(new Vector2(r.Next(0, GraphicsDevice.Viewport.Width - 50), r.Next(0, GraphicsDevice.Viewport.Height - 50)));

        protected override void Update(GameTime gameTime)
        {
            KeyboardState tangentbord = Keyboard.GetState();
            if (tangentbord.IsKeyDown(Keys.Escape)) Exit();

            if (!speletStart)
            {
                if (tangentbord.IsKeyDown(Keys.Enter))
                {
                    StartaSpel();
                    MediaPlayer.Stop();
                    MediaPlayer.Play(pokemonLjud);
                    MediaPlayer.IsRepeating = true;
                }
                base.Update(gameTime);
                return;
            }
            // Game Over skärm efter att spelaren har döt: R startar om, X avslutar
            if (speletSlut)
            {
                if (tangentbord.IsKeyDown(Keys.R))
                {
                    StartaSpel();
                    MediaPlayer.Play(pokemonLjud);
                }
                if (tangentbord.IsKeyDown(Keys.X)) Exit();

                base.Update(gameTime);
                return;
            }
            // WASD rörelse uppdaterar spelarens position var frame
            if (tangentbord.IsKeyDown(Keys.D)) s1position.X += s1fart.X;
            if (tangentbord.IsKeyDown(Keys.A)) s1position.X -= s1fart.X;
            if (tangentbord.IsKeyDown(Keys.W)) s1position.Y -= s1fart.Y;
            if (tangentbord.IsKeyDown(Keys.S)) s1position.Y += s1fart.Y;
            
            // denhära delen är väldigt viktig så att spelaren inte kan gå ut och försvinna utanför gränsen för spelrutan
            s1position.X = MathHelper.Clamp(s1position.X, 0, GraphicsDevice.Viewport.Width - spelaren.Width);
            s1position.Y = MathHelper.Clamp(s1position.Y, 0, GraphicsDevice.Viewport.Height - spelaren.Height);

            if (tangentbord.IsKeyDown(Keys.Space) && gameTime.TotalGameTime.TotalMilliseconds > lastShoot + 200)//skothastighet
            {
                skottLista.Add(new Vector2(s1position.X + spelaren.Width / 2, s1position.Y - 20));
                lastShoot = gameTime.TotalGameTime.TotalMilliseconds;
            }

            for (int i = 0; i < skottLista.Count; i++)
            {
                Vector2 tempSkott = skottLista[i];
                tempSkott.Y -= skottfart.Y;
                if (tempSkott.Y < 0) { skottLista.RemoveAt(i); i--; }
                else skottLista[i] = tempSkott;
            }

            Rectangle spelareRect = new Rectangle((int)s1position.X, (int)s1position.Y, spelaren.Width, spelaren.Height); // Spelarens kollisionsrektangel

            if (bossAktiv)
            {
                if (!bossFlyr)
               //bossen(b1) glider in uppifrån och rör sig runt
               { if (b1position.Y < 60) b1position.Y += 2f;  b1position.X += bossFart * bossB1;
                    if (b1position.X <= 0) { b1position.X = 0; bossB1 = 1; }
                 
                    else if (b1position.X >= GraphicsDevice.Viewport.Width - 255) { b1position.X = GraphicsDevice.Viewport.Width - 255; bossB1 = -1; }

                    Rectangle bossRect = new Rectangle((int)b1position.X, (int)b1position.Y, 255, 255);
                    if (spelareRect.Intersects(bossRect))
                    {
                        s1position.Y += 40;
                        liv--;
                        if (liv <= 0) { speletSlut = true; MediaPlayer.Stop(); deathsound.Play(); }
                        else damage.Play();
                    }
                }
                else
               
                //bossen flyr iväg när du skjuter han 12 gånger och de mindre fienderna börjar spawna
               { b1position.Y -= 4f;
                    if (b1position.Y < -260) { bossAktiv = false; SkapaFiender(); }
                }
            }
            else
            {
                for (int i = 0; i < fiender.Count; i++)
                {
                    Vector2 temp = fiender[i]; 
                    temp.Y += 2 + level; // Hastigheten på fienderna ökar med nivån (svårare på högre nivåer)
                    fiender[i] = temp;
                    if (temp.Y > GraphicsDevice.Viewport.Height)
                    {
                        temp.Y = r.Next(-400, -50);
                        temp.X = r.Next(0, GraphicsDevice.Viewport.Width - 50);
                        fiender[i] = temp;
                    }

                    Rectangle fiendeRect = new Rectangle((int)temp.X, (int)temp.Y, 94, 94);// Kollision med spelaren: fienden dör men spelaren förlorar ett liv

                    if (spelareRect.Intersects(fiendeRect))
                    {
                        fiender.RemoveAt(i);
                        liv--;
                        i--;
                        if (liv <= 0) { speletSlut = true; MediaPlayer.Stop(); deathsound.Play(); }
                        else damage.Play();
                    }
                }
            }
            // anrop när man gör skada på bossen
            if (bossAktiv)
            {  foreach (Vector2 skott in skottLista.ToList())
                {
                    if (!bossFlyr && new Rectangle((int)skott.X, (int)skott.Y, 16, 16).Intersects(new Rectangle((int)b1position.X, (int)b1position.Y, 255, 255)))
                    {
                        skottLista.Remove(skott);
                        bossLiv--;
                        poang += 5;
                        if (bossLiv <= 0) bossFlyr = true;
                        break;
                    }
                }
            }
            else // anrop när man gör skada vanliga fiender
            {  foreach (Vector2 skott in skottLista.ToList())
                {
                    Rectangle skottRect = new Rectangle((int)skott.X, (int)skott.Y, 16, 16);
                    foreach (Vector2 fiende in fiender.ToList())
                    {
                        if (skottRect.Intersects(new Rectangle((int)fiende.X, (int)fiende.Y, 50, 50)))
                        {
                            fiender.Remove(fiende);
                            skottLista.Remove(skott);
                            poang += 20;
                            break;
                        }
                    }
                }
            }
            // anrop när spelare plockar up mynt +10 poäng per mynt
            for (int i = 0; i < myntLista.Count; i++)
            {
                if (spelareRect.Intersects(new Rectangle((int)myntLista[i].X, (int)myntLista[i].Y, coin.Width, coin.Height)))
                {
                    myntLista.RemoveAt(i);
                    poang += 10;
                    SkapaMynt();
                    i--;
                    if (poang >= level * 50 && !bossAktiv) { level++; SkapaFiender(); }
                }
            }
            // anrop när spelare plockar up health(grön mynt) +1 liv
            for (int i = 0; i < healthpack.Count; i++)
            {
                if (spelareRect.Intersects(new Rectangle((int)healthpack[i].X, (int)healthpack[i].Y, health.Width, health.Height)))
                {
                    liv++;
                    if (liv > 5) liv = 5;
                    healthpack.RemoveAt(i);
                    i--;
                }
            }
            // anrop när spelare plockar up extra speed kraften, fart på s1 nästan dubblas 
            for (int i = 0; i < krafter.Count; i++)
            {  if (spelareRect.Intersects(new Rectangle((int)krafter[i].X, (int)krafter[i].Y, extraspeed.Width, extraspeed.Height)))
                {
                    krafter.RemoveAt(i);
                    extrafartAktiv = true;
                    speedTimer = 600;
                    s1fart.X = 9f;
                    s1fart.Y = 9f;
                    i--;
                }
            }
            // genom nedra koden vet spelet när bonusen från speed kraften så sluta
            if (extrafartAktiv)
            { speedTimer--;
                if (speedTimer <= 0) { extrafartAktiv = false; s1fart.X = 5f; s1fart.Y = 5f; }
            }

            if (r.Next(0, 400) == 1) SkapaLiv();// chansen för att extraspeed kraft spwanar
            if (r.Next(0, 600) == 1) SkapaKraft();

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
       //Startmenyn::
       {GraphicsDevice.Clear(Color.Black);
            bilder.Begin();

            float skarmCenterH = GraphicsDevice.Viewport.Width / 2;

            if (!speletStart)
            // Här är metoden för att få titeln på startmenyn att studsa som i ett klassiskt nintendo spel genom att avända sinusvåg
            { float tid = (float)gameTime.TotalGameTime.TotalSeconds;
                float titelSkala = 1.9f + (float)Math.Sin(tid * 4.0f) * 0.15f;
                bool visaPrompt = ((int)(tid * 2.5f) % 2) == 0;

                string copyrightText = "Produced by Jasir.R at SSIS,ALL RIGHTS RESERVED";
                Vector2 copyrightStorlek = font.MeasureString(copyrightText);
                bilder.DrawString(font, copyrightText, new Vector2(GraphicsDevice.Viewport.Width - (copyrightStorlek.X * 0.6f) - 15, 15), Color.Gray, 0f, Vector2.Zero, 0.6f, SpriteEffects.None, 0f);

                string titelText = "METANYAHU";
                Vector2 titelStorlek = font.MeasureString(titelText);  Vector2 titelPos = new Vector2(skarmCenterH, 120);  Vector2 titelOrigin = titelStorlek / 2;

                bilder.DrawString(font, titelText, titelPos + new Vector2(4, 4), Color.DarkRed, 0f, titelOrigin, titelSkala, SpriteEffects.None, 0f);
                bilder.DrawString(font, titelText, titelPos, Color.Yellow, 0f, titelOrigin, titelSkala, SpriteEffects.None, 0f);

                if (visaPrompt)
                {
                    string promptText = "TRYCK ENTER FÖR START";
                    Vector2 promptStorlek = font.MeasureString(promptText);
                    bilder.DrawString(font, promptText, new Vector2(skarmCenterH - (promptStorlek.X / 2), 260), Color.White);
                }

                string infoText = "Rör dig med WASD / SPACE = Skjuta";
                Vector2 infoStorlek = font.MeasureString(infoText);   bilder.DrawString(font, infoText, new Vector2(skarmCenterH - (infoStorlek.X / 2), 350), Color.Cyan);

                string varningText = "EN BROTTSLIG POLITKER FÖRSÖKER STÖRTA FREDEN I VÄRLDEN, STOPPA HONOM!!";
                Vector2 varningStorlek = font.MeasureString(varningText); bilder.DrawString(font, varningText, new Vector2(skarmCenterH - (varningStorlek.X / 2), 390), Color.HotPink);

                bilder.End(); base.Draw(gameTime); return;
            }

            bilder.Draw(spelaren, s1position, Color.White);

            foreach (Vector2 skott in skottLista)
                bilder.Draw(skjut, new Rectangle((int)skott.X, (int)skott.Y, 40, 40), Color.Red);

            if (bossAktiv)
                bilder.Draw(monster, new Rectangle((int)b1position.X, (int)b1position.Y, 255, 255), Color.White);
            else
            {
                foreach (Vector2 pos in fiender)
                    bilder.Draw(monster, new Rectangle((int)pos.X, (int)pos.Y, 70, 70), Color.White);
            }

            foreach (Vector2 pos in myntLista) bilder.Draw(coin, pos, Color.Yellow);
            foreach (Vector2 pos in healthpack) bilder.Draw(health, pos, Color.Green);
            foreach (Vector2 pos in krafter) bilder.Draw(extraspeed, pos, Color.Red);

            // HUD I vänstra hörnet under spelet, istället för att använda utskrift skrev jag detta
            bilder.DrawString(font, "Score: " + poang, new Vector2(10, 10), Color.White);
            bilder.DrawString(font, "Health: " + liv, new Vector2(10, 40), Color.White);
            bilder.DrawString(font, "Level: " + level, new Vector2(10, 70), Color.White);

            if (extrafartAktiv) bilder.DrawString(font, "SPEED BOOST!", new Vector2(10, 100), Color.Yellow);// Visar aktiv fart-boost-indikator i gult

            if (speletSlut) // lägger game vver skärmen i mitten om spelet är slut
            {
   string slutText = "GAME OVER";
  Vector2 slutStorlek = font.MeasureString(slutText);
   bilder.DrawString(font, slutText, new Vector2(skarmCenterH, 180), Color.Red, 0f, slutStorlek / 2, 2.3f, SpriteEffects.None, 0f);

   string omstartText = "TRYCK R FÖR ATT SPELA IGEN";
   Vector2 omstartStorlek = font.MeasureString(omstartText);
 bilder.DrawString(font, omstartText, new Vector2(skarmCenterH, 280), Color.White, 0f, omstartStorlek / 2, 1.2f, SpriteEffects.None, 0f);

   string avslutaText = "TRYCK X FÖR ATT AVSLUTA";
                Vector2 avslutaStorlek = font.MeasureString(avslutaText);
                bilder.DrawString(font, avslutaText, new Vector2(skarmCenterH, 335), Color.LightGray, 0f, avslutaStorlek / 2, 1.2f, SpriteEffects.None, 0f);
            }

            bilder.End();
            base.Draw(gameTime);
        }
    }
}
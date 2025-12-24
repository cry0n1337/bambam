using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpaceFight
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new GameForm());
        }
    }

    public class GameForm : Form
    {
        #region поля
        private const int EnemyLives = 3;
        private readonly System.Windows.Forms.Timer logicTimer =
            new System.Windows.Forms.Timer { Interval = 16 };
        private readonly System.Windows.Forms.Timer enemyShootTimer =
            new System.Windows.Forms.Timer { Interval = 900 };

        private readonly RectangleF playerRect = new RectangleF(-30, -15, 60, 30);
        private readonly RectangleF enemyRect = new RectangleF(-30, -15, 60, 30);

        private float playerX, enemyX;
        private float playerY, enemyY;
        private float enemySpeedX = 2f;

        private readonly List<RectangleF> bullets = new List<RectangleF>();
        private readonly List<RectangleF> enemyBullets = new List<RectangleF>();
        private readonly List<RectangleF> pillars = new List<RectangleF>();

        private int enemyLife = EnemyLives;
        private bool gameOver = false;
        private readonly Font scoreFont = new Font("Segoe UI", 14);
        #endregion

        public GameForm()
        {
            Text = "Бой летающих тарелок";
            ClientSize = new Size(800, 600);
            DoubleBuffered = true;
            KeyPreview = true;

            playerX = 100;
            playerY = ClientSize.Height - 100;
            enemyX = ClientSize.Width - 150;
            enemyY = 80;

            pillars.Add(new Rectangle(180, 300, 40, 200));
            pillars.Add(new Rectangle(ClientSize.Width - 220, 300, 40, 200));

            logicTimer.Tick += GameTick;
            enemyShootTimer.Tick += (s, e) => EnemyShoot();
            logicTimer.Start();
            enemyShootTimer.Start();
        }

        #region управление
        private readonly HashSet<Keys> pressed = new HashSet<Keys>();
        protected override void OnKeyDown(KeyEventArgs e)
        {
            pressed.Add(e.KeyCode);
            if (e.KeyCode == Keys.Space) PlayerShoot();
            base.OnKeyDown(e);
        }
        protected override void OnKeyUp(KeyEventArgs e)
        {
            pressed.Remove(e.KeyCode);
            base.OnKeyUp(e);
        }
        #endregion

        #region игровая логика
        private void GameTick(object sender, EventArgs e)
        {
            if (gameOver) return;

            if (pressed.Contains(Keys.Left)) playerX -= 5f;
            if (pressed.Contains(Keys.Right)) playerX += 5f;
            playerX = Math.Max(0, Math.Min(ClientSize.Width - playerRect.Width, playerX));

            enemyX += enemySpeedX;
            if (enemyX <= 0 || enemyX >= ClientSize.Width - enemyRect.Width)
                enemySpeedX *= -1;

            MoveBullets(bullets, -8f);
            MoveBullets(enemyBullets, 8f);

            CheckHits(bullets, enemyBullets, true);   
            CheckHits(enemyBullets, bullets, false);  

            Invalidate();
        }

        private void MoveBullets(List<RectangleF> list, float dy)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var b = list[i];
                b.Y += dy;
                if (b.Y < -20 || b.Y > ClientSize.Height + 20)
                    list.RemoveAt(i);
                else
                    list[i] = b;
            }
        }

        private void CheckHits(List<RectangleF> attackers,
                               List<RectangleF> victims, bool damageEnemy)
        {
            for (int i = attackers.Count - 1; i >= 0; i--)
            {
                var b = attackers[i];
                bool hitPillar = false;
                foreach (var p in pillars)
                    if (b.IntersectsWith(p)) { hitPillar = true; break; }
                if (hitPillar) { attackers.RemoveAt(i); continue; }

                var target = damageEnemy ?
                    new RectangleF(enemyX + enemyRect.X, enemyY + enemyRect.Y,
                                   enemyRect.Width, enemyRect.Height) :
                    new RectangleF(playerX + playerRect.X, playerY + playerRect.Y,
                                   playerRect.Width, playerRect.Height);

                if (b.IntersectsWith(target))
                {
                    attackers.RemoveAt(i);
                    if (damageEnemy)
                    {
                        enemyLife--;
                        if (enemyLife <= 0) EndGame(true);
                    }
                    else
                        EndGame(false);
                }
            }
        }

        private void PlayerShoot()
        {
            bullets.Add(new RectangleF(playerX + playerRect.Width / 2 - 3,
                                       playerY, 6, 12));
        }
        private void EnemyShoot()
        {
            enemyBullets.Add(new RectangleF(enemyX + enemyRect.Width / 2 - 3,
                                            enemyY + enemyRect.Height, 6, 12));
        }

        private void EndGame(bool win)
        {
            gameOver = true;
            logicTimer.Stop();
            enemyShootTimer.Stop();
            MessageBox.Show(win ? "Вы победили!" : "Вы проиграли!",
                            "Конец игры", MessageBoxButtons.OK);
        }
        #endregion

        #region рисование
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var sky = new LinearGradientBrush(ClientRectangle,
                   Color.FromArgb(120, 150, 220), Color.White, 90f))
                g.FillRectangle(sky, ClientRectangle);

            foreach (var p in pillars)
            {
                g.FillRectangle(Brushes.DarkSlateGray, p);
                g.DrawRectangle(Pens.Black, p);
            }

            DrawSaucer(g, playerX, playerY, Color.LightBlue);
            DrawSaucer(g, enemyX, enemyY, Color.OrangeRed);

            foreach (var b in bullets)
                g.FillEllipse(Brushes.Yellow, b);
            foreach (var b in enemyBullets)
                g.FillEllipse(Brushes.Red, b);

            g.DrawString($"Враг: {enemyLife}  Вы: ∞",
                scoreFont, Brushes.Black, 10, 10);
        }

        private void DrawSaucer(Graphics g, float x, float y, Color bodyColor)
        {
            var r = new RectangleF(x, y, 60, 30);
            using (var br = new LinearGradientBrush(r, bodyColor, Color.White, 90f))
                g.FillEllipse(br, r);
            g.DrawEllipse(Pens.Black, r);

            var dome = new RectangleF(x + 20, y - 12, 20, 12);
            g.FillEllipse(Brushes.LightGray, dome);
            g.DrawEllipse(Pens.Black, dome);

            for (int i = 0; i < 6; i++)
            {
                float a = i * (float)Math.PI / 3;
                float px = x + 30 + 25 * (float)Math.Cos(a);
                float py = y + 15 + 10 * (float)Math.Sin(a);
                g.FillEllipse(Brushes.Yellow, px - 3, py - 3, 6, 6);
            }
        }
        #endregion
    }
}
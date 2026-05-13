using System;
using System.Drawing;
using System.Windows.Forms;
using Wolfenstain3DUpdated.Engine;

namespace Wolfenstain3DUpdated
{
    public class MainForm : Form
    {
        private readonly Game game;
        private readonly Timer timer;
        private readonly Bitmap frameBuffer;

        public MainForm()
        {
            Text = "Wolfenstain3D Updated";
            ClientSize = new Size(960, 600);
            DoubleBuffered = true;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;

            frameBuffer = new Bitmap(320, 200);
            game = new Game(frameBuffer.Width, frameBuffer.Height);

            timer = new Timer();
            timer.Interval = 16;
            timer.Tick += OnGameTick;
            timer.Start();

            KeyDown += (sender, args) => game.Input.KeyDown(args.KeyCode);
            KeyUp += (sender, args) => game.Input.KeyUp(args.KeyCode);
        }

        private void OnGameTick(object sender, EventArgs e)
        {
            game.Update();
            using (Graphics graphics = Graphics.FromImage(frameBuffer))
            {
                game.Draw(graphics);
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            e.Graphics.DrawImage(frameBuffer, ClientRectangle);
        }
    }
}

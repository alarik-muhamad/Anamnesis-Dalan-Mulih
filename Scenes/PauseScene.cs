using System.Drawing;
using AnamnesisDalanMulih.Engine;

namespace AnamnesisDalanMulih.Scenes
{
    public sealed class PauseScene : IScene
    {
        private readonly IGameContext _game;
        private readonly PlayScene _play;
        private int _index;
        private bool _confirmExit;
        private readonly string[] _items = { "Lanjutkan", "Settings", "Main Menu" };
        public PauseScene(IGameContext game, PlayScene play) { _game = game; _play = play; }
        public void Update(float dt)
        {
            var input = _game.Input;
            if (_confirmExit)
            {
                if (input.Cancel) _confirmExit = false;
                else if (input.Confirm) _game.ChangeScene(new MenuScene(_game));
                return;
            }
            if (input.Cancel) { _game.ChangeScene(_play); return; }
            if (input.MenuUp) _index = (_index + 2) % 3;
            if (input.MenuDown) _index = (_index + 1) % 3;
            if (!input.Confirm) return;
            switch (_index)
            {
                case 0: _game.ChangeScene(_play); break;
                case 1: _game.ChangeScene(new SettingsScene(_game, this)); break;
                case 2: _confirmExit = true; break;
            }
        }
        public void Draw(Graphics g)
        {
            g.Clear(Color.FromArgb(14, 14, 24));
            Ui.DrawCentered(g, "PAUSED", Ui.Title, Color.White, 22);
            if (_confirmExit)
            {
                Ui.DrawCentered(g, "Kembali ke Main Menu?", Ui.Body, Color.White, 65);
                Ui.DrawCentered(g, "Progres sesi ini akan hilang.", Ui.Body, Color.White, 85);
                Ui.DrawCentered(g, "Enter: Ya    Esc: Batal", Ui.Small, Color.White, 120);
                return;
            }
            for (int i = 0; i < _items.Length; i++)
                Ui.DrawButton(g, new Rectangle(100, 60 + i * 28, 120, 20), _items[i], i == _index);
            Ui.DrawCentered(g, "Esc: lanjutkan   Enter: pilih", Ui.Small, Color.White, 160);
        }
    }
}

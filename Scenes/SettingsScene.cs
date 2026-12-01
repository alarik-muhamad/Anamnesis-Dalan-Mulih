using System;
using System.Drawing;
using System.Windows.Forms;
using AnamnesisDalanMulih.Engine;

namespace AnamnesisDalanMulih.Scenes
{
    public sealed class SettingsScene : IScene
    {
        private readonly IGameContext _game;
        private readonly IScene _back;
        private readonly GameSettings _settings = GameSettings.Current;
        private int _index;
        private bool _saveFailed;
        public SettingsScene(IGameContext game, IScene back) { _game = game; _back = back; }
        public void Update(float dt)
        {
            var input = _game.Input;
            if (input.Cancel || (_index == 3 && input.Confirm))
            {
                if (_settings.Save()) _game.ChangeScene(_back);
                else _saveFailed = true;
                return;
            }
            if (input.MenuUp) _index = (_index + 3) % 4;
            if (input.MenuDown) _index = (_index + 1) % 4;
            int change = (input.WasPressed(Keys.Right) || input.WasPressed(Keys.D) ? 10 : 0)
                       - (input.WasPressed(Keys.Left) || input.WasPressed(Keys.A) ? 10 : 0);
            if (_index == 0) _settings.MusicVolume = Math.Clamp(_settings.MusicVolume + change, 0, 100);
            if (_index == 1) _settings.SfxVolume = Math.Clamp(_settings.SfxVolume + change, 0, 100);
            if (_index == 2 && (change != 0 || input.Confirm)) _settings.ScreenShake = !_settings.ScreenShake;
        }
        public void Draw(Graphics g)
        {
            g.Clear(Color.FromArgb(14, 14, 24));
            Ui.DrawCentered(g, "SETTINGS", Ui.Title, Color.White, 12);
            string[] labels = { $"Music Volume   < {_settings.MusicVolume}% >", $"SFX Volume   < {_settings.SfxVolume}% >", "Screen Shake   " + (_settings.ScreenShake ? "ON" : "OFF"), "Simpan & Kembali" };
            for (int i = 0; i < labels.Length; i++)
                Ui.DrawButton(g, new Rectangle(65, 42 + i * 25, 190, 20), labels[i], i == _index);
            Ui.DrawCentered(g, _saveFailed ? "Gagal menyimpan. Coba lagi." : "Atur volume dan efek kamera", Ui.Small, Color.FromArgb(170,170,190), 145);
            Ui.DrawCentered(g, "W/S: pilih   A/D: ubah   Esc: simpan", Ui.Small, Color.White, 160);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using AnamnesisDalanMulih.Engine;
using AnamnesisDalanMulih.Game;

namespace AnamnesisDalanMulih.Scenes
{
    /// <summary>
    /// Scene gameplay satu area. Menjalankan pemain, musuh, NPC, item, pintu, dialog, dan HUD.
    /// Controls: A/D gerak, Space lompat, E bicara/buka pintu, 1-3 pakai item, F1 debug, Esc menu.
    /// </summary>
    public sealed class PlayScene : IScene, IGameHost
    {
        private sealed class ToastMsg { public string Text; public float Time; }

        private readonly IGameContext _game;
        private readonly GameState _state;
        private readonly GameState _snapshot;   // kondisi saat masuk area, untuk "Coba lagi"
        private readonly int _areaIndex;
        private readonly AreaDef _def;
        private readonly Tilemap _map;
        private readonly Player _player;
        private readonly Camera _camera = new Camera();
        private readonly DialogRunner _dialog;
        private readonly List<ToastMsg> _toasts = new List<ToastMsg>();
        private readonly List<Projectile> _shots = new List<Projectile>();

        private float _respawnX, _respawnY;
        private float _time;
        private float _shake;
        private const float FadeDuration = .35f;
        private float _fadeIn = FadeDuration;
        private float _fadeOut;
        private Action _afterFade;
        private float _areaBanner = 2.8f;
        private sealed class Impact { public float X, Y, Life; public Color Color; }
        private readonly List<Impact> _impacts = new List<Impact>();
        private sealed class Feedback { public float X, Y, VX, VY, Life, MaxLife; public string Text; public Color Color; }
        private readonly List<Feedback> _feedback = new List<Feedback>();
        private readonly Random _fxRandom = new Random();

        private void Burst(float x, float y, Color color, string text, int count = 8)
        {
            if (text == "-1") _impacts.Add(new Impact { X = x, Y = y, Life = .24f, Color = color });
            _feedback.Add(new Feedback { X = x, Y = y - 12, VY = -22, Life = .65f, MaxLife = .65f, Text = text, Color = color });
            for (int i = 0; i < count; i++)
                _feedback.Add(new Feedback { X = x, Y = y, VX = (float)(_fxRandom.NextDouble() * 90 - 45), VY = -15 - _fxRandom.Next(45), Life = .4f, MaxLife = .4f, Color = color });
        }

        private void TickFeedback(float dt)
        {
            for (int i = _impacts.Count - 1; i >= 0; i--)
            {
                _impacts[i].Life -= dt;
                if (_impacts[i].Life <= 0f) _impacts.RemoveAt(i);
            }
            for (int i = _feedback.Count - 1; i >= 0; i--)
            {
                Feedback f = _feedback[i];
                f.Life -= dt;
                if (f.Life <= 0) { _feedback.RemoveAt(i); continue; }
                f.X += f.VX * dt; f.Y += f.VY * dt;
                if (f.Text == null) f.VY += 120 * dt;
            }
        }

        private void DrawFeedback(Graphics g, int cx, int cy)
        {
            foreach (Impact impact in _impacts)
            {
                float progress = 1f - impact.Life / .24f;
                float radius = 3f + 13f * progress;
                using (var pen = new Pen(Color.FromArgb((int)(220 * (1f - progress)), impact.Color)))
                    g.DrawEllipse(pen, impact.X - cx - radius, impact.Y - cy - radius, radius * 2, radius * 2);
            }
            foreach (Feedback f in _feedback)
            {
                Color c = Color.FromArgb((int)(255 * Math.Min(1f, f.Life / f.MaxLife)), f.Color);
                int x = (int)f.X - cx, y = (int)f.Y - cy;
                if (f.Text != null) Ui.DrawText(g, f.Text, Ui.Small, c, x - Ui.MeasureWidth(f.Text, Ui.Small) / 2, y);
                else using (var brush = new SolidBrush(c)) g.FillRectangle(brush, x, y, 2, 2);
            }
        }
        private bool _debug;
        private bool _hiddenHintShown;

        public PlayScene(IGameContext game, GameState state, int areaIndex)
        {
            _game = game;
            _state = state;
            _areaIndex = areaIndex;
            _snapshot = state.Clone();
            _def = Areas.Build(areaIndex);

            Bitmap tileset = AssetManager.TryLoadImage("Tiles/tileset.png"); // boleh null -> outline
            _map = new Tilemap(_def.Level, tileset);

            _player = new Player(_def.SpawnX, _def.SpawnY);
            _respawnX = _def.SpawnX;
            _respawnY = _def.SpawnY;
            _dialog = new DialogRunner(this);

            _camera.Follow(_player.CenterX, _player.CenterY, _map.PixelWidth, _map.PixelHeight);
        }

        // Dipakai tes & IGameHost
        public GameState State { get { return _state; } }
        public Player Hero { get { return _player; } }
        public AreaDef Def { get { return _def; } }
        public bool DialogActive { get { return _dialog.Active; } }
        public Tilemap Map { get { return _map; } }
        public DialogRunner Runner { get { return _dialog; } }
        public List<Projectile> Shots { get { return _shots; } }

        // ---------------------------------------------------------------- IGameHost
        public void Toast(string message)
        {
            _toasts.RemoveAll(t => t.Text == message);
            _toasts.Add(new ToastMsg { Text = message, Time = 2.5f });
            while (_toasts.Count > 3) _toasts.RemoveAt(0);
        }

        public void StartDialog(DialogNode node)
        {
            if (node != null) _dialog.Start(node);
        }

        public void GiveItem(ItemId item)
        {
            GiveItemInternal(item, true, null);
        }

        /// <summary>
        /// Tambah item ke inventori. Kalau penuh, tampilkan pilihan membuang item.
        /// forced = true (hadiah NPC): pemain harus membuang sesuatu. false (item lantai): boleh ditinggalkan.
        /// Item penting (Liontin, Kunci) tidak bisa dibuang.
        /// </summary>
        private static void PlayPickupSound(ItemId item)
        {
            AudioManager.Play(item switch
            {
                ItemId.EmeraldPendant => "pickup-pendant",
                ItemId.Herb => "pickup-herb",
                ItemId.Letter => "pickup-letter",
                ItemId.GateKey => "pickup-key",
                ItemId.MemoryFragment => "pickup-memory",
                _ => "pickup-item"
            });
        }

        private void GiveItemInternal(ItemId item, bool forced, Pickup source)
        {
            ItemInfo info = Items.Get(item);
            if (_state.TryAdd(item))
            {
                if (source != null) source.Taken = true;
                PlayPickupSound(item);
                Toast("Mendapat: " + info.Name);
                return;
            }

            DialogNode prompt = new DialogNode("Inventori penuh", "Tidak ada ruang untuk " + info.Name + ". Buang item yang mana?");
            for (int i = 0; i < GameState.SlotCount; i++)
            {
                ItemId existing = _state.Slots[i];
                if (existing == ItemId.None || Items.Get(existing).Important) continue;

                int slot = i;
                ItemInfo old = Items.Get(existing);
                prompt.Choices.Add(new DialogChoice("Buang " + old.Name, h =>
                {
                    _state.Slots[slot] = item;
                    if (source != null) source.Taken = true;
                    PlayPickupSound(item);
                    Toast("Membuang " + old.Name + ", mendapat " + info.Name);
                }, null));
            }
            if (!forced)
            {
                prompt.Choices.Add(new DialogChoice("Tinggalkan " + info.Name, h =>
                {
                    if (source != null) source.Declined = true;
                }, null));
            }

            if (prompt.Choices.Count == 0)
            {
                Toast("Inventori penuh item penting");
                return;
            }
            StartDialog(prompt);
        }

        // ---------------------------------------------------------------- Update
        public void Update(float dt)
        {
            InputState input = _game.Input;
            _time += dt;
            _fadeIn = Math.Max(0f, _fadeIn - dt);
            _areaBanner = Math.Max(0f, _areaBanner - dt);
            if (_afterFade != null)
            {
                _fadeOut = Math.Min(FadeDuration, _fadeOut + dt);
                if (_fadeOut >= FadeDuration)
                {
                    Action next = _afterFade;
                    _afterFade = null;
                    next();
                }
                return;
            }
            _shake = Math.Max(0f, _shake - dt);
            TickToasts(dt);
            TickFeedback(dt);
            if (input.DebugToggle) _debug = !_debug;

            if (_dialog.Active)
            {
                _dialog.Update(dt, input);
                return;
            }

            if (input.Cancel)
            {
                _game.ChangeScene(new PauseScene(_game, this));
                return;
            }

            for (int i = 0; i < GameState.SlotCount; i++)
                if (input.SlotPressed(i)) UseSlot(i);

            float prevBottom = _player.Y + Player.Height;
            _player.Update(dt, input, _map);

            foreach (Npc n in _def.Npcs)
                n.FacingRight = _player.CenterX > n.X + Npc.W / 2f;
            foreach (Enemy e in _def.Enemies)
                if (e.Alive) e.Update(dt, _map, _player, _shots);

            if (UpdateShots(dt)) return;
            if (CheckHazards()) return;
            if (CheckEnemies(prevBottom, input)) return;
            CheckPickups();
            CheckCheckpoints();
            CheckTriggers();
            if (_dialog.Active) return;

            if (input.Interact) TryInteract();

            _camera.Follow(_player.CenterX, _player.CenterY, _map.PixelWidth, _map.PixelHeight);
        }

        private void TickToasts(float dt)
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toasts[i].Time -= dt;
                if (_toasts[i].Time <= 0f) _toasts.RemoveAt(i);
            }
        }

        private void UseSlot(int i)
        {
            ItemId id = _state.Slots[i];
            if (id == ItemId.None) return;

            ItemInfo info = Items.Get(id);
            if (!info.Usable)
            {
                Toast(info.Name + ": simpan untuk nanti");
                return;
            }
            if (id == ItemId.Herb)
            {
                if (_state.Hp >= _state.MaxHp) { Toast("HP sudah penuh"); return; }
                _state.Hp++;
                AudioManager.Play("heal");
                Burst(_player.CenterX, _player.Y, Color.LightGreen, "+1 HP");
                _state.Slots[i] = ItemId.None;
                Toast("Ramuan dipakai: HP +1");
            }
        }

        /// <summary>Peluru dan gelombang musuh: gerak, hilang di dinding, melukai pemain kalau kena. true = game over.</summary>
        private bool UpdateShots(float dt)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Projectile s = _shots[i];
                s.Update(dt, _map);

                if (!s.Dead && _player.Invuln <= 0f && s.Overlaps(_player))
                {
                    s.Dead = true;
                    _state.Hp--;
                    AudioManager.Play("hit");
                    _shake = 0.18f;
                    Burst(_player.CenterX, _player.Y, Color.Salmon, "-1");
                    if (_state.Hp <= 0) { GameOver(); return true; }
                    _player.Hurt(s.VX >= 0f ? 1 : -1);
                }
                if (s.Dead) _shots.RemoveAt(i);
            }
            return false;
        }

        /// <summary>Duri / jurang: kurangi 1 HP, kembali ke checkpoint. true = scene berganti (game over).</summary>
        private bool CheckHazards()
        {
            bool pit = _player.Y > _map.PixelHeight + 32;
            bool spike = _player.Invuln <= 0f && _player.IsTouchingHazard(_map);
            if (!pit && !spike) return false;

            _state.Hp--;
                    AudioManager.Play("hit");
                    _shake = 0.18f;
                    Burst(_player.CenterX, _player.Y, Color.Salmon, "-1");
            if (_state.Hp <= 0) { GameOver(); return true; }

            _player.Respawn(_respawnX - Player.Width / 2f, _respawnY - Player.Height);
            Toast("Terluka! Kembali ke tempat istirahat");
            return false;
        }

        /// <summary>Injak musuh = lukai musuh + pantul. Sentuh dari samping = pemain terluka.</summary>
        private bool CheckEnemies(float prevBottom, InputState input)
        {
            foreach (Enemy e in _def.Enemies)
            {
                HitResult r = Combat.Check(_player, e, prevBottom);
                if (r == HitResult.Stomp)
                {
                    bool damaged = e.Hit(1);
                    if (damaged) { AudioManager.Play("deal-damage"); _shake = 0.12f; Burst(e.CenterX, e.Y, Color.Gold, "-1", e.Alive ? 8 : 20); }
                    _player.Throw(ThrowDirection(e), input.JumpHeld);
                    if (!damaged && e.Hidden && !_hiddenHintShown)
                    {
                        _hiddenHintShown = true;
                        Toast("Kebal! Tunggu ia keluar dari persembunyian");
                    }
                    if (damaged && !e.Alive)
                    {
                        Toast(e.Name + " lenyap");
                        if (e.OnDefeat != null) e.OnDefeat(this);
                    }
                    if (_dialog.Active) break;
                }
                else if (r == HitResult.PlayerHurt)
                {
                    _state.Hp--;
                    AudioManager.Play("hit");
                    _shake = 0.18f;
                    Burst(_player.CenterX, _player.Y, Color.Salmon, "-1");
                    if (_state.Hp <= 0) { GameOver(); return true; }
                    _player.Hurt(_player.CenterX < e.CenterX ? -1 : 1);
                }
            }
            return false;
        }

        /// <summary>Arah lemparan: menjauhi musuh, tapi dibalik kalau mendaratnya di jurang atau duri.</summary>
        private int ThrowDirection(Enemy e)
        {
            int dir = _player.CenterX < e.CenterX ? -1 : 1;
            if (LandingSafe(dir)) return dir;
            return LandingSafe(-dir) ? -dir : dir;
        }

        private bool LandingSafe(int dir)
        {
            int ts = Tilemap.TileSize;
            int col = (int)Math.Floor((_player.CenterX + dir * 44f) / ts);
            int top = (int)Math.Floor((_player.Y + Player.Height) / ts);
            for (int r = top; r <= top + 4; r++)
            {
                if (_map.IsSolid(col, r)) return !_map.IsHazard(col, r - 1);
            }
            return false; // tidak ada lantai = jurang
        }

        private void CheckPickups()
        {
            foreach (Pickup p in _def.Pickups)
            {
                if (p.Taken) continue;

                if (!p.Overlaps(_player))
                {
                    if (p.Declined && !p.Near(_player, 30f)) p.Declined = false;
                    continue;
                }
                if (p.Declined) continue;

                if (p.Item == ItemId.MemoryFragment)
                {
                    p.Taken = true;
                    _state.MemoryFragments++;
                    PlayPickupSound(p.Item);
                    Burst(p.X + 5, p.Y, Color.Cyan, "+1 Fragmen");
                    Toast("Fragmen ingatan: " + _state.MemoryFragments + "/3");
                    continue;
                }
                GiveItemInternal(p.Item, false, p);
                if (_dialog.Active) return;
            }
        }

        private void CheckCheckpoints()
        {
            foreach (Checkpoint c in _def.Checkpoints)
            {
                if (c.Active || !c.Overlaps(_player)) continue;

                foreach (Checkpoint other in _def.Checkpoints) other.Active = false;
                c.Active = true;
                AudioManager.Play("checkpoint");
                _respawnX = c.X;
                _respawnY = c.Y;

                if (_state.Hp < _state.MaxHp)
                {
                    Burst(_player.CenterX, _player.Y, Color.LightGreen, "+" + (_state.MaxHp - _state.Hp) + " HP");
                    _state.Hp = _state.MaxHp;
                    Toast("Tempat istirahat: HP pulih");
                }
                else Toast("Tempat istirahat");
            }
        }

        private void CheckTriggers()
        {
            foreach (Trigger t in _def.Triggers)
            {
                if (_state.Flag(t.Flag) || !t.Contains(_player)) continue;
                _state.Set(t.Flag);
                StartDialog(t.Dialog(_state));
                return;
            }
        }

        private void TryInteract()
        {
            foreach (Npc n in _def.Npcs)
            {
                if (n.InRange(_player)) { StartDialog(n.Dialog(_state)); return; }
            }
            foreach (Door d in _def.Doors)
            {
                if (!d.InRange(_player)) continue;

                if (d.CanOpen(_state))
                {
                    AudioManager.Play("stage-clear");
                    _afterFade = () =>
                    {
                        if (d.NextArea >= 0 && d.NextArea < Areas.Count)
                            _game.ChangeScene(new IntroScene(_game, _state, d.NextArea));
                        else
                            _game.ChangeScene(new EndingScene(_game, _state, _state.GetEnding()));
                    };
                }
                else StartDialog(d.LockedDialog);
                return;
            }
        }

        private void GameOver()
        {
            AudioManager.Play("death");
            _snapshot.Deaths = _state.Deaths + 1;
            _snapshot.Hp = _snapshot.MaxHp;
            _game.ChangeScene(new GameOverScene(_game, _snapshot, _areaIndex));
        }

        // ---------------------------------------------------------------- Draw
        public void Draw(Graphics g)
        {
            g.Clear(_def.Bg);

            int cx = _camera.X, cy = _camera.Y;
            if (GameSettings.Current.ScreenShake && _shake > 0f)
            {
                cx += (int)Math.Round(Math.Sin(_shake * 130f) * 3 * (_shake / .18f));
                cy += (int)Math.Round(Math.Cos(_shake * 110f) * 3 * (_shake / .18f));
            }
            _map.Draw(g, cx, cy);

            foreach (Checkpoint c in _def.Checkpoints) c.Draw(g, cx, cy);
            foreach (Door d in _def.Doors) d.Draw(g, cx, cy, d.CanOpen(_state));
            foreach (Pickup p in _def.Pickups) p.Draw(g, cx, cy, _time);
            foreach (Npc n in _def.Npcs) n.Draw(g, cx, cy);
            foreach (Enemy e in _def.Enemies) e.Draw(g, cx, cy);
            foreach (Projectile s in _shots) s.Draw(g, cx, cy);
            _player.Draw(g, cx, cy);
            DrawFeedback(g, cx, cy);

            if (!_dialog.Active) DrawPrompts(g, cx, cy);

            DrawLowHp(g);
            DrawHud(g);
            if (_areaIndex == 2 && !_dialog.Active) DrawMemoryHud(g);
            if (!_dialog.Active)
            {
                DrawAreaBanner(g);
                DrawToasts(g);
            }
            _dialog.Draw(g);
            if (_debug) DrawDebug(g);
            float fade = Math.Max(_fadeIn, _fadeOut) / FadeDuration;
            if (fade > 0f)
            {
                Ui.FillBox(g, new Rectangle(0, 0, GameWindow.ViewW, GameWindow.ViewH), Color.FromArgb((int)(255 * fade), Color.Black));
                Ui.FadeQueuedText(fade);
            }
        }

        private void DrawPrompts(Graphics g, int cx, int cy)
        {
            Color c = Color.FromArgb(255, 220, 90);
            foreach (Npc n in _def.Npcs)
                if (n.InRange(_player))
                {
                    DrawPrompt(g, "[E] Bicara", (int)n.X - cx + Npc.W / 2, (int)n.Y - cy - 15, c);
                    return;
                }
            foreach (Door d in _def.Doors)
                if (d.InRange(_player))
                {
                    bool open = d.CanOpen(_state);
                    DrawPrompt(g, open ? "[E] Masuk" : "[E] Terkunci", (int)d.X - cx, (int)d.Y - cy - 15, open ? c : Color.Salmon);
                    return;
                }
        }

        private void DrawPrompt(Graphics g, string text, int x, int y, Color color)
        {
            int half = (int)Math.Ceiling(Ui.MeasureWidth(text, Ui.Small) / 2f) + 4;
            Ui.DrawTag(g, text, Math.Clamp(x, half, GameWindow.ViewW - half), Math.Clamp(y, 38, 145), color);
        }

        private void DrawAreaBanner(Graphics g)
        {
            if (_areaBanner <= 0f) return;
            int alpha = (int)(255 * Math.Min(1f, _areaBanner / .5f));
            Ui.FillBox(g, new Rectangle(35, 40, 250, 19), Color.FromArgb(alpha * 3 / 4, 12, 14, 24));
            Ui.DrawCentered(g, _def.Title, Ui.Body, Color.FromArgb(alpha, Color.WhiteSmoke), 44);
        }

        private void DrawLowHp(Graphics g)
        {
            if (_state.Hp != 1) return;
            int alpha = (int)(65 + 20 * Math.Sin(_time * 4f));
            Color c = Color.FromArgb(alpha, 210, 30, 50);
            Ui.FillBox(g, new Rectangle(0, 0, GameWindow.ViewW, 3), c);
            Ui.FillBox(g, new Rectangle(0, GameWindow.ViewH - 3, GameWindow.ViewW, 3), c);
            Ui.FillBox(g, new Rectangle(0, 3, 3, GameWindow.ViewH - 6), c);
            Ui.FillBox(g, new Rectangle(GameWindow.ViewW - 3, 3, 3, GameWindow.ViewH - 6), c);
        }

        private void DrawMemoryHud(Graphics g)
        {
            Ui.FillBox(g, new Rectangle(104, 3, 112, 15), Color.FromArgb(210,18,20,30));
            Ui.DrawCentered(g, "Fragmen " + _state.MemoryFragments + "/3", Ui.Small, Color.Cyan, 6);
            foreach (Enemy e in _def.Enemies)
            {
                if (e.Name != "Penyesalan" || !e.Alive || Math.Abs(e.CenterX - _player.CenterX) > 160f) continue;
                Ui.FillBox(g, new Rectangle(85, 22, 150, 24), Color.FromArgb(220,18,20,30));
                Ui.DrawCentered(g, "Penyesalan - Fase " + (e.Enraged ? "2" : "1") + "  " + e.Hp + "/" + e.MaxHp, Ui.Small, Color.WhiteSmoke, 24);
                Ui.FillBox(g, new Rectangle(91, 36, 138, 6), Color.FromArgb(65,45,65));
                Ui.FillBox(g, new Rectangle(91, 36, 138 * e.Hp / e.MaxHp, 6), e.Enraged ? Color.OrangeRed : Color.MediumPurple);
            }
        }

        private void DrawHud(Graphics g)
        {
            Color line = Color.FromArgb(150, 150, 170);
            Ui.FillBox(g, new Rectangle(3, 3, Math.Max(68, _state.MaxHp * 13 + 6), 27), Color.FromArgb(210, 18, 20, 30));
            Ui.DrawText(g, "HP " + _state.Hp + "/" + _state.MaxHp, Ui.Small, _state.Hp == 1 ? Color.Salmon : Color.WhiteSmoke, 6, 17);
            Ui.FillBox(g, new Rectangle(GameWindow.ViewW - 9 - GameState.SlotCount * 20, 3, GameState.SlotCount * 20 + 6, 33), Color.FromArgb(210, 18, 20, 30));

            for (int i = 0; i < _state.MaxHp; i++)
            {
                Rectangle r = new Rectangle(6 + i * 13, 6, 11, 9);
                Ui.DrawBox(g, r, line);
                if (i < _state.Hp)
                    Ui.FillBox(g, new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4), Color.FromArgb(235, 90, 110));
            }

            for (int i = 0; i < GameState.SlotCount; i++)
            {
                int x = GameWindow.ViewW - 6 - GameState.SlotCount * 20 + i * 20;
                Ui.DrawBox(g, new Rectangle(x, 6, 18, 18), line);
                if (!_dialog.Active)
                    Ui.DrawText(g, (i + 1).ToString(), Ui.Small, Color.FromArgb(110, 110, 130), x + 6, 25);

                ItemId id = _state.Slots[i];
                if (id != ItemId.None)
                {
                    ItemInfo info = Items.Get(id);
                    Ui.DrawText(g, info.Glyph.ToString(), Ui.Body, info.Color, x + 5, 9);
                }
            }
        }

        private void DrawToasts(Graphics g)
        {
            for (int i = 0; i < _toasts.Count; i++)
            {
                ToastMsg toast = _toasts[i];
                int y = 162 - (_toasts.Count - 1 - i) * 14;
                int alpha = (int)(255 * Math.Min(1f, toast.Time / .4f));
                int width = Math.Min(316, (int)Math.Ceiling(Ui.MeasureWidth(toast.Text, Ui.Small)) + 10);
                Ui.FillBox(g, new Rectangle((GameWindow.ViewW - width) / 2, y, width, 13), Color.FromArgb(alpha * 3 / 4, 12, 14, 24));
                Ui.DrawCentered(g, toast.Text, Ui.Small, Color.FromArgb(alpha, 235, 235, 245), y + 2);
            }
        }

        private void DrawDebug(Graphics g)
        {
            string flags = string.Join(",", new List<string>(_state.Flags).ToArray());
            string text = "Area " + (_areaIndex + 1) + "  HP " + _state.Hp + "/" + _state.MaxHp +
                          "  Karma " + _state.Karma + " (+" + _state.GoodActs + "/-" + _state.BadActs + ")" +
                          "  Ending: " + _state.GetEnding() + "\nFlag: " + flags;
            Ui.DrawWrapped(g, text, Ui.Small, Color.FromArgb(255, 220, 90), new Rectangle(6, 92, 308, 40), false);
        }
    }
}

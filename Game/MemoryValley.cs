using System;
using System.Drawing;
namespace AnamnesisDalanMulih.Game
{
    public static partial class Areas
    {
        private static AreaDef MemoryValley()
        {
            var a = new AreaDef { Title = "AREA 3 - LEMBAH INGATAN", Level = "Levels/memory_valley.csv", Bg = Color.FromArgb(25, 18, 39), SpawnX = TileX(1)+3, SpawnY = Feet(10, Player.Height), Intro = new[] { "Di balik desa, lembah sunyi menyimpan serpihan masa lalu.", "Kunci masih di tanganmu. Namun ada ingatan yang harus kau temukan sebelum pulang." } };
            a.Npcs.Add(new Npc("Penjaga Ingatan", TileX(5)+3, Feet(10,Npc.H), Color.LightSteelBlue, s => Dlg.Say("Penjaga Ingatan", "Cari tiga fragmen berkilau. Lompati duri dan jurang. Penyesalan menjaga pintu di timur.")));
            foreach (int c in new[] { 3, 23, 43, 54, 76 }) a.Checkpoints.Add(new Checkpoint(TileX(c)+8,160));
            int[] cols = { 12, 32, 48 }; int[] rows = { 8, 8, 8 };
            for (int i=0;i<3;i++) a.Pickups.Add(new Pickup(ItemId.MemoryFragment,TileX(cols[i])+3,Feet(rows[i],Pickup.Size)-1));
            a.Pickups.Add(new Pickup(ItemId.Herb,TileX(44)+3,Feet(10,Pickup.Size)-1));
            foreach (int c in new[] { 17, 38 })
            {
                var e = new Enemy("Bayang Ingatan",TileX(c)+2,Feet(10,12),12,12,2,35f,Color.MediumPurple);
                e.Behavior=EnemyBehavior.Charger; e.MinX=TileX(c-2); e.MaxX=TileX(c+3); a.Enemies.Add(e);
            }
            foreach (int c in new[] { 26, 51 })
            {
                var e = new Enemy("Bisikan Palsu",TileX(c)+2,Feet(10,12),12,12,2,0f,Color.Turquoise);
                e.Behavior=EnemyBehavior.Shooter; a.Enemies.Add(e);
            }
            a.Triggers.Add(Zone("memory_boss_intro",55,2,s=>Whisper("Penyesalan menjaga jalan ini. Hindari terjangan dan proyektilnya. Injak saat ia lelah.","Saat separuh nyawanya hilang, ia menerjang lebih cepat dan menembak tiga kali.")));
            var boss = new Enemy("Penyesalan",TileX(65),Feet(10,22),22,22,6,26f,Color.MediumVioletRed);
            boss.Behavior=EnemyBehavior.Regret; boss.MinX=TileX(58); boss.MaxX=TileX(74);
            boss.OnDefeat=h=> { h.State.Set("memory_boss_done"); h.StartDialog(Dlg.Say("Penyesalan","Masa lalu tidak bisa diubah. Tetapi kau masih bisa memilih langkah berikutnya.")); };
            a.Enemies.Add(boss);
            a.Doors.Add(new Door(TileX(80),160-Door.H,3,s=>s.MemoryFragments>=3 && s.Flag("memory_boss_done"),Dlg.Say("Bisikan","Temukan tiga fragmen ingatan dan kalahkan Penyesalan sebelum melanjutkan.")));
            return a;
        }
    }
}

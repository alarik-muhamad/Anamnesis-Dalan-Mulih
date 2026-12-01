using System;
using System.IO;
using System.Text.Json;

namespace AnamnesisDalanMulih.Engine
{
    public sealed class GameSettings
    {
        public int MusicVolume { get; set; } = 80;
        public int SfxVolume { get; set; } = 70;
        public bool ScreenShake { get; set; } = true;
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AnamnesisDalanMulih", "settings.json");
        public static GameSettings Current { get; } = Load();
        private static GameSettings Load()
        {
            try
            {
                var s = JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(FilePath));
                if (s != null)
                {
                    s.MusicVolume = Math.Clamp(s.MusicVolume, 0, 100);
                    s.SfxVolume = Math.Clamp(s.SfxVolume, 0, 100);
                    return s;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) { }
            return new GameSettings();
        }
        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { return false; }
        }
    }
}

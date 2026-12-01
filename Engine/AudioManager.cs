using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using NAudio.Wave;

namespace AnamnesisDalanMulih.Engine
{
    public static class AudioManager
    {
        private sealed class Voice : IDisposable
        {
            public AudioFileReader Reader;
            public WaveOutEvent Output;
            public void Dispose() { Output?.Dispose(); Reader?.Dispose(); }
        }
        private static Voice _music;
        private static readonly List<Voice> Effects = new List<Voice>();
        private static Voice Open(string name, int volume)
        {
            var v = new Voice();
            try
            {
                v.Reader = new AudioFileReader(Path.Combine(AppContext.BaseDirectory, "Assets", "Audio", name + ".mp3"));
                v.Reader.Volume = volume / 100f;
                v.Output = new WaveOutEvent();
                v.Output.Init(v.Reader);
                v.Output.Play();
                return v;
            }
            catch (Exception ex) { v.Dispose(); Debug.WriteLine("Audio: " + ex.Message); return null; }
        }
        public static void Start() { if (_music == null) _music = Open("music", GameSettings.Current.MusicVolume); }
        public static void Play(string name)
        {
            var v = Open(name, GameSettings.Current.SfxVolume);
            if (v != null) Effects.Add(v);
        }
        public static void Update()
        {
            var settings = GameSettings.Current;
            if (_music != null)
            {
                _music.Reader.Volume = settings.MusicVolume / 100f;
                if (_music.Output.PlaybackState == PlaybackState.Stopped)
                {
                    _music.Reader.Position = 0;
                    _music.Output.Play();
                }
            }
            for (int i = Effects.Count - 1; i >= 0; i--)
            {
                var v = Effects[i];
                if (v.Output.PlaybackState == PlaybackState.Stopped) { v.Dispose(); Effects.RemoveAt(i); }
                else v.Reader.Volume = settings.SfxVolume / 100f;
            }
        }
        public static void Shutdown()
        {
            _music?.Dispose(); _music = null;
            foreach (var v in Effects) v.Dispose();
            Effects.Clear();
        }
    }
}

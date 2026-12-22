using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lupinechecker.Menu
{
    internal sealed class SpotifyPage
    {
        private readonly Spotify _spotify = new Spotify();
        private Texture2D? _cover;
        private byte[]? _coverFile;
        private bool _warned;

        public void Draw(MenuCanvas canvas)
        {
            _spotify.Poll(Time.unscaledTime);
            if (_spotify.State == SpotifyState.NotRunning)
            {
                canvas.Text(MenuLayout.Text(1), "Spotify is not open on this PC.");
                canvas.Button(MenuLayout.Action(0, 0), "Open Spotify", false, () => Application.OpenURL("spotify:"));
                return;
            }

            LoadCover();
            canvas.Heading(MenuLayout.SongPanel, MenuLayout.Song, _spotify.Song, MenuLayout.Artist, _spotify.Artist);
            canvas.Picture(MenuLayout.Cover, _cover);

            bool playing = _spotify.State == SpotifyState.Playing;
            canvas.IconButton(MenuLayout.PreviousSong, Icon.Previous, () => _spotify.Send(Spotify.Command.Previous));
            canvas.IconButton(MenuLayout.NextSong, Icon.Next, () => _spotify.Send(Spotify.Command.Next));
            canvas.IconButton(MenuLayout.PlayPause, playing ? Icon.Pause : Icon.Play, () => _spotify.Send(Spotify.Command.PlayPause));
        }

        public void Destroy()
        {
            if (_cover != null)
                Object.Destroy(_cover);
        }

        private void LoadCover()
        {
            if (_spotify.CoverProblem != null && !_warned)
            {
                _warned = true;
                Debug.LogWarning($"[Lupinechecker] No album covers: {_spotify.CoverProblem}");
            }

            byte[]? file = _spotify.Cover;
            if (ReferenceEquals(file, _coverFile))
                return;

            bool same = file != null && _coverFile != null && file.AsSpan().SequenceEqual(_coverFile);
            _coverFile = file;
            if (same)
                return;

            if (_cover != null)
                Object.Destroy(_cover);
            _cover = null;
            if (file == null)
                return;

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            if (texture.LoadImage(file))
                _cover = texture;
            else
                Object.Destroy(texture);
        }
    }
}

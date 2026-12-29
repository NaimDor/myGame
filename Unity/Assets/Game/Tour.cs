using System.Collections;
using System.IO;
using RaccoonRush.Core;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Desktop test builds only: with "-tour FOLDER" the game walks through its screens, plays a match by itself and saves pictures.
    /// The Screenshots job on GitHub uses it. It is compiled out of the phone build.
    /// </summary>
    public sealed partial class GameApp
    {
        bool _autoplay = false;
        partial void TourStep();
#if UNITY_STANDALONE
        string _tour; bool _tourChecked;
        partial void TourStep()
        {
            if (_tourChecked) return; _tourChecked = true;
            string[] a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-tour"); if (i < 0 || i + 1 >= a.Length) return;
            _tour = a[i + 1]; Directory.CreateDirectory(_tour); Application.runInBackground = true; StartCoroutine(Tour());
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); File.WriteAllBytes(Path.Combine(_tour, name + ".png"), t.EncodeToPNG()); Destroy(t);
        }

        IEnumerator Tour()
        {
            Time.captureFramerate = 30;   // game time follows the frames, however slowly they are drawn
            yield return new WaitForSeconds(1); yield return Shot("01-menu"); _screen = Screens.Raccoons;
            for (int i = 0; i < RaccoonModel.All.Length; i++) { _who = i; Dress(); yield return new WaitForSeconds(1.4f); yield return Shot("02-" + RaccoonModel.All[i]); }
            _screen = Screens.Wardrobe;
            for (int i = 0; i < Catalog.All.Length; i++) { _stage.Dress(i % RaccoonModel.All.Length, new[] { Catalog.All[i] }); yield return new WaitForSeconds(1.2f); yield return Shot("03-" + Catalog.All[i].Id); }
            _who = 0; Dress(); _autoplay = true; Begin(); yield return new WaitForSeconds(2.5f); yield return Shot("04-countdown"); yield return new WaitForSeconds(1);
            for (int i = 0; i < 24 && _screen == Screens.Playing; i++) { yield return new WaitForSeconds(i < 12 ? 0.7f : 4); yield return Shot("05-match-" + i.ToString("00")); }
            while (_screen == Screens.Playing) { for (int k = 0; k < 60 && !_match.Over; k++) { for (int i = 0; i < 4; i++) _inputs[i] = _bots[i].Decide(_match); _match.Tick(_inputs); _view.OnTick(); } yield return null; }
            yield return new WaitForSeconds(1.5f); yield return Shot("06-results"); Application.Quit();
        }
#endif
    }
}

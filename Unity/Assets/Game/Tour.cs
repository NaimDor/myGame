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
        bool _autoplay = false, _photo = false;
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
            // Two random houses: the whole of each from above, then every room as the player sees it.
            _who = 0; Dress(); _autoplay = _photo = true;
            for (int day = 1, done = 0; done < 2; day++)
            {
                _daily = day; Begin(); if (_match.Twist == Twist.PowerCut) continue; done++; _count = 99; var plan = _view.Plan; var h = plan.House; _view.Watch = new Vector3(h.Width / 2f, 0, -h.Height / 2f); _view.Away = 3.1f; yield return new WaitForSeconds(0.3f); yield return Shot($"07-house{day}-all"); _view.Away = 1;
                for (int r = 1; r < plan.Rooms.Count && r <= 7; r++)
                {
                    float x = 0, y = 0; int n = 0; for (int i = 0; i < plan.RoomOf.Length; i++) if (plan.RoomOf[i] == r) { x += i % h.Width + 0.5f; y += i / h.Width + 0.5f; n++; }
                    if (n < 12) continue; _view.Watch = MatchView.World(new Vec2(x / n, y / n)); yield return new WaitForSeconds(0.2f); yield return Shot($"07-house{day}-{r}-{plan.Rooms[r]}");
                }
                _view.Watch = MatchView.World(h.Cans[0]) + new Vector3(2, 0, -1.5f); yield return new WaitForSeconds(0.2f); yield return Shot($"07-house{day}-garden");
            }
            _daily = NoDaily; _photo = false;
            Begin(); yield return new WaitForSeconds(2.5f); yield return Shot("04-countdown"); yield return new WaitForSeconds(1);
            for (int i = 0; i < 24 && _screen == Screens.Playing; i++) { yield return new WaitForSeconds(i < 12 ? 0.7f : 4); yield return Shot("05-match-" + i.ToString("00")); }
            while (_screen == Screens.Playing) { for (int k = 0; k < 60 && !_match.Over; k++) { for (int i = 0; i < 4; i++) _inputs[i] = _bots[i].Decide(_match); _match.Tick(_inputs); _view.OnTick(); } yield return null; }
            yield return new WaitForSeconds(1.5f); yield return Shot("06-results"); Application.Quit();
        }
#endif
    }
}

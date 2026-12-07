using System;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Ebeveyn şifresi pencereleri. Şifre varsa ebeveyn kapısı (paydos atlama, ebeveyn köşesi, satın alma) yalnız şifreyle açılır.
    /// Unutulursa iki basamaklı çarpmayla sıfırlanır. Şifre profilde yalnız tuzlu özet olarak durur.
    /// </summary>
    public static class PinModal
    {
        private static readonly ParentPinGate Gate = new ParentPinGate();

        /// <summary>Tuş takımı: girilen haneler noktalarla görünür; dolunca onFull çağrılır.</summary>
        private static Action Keypad(RectTransform card, int len, bool masked, Action<string> onFull)
        {
            string typed = "";
            var dots = Ui.Label(card, "", 90, Theme.Ink, TextAnchor.MiddleCenter, true);
            void Draw() { var t = ""; for (int i = 0; i < len; i++) t += i < typed.Length ? (masked ? "● " : typed[i] + " ") : "○ "; dots.text = t.TrimEnd(); }
            Draw();
            var grid = Ui.Rect(card, "Keys");
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(250, 140); gl.spacing = new Vector2(20, 20); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 3; gl.childAlignment = TextAnchor.MiddleCenter;
            Ui.Size(grid.gameObject, -1, 4 * 140 + 60);
            foreach (var key in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", " " })
            {
                string kk = key;
                if (kk == " ") { Ui.Rect(grid, "Empty"); continue; }
                Ui.Button(grid, kk, () =>
                {
                    Haptic.Tick();
                    if (kk == "⌫") { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); Draw(); return; }
                    if (typed.Length >= len) return;
                    typed += kk; Draw();
                    if (typed.Length == len) { var v = typed; typed = ""; onFull(v); Draw(); }
                }, Theme.Neutral, Theme.Ink, -1, 140, 60);
            }
            return () => { typed = ""; Draw(); };
        }

        /// <summary>Şifreyi sor; doğruysa onOk. Kilitliyken bekleme süresi yazar.</summary>
        public static void Verify(App app, Action onOk)
        {
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("parent.title"), 56, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("pin.enter"), 40, Theme.InkSoft, TextAnchor.MiddleCenter);
            var msg = Ui.Label(card, "", 36, Theme.Red, TextAnchor.MiddleCenter);
            Keypad(card, ParentPinGate.Length, true, v =>
            {
                var r = Gate.Check(app.Profile, v, Time.unscaledTime);
                if (r == ParentGate.Answer.Ok) { Audio.Play("gate_ok"); app.Nav.Close(card); Analytics.Track("gate_open", ("reason", "pin")); onOk?.Invoke(); return; }
                Audio.Play("gate_wrong"); Fx.Shake((RectTransform)msg.transform, 12, 0.3f);
                msg.text = r == ParentGate.Answer.Locked ? Loc.F("parent.gate_wait", ("n", Mathf.CeilToInt((float)Gate.LockSecondsLeft(Time.unscaledTime)))) : Loc.T("pin.wrong");
            });
            Ui.Button(card, Loc.T("pin.forgot"), () => { app.Nav.Close(card); Forgot(app, onOk); }, new Color(0, 0, 0, 0), Theme.InkSoft, -1, 90, 36);
        }

        /// <summary>Unuttum: iki basamaklı çarpma (çocuk için zor, ebeveyn için hesap makinesiyle bile kolay). Doğruysa şifre silinir.</summary>
        private static void Forgot(App app, Action onOk)
        {
            var (a, b) = ParentPinGate.ResetQuestion(new System.Random());
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("pin.forgot"), 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            Ui.Label(card, Loc.T("pin.forgot_body"), 36, Theme.InkSoft, TextAnchor.MiddleCenter);
            Ui.Label(card, $"{a} × {b} = ?", 84, Theme.Ink, TextAnchor.MiddleCenter, true);
            int ans = a * b, len = ans.ToString().Length;
            var msg = Ui.Label(card, "", 36, Theme.Red, TextAnchor.MiddleCenter);
            Keypad(card, len, false, v =>
            {
                if (v == ans.ToString())
                {
                    app.Profile.ParentPin = ""; app.Save(); app.Nav.Close(card);
                    Analytics.Track("pin_reset"); app.Nav.Toast(Loc.T("pin.reset_done")); onOk?.Invoke();
                }
                else { Audio.Play("gate_wrong"); app.Nav.Close(card); }   // yanlış: pencere kapanır (deneme-yanılma zahmetli olsun)
            });
        }

        /// <summary>Yeni şifre: iki kez gir, aynıysa kaydet.</summary>
        public static void Create(App app, Action onDone)
        {
            var card = app.Nav.Modal(true);
            Ui.Label(card, Loc.T("pin.create"), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            var info = Ui.Label(card, Loc.T("pin.create_body"), 36, Theme.InkSoft, TextAnchor.MiddleCenter);
            var msg = Ui.Label(card, "", 36, Theme.Red, TextAnchor.MiddleCenter);
            string first = null;
            Keypad(card, ParentPinGate.Length, true, v =>
            {
                if (first == null)
                {
                    if (!ParentPinGate.Valid(v)) { msg.text = Loc.T("pin.too_easy"); Audio.Play("gate_wrong"); return; }
                    first = v; msg.text = ""; info.text = Loc.T("pin.again"); Audio.Play("ui_tap"); return;
                }
                if (v != first) { first = null; info.text = Loc.T("pin.create_body"); msg.text = Loc.T("pin.mismatch"); Audio.Play("gate_wrong"); return; }
                app.Profile.ParentPin = ParentPinGate.Hash(v, app.Profile.InstallId); app.Save();
                Audio.Play("gate_ok"); app.Nav.Close(card); app.Nav.Toast(Loc.T("pin.saved"));
                Analytics.Track("pin_set"); onDone?.Invoke();
            });
        }
    }
}

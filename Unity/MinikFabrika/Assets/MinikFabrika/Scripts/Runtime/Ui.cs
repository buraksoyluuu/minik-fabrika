using System;
using System.Collections.Generic;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>Görsel kit paleti (Tools/art/README.md).</summary>
    public static class Theme
    {
        public static readonly Color Ink = Hex("1E2A4A");
        public static readonly Color InkSoft = Hex("3B4566");
        public static readonly Color Sky = Hex("BFE6FF");
        public static readonly Color SkyLight = Hex("E8F6FF");
        public static readonly Color Cream = Hex("F6EFE3");   // sakin zemin; eylemler (kırmızı/sarı düğmeler) yüksek kontrastlı kalır
        public static readonly Color Panel = Hex("FFFFFF");
        public static readonly Color Yellow = Hex("FFC531");
        public static readonly Color YellowDark = Hex("B98700");
        public static readonly Color Red = Hex("FF5A4E");
        public static readonly Color Blue = Hex("2F7BF6");
        public static readonly Color Green = Hex("3DBE6A");
        public static readonly Color Teal = Hex("12A594");
        public static readonly Color Slate = Hex("4D5880");
        public static readonly Color Wood = Hex("C98B4B");
        public static readonly Color Neutral = Hex("E8EDF6");
        public static readonly Color Dim = new Color(0.07f, 0.1f, 0.2f, 0.6f);
        public static readonly Color Primary = Yellow;
        public static readonly Color SoftYellow = Hex("FFE7A3");   // büyük alanlar (sonuç ekranı, sipariş kartı): göz yormayan sarı

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);
        public static Color Darker(Color c, float k = 0.72f) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    /// <summary>Resources/art altındaki PNG'ler; sprite çalışma anında kesilir (.meta ayarı gerekmez).</summary>
    public static class Art
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>pivotY: izometrik karolar için 0.25 (elmas merkezi), diğerleri 0.5.</summary>
        public static Sprite Get(string name, float border = 0, float pivotY = 0.5f)
        {
            var key = name + "|" + pivotY;
            if (Cache.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>("art/" + name);
            if (tex == null) { Debug.LogWarning("[Art] yok: " + name); Cache[key] = null; return null; }
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pivotY), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            Cache[key] = s;
            return s;
        }

        public static Sprite Round => Get("ui/round", 44);
        public static Sprite Pill => Get("ui/pill", 62);
        public static Sprite Ring => Get("ui/ring", 44);
        public static Sprite Glow => Get("ui/glow");
        public static Sprite Sparkle => Get("ui/sparkle");
        public static Sprite Shine => Get("ui/glow");
        public static Sprite Dot => Get("ui/dot");
        public static Sprite Icon(string n) => Get("ui/" + n);
        public static Sprite Vida(string pose) => Get("vida/vida_" + pose);
        public static Sprite Decor(string key) => Get("decor/" + key);
        public static Sprite Tile(string n) => Get(n, 0, 0.25f);

        /// <summary>Parça sprite'ı: ham ve teker renksiz, diğerleri şekil_renk.</summary>
        public static Sprite Part(string shape, string color)
        {
            if (shape == "ham" || shape == "teker") return Get("parts/" + shape);
            return Get($"parts/{shape}_{(string.IsNullOrEmpty(color) ? "none" : color)}");
        }
    }

    public static class Audio
    {
        public static bool Sfx = true, Haptics = true;
        private static bool _music = true;
        private static AudioSource _sfx, _musicSrc;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, float> LastPlayed = new Dictionary<string, float>();
        private static string _track;
        public const float MusicVolume = 0.32f;

        public static void Init(GameObject host)
        {
            _sfx = host.AddComponent<AudioSource>(); _sfx.playOnAwake = false;
            _musicSrc = host.AddComponent<AudioSource>(); _musicSrc.playOnAwake = false; _musicSrc.loop = true; _musicSrc.volume = MusicVolume;
        }

        private static AudioClip Clip(string n)
        {
            if (!Clips.TryGetValue(n, out var c)) Clips[n] = c = Resources.Load<AudioClip>("audio/" + n);
            return c;
        }

        /// <summary>Efekt (audio/README eşlemesi). Aynı efekt 60 ms içinde tekrar çalmaz.</summary>
        public static void Play(string name, float volume = 1f)
        {
            if (!Sfx || _sfx == null) return;
            float now = Time.unscaledTime;
            if (LastPlayed.TryGetValue(name, out var last) && now - last < 0.06f) return;
            LastPlayed[name] = now;
            var c = Clip("sfx_" + name);
            if (c != null) _sfx.PlayOneShot(c, volume);
        }

        public static void Click() => Play("ui_tap", 0.8f);

        /// <summary>Müzikli fabrika: pentatonik nota (0–7, Do majör). Parça ilerledikçe melodi yükselir.</summary>
        public static void Note(int i, float volume = 0.75f) => Play("note_" + ((i % 8) + 8) % 8, volume);

        public static void SetMusic(bool on)
        {
            _music = on;
            if (_musicSrc == null) return;
            if (on && _track != null) Track(_track); else _musicSrc.Stop();
        }

        /// <summary>music_fabrika_loop / music_planlama_loop / music_paydos; 0,6 sn çapraz geçiş.</summary>
        public static void Track(string name, bool loop = true)
        {
            _track = name;
            if (_musicSrc == null || !_music) return;
            var clip = Clip(name);
            if (clip == null || (_musicSrc.clip == clip && _musicSrc.isPlaying)) return;
            float from = _musicSrc.isPlaying ? _musicSrc.volume : 0;
            Fx.To(_musicSrc, 0.3f, Ease.Linear, k => _musicSrc.volume = from * (1 - k), () =>
            {
                _musicSrc.clip = clip; _musicSrc.loop = loop; _musicSrc.volume = 0; _musicSrc.Play();
                Fx.To(_musicSrc, 0.3f, Ease.Linear, k => _musicSrc.volume = MusicVolume * k, null, 0, "vol");
            }, 0, "vol");
        }

        private static bool _ducked;
        /// <summary>Sonuç ekranında müzik kısılır.</summary>
        public static void Duck(bool on)
        {
            _ducked = on;
            if (_musicSrc == null) return;
            float from = _musicSrc.volume, to = on ? MusicVolume * 0.35f : MusicVolume;
            Fx.To(_musicSrc, 0.25f, Ease.Linear, k => _musicSrc.volume = Mathf.Lerp(from, to, k), null, 0, "duck");
        }

        /// <summary>Vida konuşurken müzik geri çekilir (söz müziğin altında kalmasın), süre bitince geri gelir.</summary>
        public static void DuckForVoice(float seconds)
        {
            if (_musicSrc == null) return;
            float from = _musicSrc.volume, low = MusicVolume * 0.22f;
            Fx.To(_musicSrc, 0.15f, Ease.Linear, k => _musicSrc.volume = Mathf.Lerp(from, low, k), () =>
                Fx.To(_musicSrc, 0.5f, Ease.Linear, k => _musicSrc.volume = Mathf.Lerp(low, _ducked ? MusicVolume * 0.35f : MusicVolume, k), null, seconds, "duck"), 0, "duck");
        }
    }

    /// <summary>
    /// Metin tablosu (Resources/loc/{dil}.json). Dil: ebeveyn ayarı; yoksa cihaz dili (tr, en, es, de, ar), değilse İngilizce.
    /// Eksik anahtar İngilizceye düşer. Arapça metinler Ui.Label'da (RtlText) biçimlenir ve sağdan sola dizilir.
    /// </summary>
    public static class Loc
    {
        public static readonly string[] Langs = { "tr", "en", "es", "de", "ar" };
        public static readonly System.Collections.Generic.Dictionary<string, string> NativeName = new System.Collections.Generic.Dictionary<string, string>
        { ["tr"] = "Türkçe", ["en"] = "English", ["es"] = "Español", ["de"] = "Deutsch", ["ar"] = "العربية" };
        public static Strings S { get; private set; }
        private static Strings _en;
        public static string Lang => S?.Lang ?? "tr";
        public static bool Rtl => Lang == "ar";
        /// <summary>Metin → anahtar (stüdyo kaydı eşlemesi için).</summary>
        public static readonly System.Collections.Generic.Dictionary<string, string> KeyOf = new System.Collections.Generic.Dictionary<string, string>();

        public static string Detect()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Arabic: return "ar";
                default: return "en";
            }
        }

        public static void Load(string forced)
        {
            string lang = !string.IsNullOrEmpty(forced) && System.Array.IndexOf(Langs, forced) >= 0 ? forced : Detect();
            var ta = Resources.Load<TextAsset>("loc/" + lang);
            S = new Strings(lang, ta != null ? ta.text : "{}");
            if (_en == null) { var e = Resources.Load<TextAsset>("loc/en"); _en = new Strings("en", e != null ? e.text : "{}"); }
            KeyOf.Clear();
            Ui.ResetFonts();
        }

        public static string T(string key)
        {
            if (S == null) return key;
            var v = S.Has(key) || _en == null ? S[key] : _en[key];
            KeyOf[v] = key;
            return v;
        }
        public static string F(string key, params (string, object)[] a) => S == null ? key : S.Has(key) || _en == null ? S.F(key, a) : _en.F(key, a);
    }

    /// <summary>Koddan uGUI kurma yardımcıları. Tüm ekranlar bunlarla kurulur; sahne/prefab gerekmez.</summary>
    public static class Ui
    {
        private static Font _display, _body, _black;
        // Arapçada Latin fontlar harf taşımaz: tüm metin Baloo Bhaijaan 2 tabanlı MF-Arabic ile çizilir
        public static Font Display => _display != null ? _display : (_display = Resources.Load<Font>(Loc.Rtl ? "fonts/MF-ArabicBlack" : "fonts/MF-Display") ?? Body);
        public static Font Body => _body != null ? _body : (_body = Resources.Load<Font>(Loc.Rtl ? "fonts/MF-Arabic" : "fonts/MF-Body") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font Black => _black != null ? _black : (_black = Resources.Load<Font>(Loc.Rtl ? "fonts/MF-ArabicBlack" : "fonts/MF-BodyBlack") ?? Body);
        public static void ResetFonts() { _display = _body = _black = null; }

        /// <summary>Sağdan sola dillerde sol/sağ hizayı çevirir.</summary>
        public static TextAnchor Flip(TextAnchor a)
        {
            if (!Loc.Rtl) return a;
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
                case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
                case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
                default: return a;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Üst-sol çapa ile mutlak konum (390×844 tasarım noktaları × Scale).</summary>
        public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h, float pivotX = 0, float pivotY = 1)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(pivotX, pivotY);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Panel(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name).Stretch();
            rt.gameObject.AddComponent<Image>().color = color;
            return rt;
        }

        public static Image Box(Transform parent, string name, Color color, float w = -1, float h = -1, Sprite sprite = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite ?? Art.Round;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            if (w >= 0 || h >= 0) Size(rt.gameObject, w, h);
            return img;
        }

        public static Image Image(Transform parent, Sprite s, float w, float h, string name = "Image")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.enabled = s != null; img.preserveAspect = true; img.raycastTarget = false;
            rt.sizeDelta = new Vector2(w, h);
            Size(rt.gameObject, w, h);
            return img;
        }

        public static Image Icon(Transform parent, Sprite s, float size, Color? tint = null)
        {
            var img = Image(parent, s, size, size, "Icon");
            img.color = tint ?? Color.white;
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 44, Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft, bool display = false, float width = -1)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            t.text = text;
            t.font = display ? Display : Body;
            t.fontSize = size;
            t.color = color ?? Theme.Ink;
            t.alignment = Flip(align);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.raycastTarget = false;
            if (width > 0) Size(rt.gameObject, width, -1);
            if (Loc.Rtl) rt.gameObject.AddComponent<RtlText>();
            return t;
        }

        public static Button Button(Transform parent, string text, Action onClick, Color? bg = null, Color? fg = null,
            float w = -1, float h = 150, int size = 54, Sprite icon = null)
        {
            var color = bg ?? Theme.Yellow;
            var img = Box(parent, "Button", color, w, h);
            Depth(img, color);
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { Audio.Click(); onClick?.Invoke(); });
            img.gameObject.AddComponent<PressFx>();
            var row = HStack(img.transform, 18, 0, TextAnchor.MiddleCenter);
            row.Stretch(24, 0, 24, 0);
            if (icon != null) Icon(row, icon, h * 0.48f);
            if (!string.IsNullOrEmpty(text))
            {
                var t = Label(row, text, size, fg ?? Theme.Ink, TextAnchor.MiddleCenter, true);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            return btn;
        }

        /// <summary>Yalnız ikonlu kare buton (erişilebilirlik adı GameObject adına yazılır).</summary>
        public static Button IconButton(Transform parent, Sprite icon, string a11y, Action onClick, float size = 140, Color? bg = null)
        {
            var img = Box(parent, a11y, bg ?? Theme.Panel, size, size);
            Depth(img, img.color, 7);
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { Audio.Click(); onClick?.Invoke(); });
            img.gameObject.AddComponent<PressFx>();
            var ic = Icon(img.transform, icon, size * 0.6f);
            var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f); irt.anchoredPosition = Vector2.zero;
            if (Loc.Rtl && icon != null && icon == Art.Icon("back")) irt.localScale = new Vector3(-1, 1, 1);   // geri oku sağdan sola dilde sağı gösterir
            return btn;
        }

        public static Shadow Depth(Graphic g, Color baseColor, float dist = 10)
        {
            var sh = g.gameObject.AddComponent<Shadow>();
            sh.effectColor = baseColor == Theme.Panel ? new Color(0.12f, 0.16f, 0.29f, 0.16f) : Theme.Darker(baseColor, 0.72f);
            sh.effectDistance = new Vector2(0, -dist);
            return sh;
        }

        public static Outline InkLine(Graphic g, float w = 6)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = Theme.Ink; o.effectDistance = new Vector2(w, -w);
            return o;
        }

        public static Text Pill(Transform parent, Sprite icon, string text, float w = 250, float h = 112)
        {
            var pill = Box(parent, "Pill", Theme.Panel, w, h, Art.Pill);
            Depth(pill, Theme.Panel, 6);
            var row = HStack(pill.transform, 12, 0, TextAnchor.MiddleLeft);
            row.Stretch(14, 0, 28, 0);
            Icon(row, icon, h * 0.74f);
            var t = Label(row, text, (int)(h * 0.44f), Theme.Ink, TextAnchor.MiddleLeft, true);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        public static LayoutElement Size(GameObject go, float w, float h, float flexW = -1, float flexH = -1)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (w >= 0) { le.preferredWidth = w; le.minWidth = w; }
            if (h >= 0) { le.preferredHeight = h; le.minHeight = h; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static RectTransform VStack(Transform parent, float spacing = 24, int pad = 0, TextAnchor align = TextAnchor.UpperCenter)
        {
            var rt = Rect(parent, "VStack");
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad); v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform HStack(Transform parent, float spacing = 24, int pad = 0, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, "HStack");
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.padding = new RectOffset(pad, pad, pad, pad); h.childAlignment = align;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            h.reverseArrangement = Loc.Rtl;   // sağdan sola dillerde satırlar aynalanır (ikon sağda, değer solda)
            return rt;
        }

        public static RectTransform Card(Transform parent, float spacing = 24, int pad = 48, Color? bg = null)
        {
            var img = Box(parent, "Card", bg ?? Theme.Panel);
            Depth(img, Theme.Panel, 12);
            var rt = (RectTransform)img.transform;
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad); v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return rt;
        }

        public static Action<float> Bar(Transform parent, float h, Color fill, Color bg)
        {
            var back = Box(parent, "Bar", bg, -1, h, Art.Pill);
            var f = Box(back.transform, "Fill", fill, -1, -1, Art.Pill);
            var frt = (RectTransform)f.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0, 1); frt.offsetMin = frt.offsetMax = Vector2.zero;
            return k => { if (frt != null) frt.anchorMax = new Vector2(Mathf.Clamp01(k), 1); };
        }

        public static void Spacer(Transform parent, float h = -1, float flex = 1)
        {
            var rt = Rect(parent, "Spacer");
            Size(rt.gameObject, -1, h, -1, h < 0 ? flex : -1);
        }

        /// <summary>Yatay sırada esnek boşluk: sonraki öğeleri sıranın öbür ucuna iter. (Spacer yalnız dikeyde esner.)</summary>
        public static void HSpacer(Transform parent)
        {
            var rt = Rect(parent, "HSpacer");
            Size(rt.gameObject, -1, -1, 1, -1);
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Vida konuşma balonu.</summary>
        /// <summary>"Tekrar dinle" hoparlörü: okuyamayan çocuk balondaki cümleyi yeniden dinler.</summary>
        /// <summary>Düğmenin altına küçük beyaz haplı etiket: zemin ne olursa olsun okunur (1.6.1'de tentenin çizgilerinde kayboluyordu).</summary>
        public static Text Caption(Transform button, string text, float w, float h, int font, float dy = 0)
        {
            var bg = Box(button, "Cap", Theme.A(Color.white, 0.95f), 0, 0, Art.Pill); bg.raycastTarget = false;
            var rt = (RectTransform)bg.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0); rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(0, dy);
            var t = Label(bg.transform, text, font, Theme.Ink, TextAnchor.MiddleCenter, true); t.raycastTarget = false;
            ((RectTransform)t.transform).Stretch(h * 0.3f, 0, h * 0.3f, 0);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(8, (int)(font * 0.6f)); t.resizeTextMaxSize = font;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static Image Listen(Transform row, float size, Action onTap = null)
        {
            var ic = Icon(row, Art.Icon("voice"), size); ic.raycastTarget = true; ic.name = "Listen";
            ic.gameObject.AddComponent<Button>().onClick.AddListener(() => { Fx.Pop(ic.transform, 1.3f, 0.25f); if (onTap != null) onTap(); else Speech.Repeat(); });
            return ic;
        }

        public static Text Bubble(Transform parent, string text, float w)
        {
            var b = Box(parent, "Bubble", Theme.Panel, w, -1);
            InkLine(b, 5);
            var rt = (RectTransform)b.transform;
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(40, 40, 30, 30); v.childControlHeight = true; v.childControlWidth = true;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return Label(rt, text, 46, Theme.Ink, TextAnchor.MiddleLeft, true);
        }
    }

    public static class Fmt
    {
        public static string N(int n) => n.ToString("N0", Loc.Lang == "tr" ? new System.Globalization.CultureInfo("tr-TR") : Loc.Lang == "de" || Loc.Lang == "es" ? new System.Globalization.CultureInfo(Loc.Lang) : System.Globalization.CultureInfo.InvariantCulture);
    }
}

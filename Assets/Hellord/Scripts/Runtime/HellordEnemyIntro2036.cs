using System.Collections.Generic;
using UnityEngine;

// t2036 (VH Dec 5 2026): how new demon types arrive (Docs/Decisions_for_VH.md "t2036"). Four parts, each its own switch:
//  1. introOneAtATime2036: one not-yet-met type at a time. Its first room has only 1-2 of it (plus known basic demons),
//     then its share ramps up over introRampRooms2036 fight rooms; the next type unlocks after introGapRooms2036 rooms.
//     Replaces the floor-1 bulk unlocks (floor0OtherTypesRooms49d / floor0MeleeOnlyRooms49d / floor0VariantRooms49f).
//  2. themeAdds2036: a new hell keeps the learned demons (most spawns) and adds at most themeNewPerFloor2036 of its own
//     types through rule 1; Mortar's 70% swap is cut to mortarEnemyChance53 x mortarShare2036.
//  3. nameBanner2036: first sight of a type in a run shows its name for ~2 s under the goal box (+ a short spawn pause).
//  4. introThinRoom2036: the room introducing a new type uses introDensityMul2036 x density and alive cap.
// Kind names are the t1967 wave names (imp ghoul brute splitter hook gossip elite gunner snowball ember flamewraith
// icesniper frostbrute sack archer caster wheel frostimp bomber) plus riceghost bloater grindermonk.
namespace Hellord
{
    public partial class HellordGame
    {
        static HellordTuning T36 => HellordTuning.I;
        bool Intro2036 => V49 && floorMode && T36.introOneAtATime2036;
        static readonly string[] KitNames2036 = { "", "gunner", "snowball", "ember", "flamewraith", "icesniper", "frostbrute", "sack", "archer" };

        readonly Dictionary<string, int> _met2036 = new Dictionary<string, int>(); // kind -> run fight count when it was introduced
        readonly HashSet<string> _named2036 = new HashSet<string>();              // kinds whose name banner has shown this run
        readonly List<string> _bannerQ2036 = new List<string>();
        int _fights2036, _introRoom2036 = -1, _introFloor2036 = -1, _introLeft2036, _floor2036 = -1, _themeIntros2036;
        string _intro2036; float _introNextT2036, _spawnPause2036, _bannerT2036; int[] _seenGen2036;

        void Reset2036()
        {
            _met2036.Clear(); _named2036.Clear(); _bannerQ2036.Clear(); _bannerT2036 = 0;
            _fights2036 = 0; _introRoom2036 = -1; _introFloor2036 = -1; _introLeft2036 = 0; _floor2036 = -1; _themeIntros2036 = 0;
            _intro2036 = null; _spawnPause2036 = 0; if (_seenGen2036 != null) System.Array.Clear(_seenGen2036, 0, _seenGen2036.Length);
            foreach (var s in Split2036(T36.introStarter2036)) _met2036[s] = -999;
        }
        static string[] Split2036(string s) { if (string.IsNullOrEmpty(s)) return new string[0]; var a = s.Split(','); for (int i = 0; i < a.Length; i++) a[i] = a[i].Trim().ToLowerInvariant(); return a; }
        int ThemeList2036 => Mortar52 ? 3 : Mathf.Clamp(Theme, 0, 2);
        string[] ThemeKinds2036(int i) { var a = T36.themeIntro2036; return a == null || i < 0 || i >= a.Length ? new string[0] : Split2036(a[i]); }
        bool IsThemeKind2036(string n) { var a = T36.themeIntro2036; if (a == null) return false; for (int i = 0; i < a.Length; i++) if (System.Array.IndexOf(Split2036(a[i]), n) >= 0) return true; return false; }
        static bool IsKit2036(string n) => System.Array.IndexOf(KitNames2036, n) > 0 && n != "frostbrute";
        static bool IsBasic2036(string n) => n == "imp" || n == "ghoul" || n == "brute";
        static bool Gated2036(string n) => !string.IsNullOrEmpty(n) && n != "elite";
        bool RoomIsIntro2036 => Intro2036 && _introRoom2036 == curRoom && _introFloor2036 == FloorIdx && Cur != null && Cur.active;
        /// <summary>t2036 part 4: density / alive-cap multiplier for the current room.</summary>
        float IntroRoomMul2036 => RoomIsIntro2036 && T36.introThinRoom2036 ? Mathf.Clamp(T36.introDensityMul2036, 0.1f, 1f) : 1f;

        /// <summary>0..1 share of a met kind (0 in its intro room, then ramps to 1 over introRampRooms2036 rooms).</summary>
        float Share2036(string n)
        {
            if (!_met2036.TryGetValue(n, out int at)) return 0f;
            int rooms = _fights2036 - at; return Mathf.Clamp01(rooms / (float)Mathf.Max(1, T36.introRampRooms2036));
        }
        /// <summary>Known = introduced (and not in its own intro room, where only the forced 1-2 may appear).</summary>
        bool Known2036(string n) { if (!Intro2036 || !Gated2036(n)) return true; if (!_met2036.ContainsKey(n)) return false; return !(RoomIsIntro2036 && n == _intro2036); }
        /// <summary>A normal spawn roll may produce this kind (met + intro-room rule + ramp roll).</summary>
        bool Allow2036(string n)
        {
            if (!Intro2036 || !Gated2036(n)) return true;
            if (!_met2036.ContainsKey(n)) return false;
            if (RoomIsIntro2036 && (n == _intro2036 || (T36.introBasicsOnly2036 && !IsBasic2036(n)))) return false;
            float sh = Share2036(n); return sh >= 1f || Random.value < sh;
        }
        static string TypeName2036(EType t) => t == EType.Imp ? "imp" : t == EType.Ghoul ? "ghoul" : t == EType.Brute ? "brute" : t == EType.Splitter ? "splitter" : t == EType.HookThrower ? "hook" : t == EType.GossipImp ? "gossip" : t == EType.Elite ? "elite" : null;
        /// <summary>Base demon gate for the floor roll / hives / old elite guards: an unmet type becomes a known one.</summary>
        EType GateType2036(EType t, bool ramp)
        {
            if (!Intro2036) return t; string n = TypeName2036(t); if (n == null) return t;
            if (ramp ? Allow2036(n) : Known2036(n)) return t;
            if (t == EType.Brute && (ramp ? Allow2036("ghoul") : Known2036("ghoul"))) return EType.Ghoul;
            return EType.Imp;
        }
        /// <summary>Ranged-kit gate: unmet kit -> a random met kit (learned shooters stay in the pool), or 0 = none.</summary>
        int GateKit2036(int k)
        {
            if (!Intro2036 || k <= 0 || k >= KitNames2036.Length) return k;
            if (Allow2036(KitNames2036[k])) return k;
            if (RoomIsIntro2036 && T36.introBasicsOnly2036) return 0;
            var c = new List<int>(); for (int i = 1; i < KitNames2036.Length; i++) if (i != 6 && _met2036.ContainsKey(KitNames2036[i]) && Known2036(KitNames2036[i])) c.Add(i);
            if (c.Count == 0) return 0; int kk = c[Random.Range(0, c.Count)]; return Allow2036(KitNames2036[kk]) ? kk : 0;
        }
        /// <summary>Authored Elite / Curse wave entry: unmet names are swapped for a known demon (no bulk introductions).</summary>
        string WaveSub2036(string w)
        {
            if (!Intro2036 || !Gated2036(w) || Known2036(w)) return w;
            if (IsKit2036(w)) { var c = new List<string>(); for (int i = 1; i < KitNames2036.Length; i++) if (i != 6 && Known2036(KitNames2036[i]) && _met2036.ContainsKey(KitNames2036[i])) c.Add(KitNames2036[i]); if (c.Count > 0) return c[Random.Range(0, c.Count)]; return "imp"; }
            string b = w == "bloater" ? "ghoul" : w == "wheel" || w == "frostbrute" || w == "grindermonk" ? "brute" : w == "brute" ? "ghoul" : "imp";
            if (b == "brute" && !Known2036("brute")) b = "ghoul";
            if (b == "ghoul" && !Known2036("ghoul")) b = "imp";
            return b;
        }
        /// <summary>Theme variant gate (frostimp / bomber / caster / wheel / frostbrute / mortar). Part 2 also thins the Mortar swap.</summary>
        bool AllowVariant2036(string n)
        {
            if (n == "riceghost" || n == "bloater" || n == "grindermonk") { if (T36.themeAdds2036 && Random.value >= Mathf.Clamp01(T36.mortarShare2036)) return false; }
            return Allow2036(n);
        }

        /// <summary>Kind of a live demon (null = not tracked: boss, hive, splitter child).</summary>
        static string KindOf2036(Enemy e)
        {
            if (e == null || e.boss || e.nest) return null;
            if (e.m53 == 1) return "bloater"; if (e.m53 == 2) return "riceghost"; if (e.m53 == 3) return "grindermonk";
            switch (e.type) { case EType.Elite: return "elite"; case EType.Splitter: return "splitter"; case EType.SplitChild: return null; case EType.HookThrower: return "hook"; case EType.GossipImp: return "gossip"; }
            if (e.k49 >= 1 && e.k49 < KitNames2036.Length) return KitNames2036[e.k49];
            if (e.variant == 3) return "caster"; if (e.variant == 4) return "wheel";
            if (e.variant == 1 && e.type == EType.Imp) return "frostimp";
            if (e.variant == 2 && (e.type == EType.Imp || e.type == EType.Ghoul)) return "bomber";
            return TypeName2036(e.type);
        }
        bool Eligible2036(string n)
        {
            if (n == "frostbrute") return Complex49; // its pattern needs floor 2+
            if (n == "bloater") return MortarArt49e.Frames(MortarKind49e.Bloater) != null;
            if (n == "riceghost") return MortarArt49e.Frames(MortarKind49e.RiceGhost) != null;
            if (n == "grindermonk") return MortarArt49e.Frames(MortarKind49e.GrinderMonk) != null;
            return true;
        }
        string NextIntro2036()
        {
            foreach (var n in Split2036(T36.introCore2036)) if (n.Length > 0 && !_met2036.ContainsKey(n) && Eligible2036(n)) return n;
            if (!T36.themeAdds2036 || _themeIntros2036 < T36.themeNewPerFloor2036)
                foreach (var n in ThemeKinds2036(ThemeList2036)) if (n.Length > 0 && !_met2036.ContainsKey(n) && Eligible2036(n)) return n;
            foreach (var n in Split2036(T36.introLater2036)) if (n.Length > 0 && !_met2036.ContainsKey(n) && Eligible2036(n)) return n;
            return null;
        }

        /// <summary>StartGoal hook: maybe make this fight room the intro room for the next new type.</summary>
        void RoomStart2036(FloorRoom r)
        {
            if (!Intro2036) return;
            if (_floor2036 != FloorIdx) { _floor2036 = FloorIdx; _themeIntros2036 = 0; }
            if (!(r.type == RoomType.Survive || r.type == RoomType.Hunt || r.type == RoomType.Treasure || r.type == RoomType.Nests)) return;
            if (_fights2036 < T36.introFirstRoom2036) return; // the first fight room(s): starter demons only
            if (_intro2036 != null && _met2036.TryGetValue(_intro2036, out int at) && _fights2036 - at < Mathf.Max(1, T36.introGapRooms2036)) return;
            string n = NextIntro2036(); if (n == null) return;
            _met2036[n] = _fights2036; _intro2036 = n; _introRoom2036 = curRoom; _introFloor2036 = FloorIdx;
            int lo = Mathf.Max(1, T36.introMin2036), hi = Mathf.Max(lo, T36.introMax2036); _introLeft2036 = Random.Range(lo, hi + 1); _introNextT2036 = Mathf.Max(0f, T36.introFirstS2036);
            if (IsThemeKind2036(n)) _themeIntros2036++;
            Debug.Log("[t2036] intro room: " + n + " x" + _introLeft2036 + " (floor " + (FloorIdx + 1) + ", fight " + (_fights2036 + 1) + ")");
        }
        /// <summary>ClearRoom hook: count cleared fight rooms for the whole run.</summary>
        void RoomCleared2036(FloorRoom r) { if (r.IsFight && r.type != RoomType.Boss) _fights2036++; }
        /// <summary>FloorSpawn hook (a spawn slot is free): true = the slot went to the newcomer (queued behind the spawn mark).</summary>
        bool IntroForce2036()
        {
            if (!RoomIsIntro2036 || _introLeft2036 <= 0 || _roomT < _introNextT2036) return false;
            _introLeft2036--; _introNextT2036 = _roomT + Mathf.Max(0.5f, T36.introSecondS2036);
            var T = T67; Vector2 p = _heroPos;
            for (int tries = 0; tries < 8; tries++) { p = _heroPos + Rot49(Vector2.right, Random.value * 360f) * Random.Range(T.waveMinHeroU1967, T.waveMaxHeroU1967); ClampToRoom(ref p, 10); if ((p - _heroPos).magnitude >= T.waveMinHeroU1967 * 0.8f) break; }
            if (Redo1967) _pend1967.Add(new Pend1967 { t = 0, p = p, what = "!" + _intro2036, room = curRoom }); // spawn mark first, then it appears
            else SpawnByName1967("!" + _intro2036, p);
            return true;
        }
        bool SpawnPaused2036 => runTime < _spawnPause2036;
        void ApplyMortarKind2036(Enemy e, int k)
        {
            var T = HellordTuning.I; var f = MortarArt49e.Frames((MortarKind49e)k); if (f == null) return;
            e.m53 = (byte)(k + 1);
            if (k == 1) { e.speed *= T.riceGhostSpeed53; e.maxHp *= T.riceGhostHp53; }
            else if (k == 0) { e.variant = 2; e.fuseT = -1; e.maxHp *= T.bloaterHp53; e.speed *= T.bloaterSpeed53; }
            else { e.maxHp *= T.grinderHp53; e.speed *= T.grinderSpeed53; e.dmg *= T.grinderDmg53; }
            e.hp = e.maxHp; if (MortarArt49e.Berserk46((MortarKind49e)k)) e.frames = f; /* HM-46 Berserk Batch 2/3 */ e.sr.sprite = f[MortarArt49e.Index((MortarKind49e)k, MortarAnim49e.Idle, 0, 0)];
        }

        /// <summary>Per frame while a room is active: first sight of each kind -> name banner (+ short spawn pause).</summary>
        void Update2036()
        {
            if (!floorMode || !V49) return;
            if (_seenGen2036 == null || _seenGen2036.Length != maxEnemies) _seenGen2036 = new int[maxEnemies];
            for (int i = 0; i < maxEnemies; i++)
            {
                var e = _en[i]; if (!e.alive || e.boss || _seenGen2036[i] == e.gen1967) continue;
                _seenGen2036[i] = e.gen1967; string n = KindOf2036(e); if (n == null) continue;
                if (Intro2036 && !_met2036.ContainsKey(n)) _met2036[n] = _fights2036; // arrived by an ungated path (boss adds): it ramps from now
                if (_named2036.Add(n) && T36.nameBanner2036)
                {
                    string nm = DemonName2036(n); if (nm == null) { Debug.LogWarning("[t2036] no display name for demon kind '" + n + "'"); continue; }
                    _bannerQ2036.Add(nm); if (Intro2036 && T36.introSpawnPauseS2036 > 0) _spawnPause2036 = runTime + T36.introSpawnPauseS2036;
                }
            }
        }
        static string DemonName2036(string kind)
        {
            var a = T36.demonNames2036; if (a == null) return null;
            foreach (var s in a) { if (string.IsNullOrEmpty(s)) continue; int i = s.IndexOf('='); if (i > 0 && s.Substring(0, i).Trim().ToLowerInvariant() == kind) return s.Substring(i + 1).Trim().ToUpperInvariant(); }
            return null;
        }

        /// <summary>t2036 part 3: small "NEW DEMON / NAME" plate, top-centre under the goal box, on the shared UI scale.</summary>
        void DrawNameBanner2036()
        {
            if (_bannerQ2036.Count == 0 || !floorMode || (mode != Mode.Play && mode != Mode.Transition)) return;
            float hold = Mathf.Max(0.5f, T36.nameBannerS2036), fin = 0.2f, fout = 0.3f;
            if (Event.current.type == EventType.Repaint && mode == Mode.Play) _bannerT2036 += Time.deltaTime;
            if (_bannerT2036 >= hold) { _bannerQ2036.RemoveAt(0); _bannerT2036 = 0; if (_bannerQ2036.Count == 0) return; }
            string nm = Sanitize(_bannerQ2036[0]); const string lab = "NEW DEMON";
            float a = Mathf.Clamp01(Mathf.Min(_bannerT2036 / fin, (hold - _bannerT2036) / fout)); if (a <= 0.001f) return;
            var m = GUI.matrix; var col = GUI.color; float pa = _guiA;
            UiAnchor(UiC, 0); // top-centre, same anchored canvas as the goal box (scales with HellordUiScale)
            const int sc = 2, pad = 6, gap = 3;
            float lw = TextW(lab), nw = nm.Length * 6 * sc - sc, w = Mathf.Max(lw, nw) + pad * 2;
            float h = pad + 7 + 1 + gap + 7 * sc + sc + pad; // label + its 1 px shadow, gap, name + its shadow; even padding all round
            float gs = HellordTuning.I.hudCornerV45 ? Mathf.Clamp(Mathf.Round(HellordTuning.I.hudGoalScale), 1, 3) : 1;
            float y = BossAlive ? MsgStackTop() : Mathf.Round(4 + 13 * gs + 6), x = Mathf.Round(320 - w / 2);
            var rc = new Rect(x, y, w, h); MsgRect(rc, "newdemon2036");
            GUI.color = new Color(HInk.r, HInk.g, HInk.b, 0.8f * a); GUI.DrawTexture(rc, Texture2D.whiteTexture);
            GUI.color = new Color(0xe4 / 255f, 0x3b / 255f, 0x44 / 255f, a); GUI.DrawTexture(new Rect(x, y, w, 1), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(x, y + h - 1, w, 1), Texture2D.whiteTexture);
            _guiA = a;
            Text(lab, Mathf.Round(320 - lw / 2), y + pad, new Color32(0xc0, 0xcb, 0xdc, 255));
            Text(nm, Mathf.Round(320 - nw / 2), y + pad + 8 + gap, Color.white, true, sc);
            _guiA = pa; GUI.color = col; GUI.matrix = m;
        }
    }
}

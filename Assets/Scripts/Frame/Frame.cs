using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

/// Everything around the game: title, pause, settings, and when to save. It alone owns the cursor:
/// other code reads Cursor.lockState == Locked as "the player's hands are on the controls", and does nothing while Time.timeScale is 0.
[DefaultExecutionOrder(-100)]
public class Frame : MonoBehaviour
{
    public GameObject player;
    public UIDocument sheet;
    public Trees trees;
    public Terrain ground;

    enum Phase { Between, Title, Play, Pause }

    [Serializable] struct Stand { public Vector3 at, camp; public float yaw, pitch, campYaw; }

    static Frame self;
    static bool anew; // the scene was loaded again for a new journey

    Phase phase;
    Page page;
    VisualElement words, black;
    Walker walker;
    Falls falls;
    Angler angler;
    Camper camper;
    CharacterController body;
    PhotoCamera photos;
    Camera cam;
    Transform eye;
    Vector3 eyeRest;
    List<MonoBehaviour> asleep = new();
    Volume soft;
    Pose safe; // where the player last stood on firm ground
    float hush, age, sized, unsaved; // unsaved: seconds played since the journey last wrote itself down
    Vector2Int size;
    int fades;
    bool silent, scripted, padded; // padded: the pad was in the hands in the last frame

    /// Unity's own fault (6000.6): UIDocument's static constructor writes to a table of names without a lock. Left to the loading thread, it met the style sheets
    /// filling that table on the main thread, and about one start in thirty on a busy Mac had no title and no menus (2026-12-23). Run here, before the scene loads.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Prepare() => System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(UIDocument).TypeHandle);

    void Awake()
    {
        self = this;
        walker = player.GetComponent<Walker>();
        falls = player.GetComponent<Falls>();
        angler = player.GetComponent<Angler>();
        camper = player.GetComponent<Camper>();
        body = player.GetComponent<CharacterController>();
        photos = player.GetComponent<PhotoCamera>();
        cam = player.GetComponentInChildren<Camera>();
        eye = cam.transform;
        eyeRest = eye.localPosition;
        safe = new Pose(player.transform.position, player.transform.rotation);
        size = new Vector2Int(cam.pixelWidth, cam.pixelHeight);

        soft = new GameObject("Softness").AddComponent<Volume>();
        soft.priority = 20;
        soft.weight = 0;
        var blur = soft.profile.Add<DepthOfField>();
        blur.focusMode.Override(DepthOfFieldMode.Manual);
        blur.nearFocusStart.Override(0);
        blur.nearFocusEnd.Override(0);
        blur.farFocusStart.Override(0);
        blur.farFocusEnd.Override(5);
        var colour = soft.profile.Add<ColorAdjustments>();
        colour.saturation.Override(-22);

        // Measuring runs play at once, with the settings as shipped, and leave no trace.
        scripted = Environment.GetCommandLineArgs().Any(a => a is "-bench" or "-soundcheck" or "-raincheck" or "-mirrorcheck" or "-streamcheck" or "-tarncheck");
        if (!scripted) Settings.Load();
        Settings.Apply();
        if (scripted) { phase = Phase.Play; return; }
        Rest(true);
        Show();
        black.style.opacity = 1;
    }

    IEnumerator Start()
    {
        yield return null; // until every part has started
        if (camper) camper.Sat += down => { if (down) RestHere(); };
        if (scripted) yield break;
        Save.Part("player", Give, Take, s => { (s.at, s.camp) = (Land.At(s.at, ground), Land.At(s.camp, ground)); return s; });
        Hint.Register();
        if (anew)
        {
            anew = false;
            Rest(false);
            yield return null;
            Save.Restart();
            yield return Arrive();
            yield break;
        }
        eye.SetPositionAndRotation(TitleView(0, out var turn), turn);
        trees.Spawn();
        phase = Phase.Title;
        Title();
        yield return Fade(0, 2.5f);
    }

    void OnDestroy() => Time.timeScale = 1;

    void OnApplicationQuit()
    {
        if (scripted) return;
        Save.Write();
        Settings.Remember();
    }

    // --- what it keeps

    Stand Give()
    {
        bool dying = falls.Darkness > 0;
        var at = dying ? new Pose(falls.Camp, Quaternion.Euler(0, falls.CampYaw, 0)) : safe;
        return new Stand { at = at.position, yaw = phase == Phase.Title || dying ? at.rotation.eulerAngles.y : player.transform.eulerAngles.y, pitch = dying ? 0 : walker.Pitch, camp = falls.Camp, campYaw = falls.CampYaw };
    }

    void Take(Stand s)
    {
        if (!float.IsFinite(s.yaw + s.pitch + s.campYaw)) s.yaw = s.pitch = s.campYaw = 0;
        Vector3 Firm(Vector3 p)
        {
            if (!float.IsFinite(p.x + p.y + p.z)) return safe.position;
            float edge = Landscape.Size / 2 - 30;
            p = new Vector3(Mathf.Clamp(p.x, -edge, edge), p.y, Mathf.Clamp(p.z, -edge, edge));
            p.y = Mathf.Max(p.y, ground.SampleHeight(p) + ground.transform.position.y); // the land may have changed since
            // Nothing underfoot any more: one would fall to death at every waking, for ever when it is the camp.
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.5f + ClimbSim.StumbleDrop, ~0, QueryTriggerInteraction.Ignore)) p.y = ground.SampleHeight(p) + ground.transform.position.y;
            if (p.y < WaterLevel.Still(p) - 1.5f) return safe.position; // the bed of the lake, deeper than one can wade
            return Walker.Free(p); // or a boulder lies there now
        }
        body.enabled = false; // it would undo the move, and stand in the way of Free
        falls.Camp = Firm(s.camp);
        falls.CampYaw = s.campYaw;
        safe = new Pose(Firm(s.at), Quaternion.Euler(0, s.yaw, 0));
        player.transform.SetPositionAndRotation(safe.position + Vector3.up * 0.05f, safe.rotation);
        body.enabled = true;
        walker.Pitch = s.pitch;
        eye.SetLocalPositionAndRotation(eyeRest, Quaternion.Euler(walker.Pitch, 0, 0));
    }

    /// Any rest at a camp, also in measuring runs.
    public static event Action Rested;

    /// Resting at a camp: the player wakes here from now on, and the journey is saved. Sitting down does it; sleeping should call it too.
    public static void RestHere()
    {
        Rested?.Invoke();
        if (!self || self.phase != Phase.Play || self.scripted) return;
        self.falls.Camp = self.safe.position;
        self.falls.CampYaw = self.player.transform.eulerAngles.y;
        Hint.Say(Save.Write() ? "여기까지 적어 두었습니다" : "적어 두지 못했습니다. 저장 공간을 확인해 주세요");
    }

    /// Nothing under way that a waking would undo or lose, and the feet, or the seat, where one would wake.
    bool Quiet => walker.enabled && !walker.HandsFull && !walker.Gazing && !falls.Busy && !sheet.gameObject.activeSelf
        && (!angler || !angler.Fighting && !angler.Engaged && !angler.Keeping)
        && (!camper || camper.HandsFree)
        && (walker.Seated ? Rower.Under || camper && camper.Seated : body.isGrounded);

    // --- every frame

    void Update()
    {
        Settings.Pace();
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        Measure(dt);
        Quieten(dt);
        bool lost = padded && Controls.Pad == null;
        padded = Controls.PadLast;
        if (phase == Phase.Title)
        {
            age += dt;
            eye.SetPositionAndRotation(TitleView(age, out var turn), turn);
        }
        if (phase == Phase.Play)
        {
            if (walker.enabled && !walker.Seated && body.isGrounded) safe = new Pose(player.transform.position, player.transform.rotation);
            // Every five minutes, or as soon after as it is quiet, without a word.
            if (!scripted && (unsaved += Time.deltaTime) > 300 && Quiet) { unsaved = 0; Save.WriteAside(); }
            // Only once everything that closed the menu is let go, so that the same press does not also cast a line.
            bool held = Controls.LeftHeld || Controls.RightHeld || Controls.Held(Key.Enter) || Controls.Held(Key.Space) || Controls.Held(Key.Escape);
            if (Cursor.lockState != CursorLockMode.Locked && !held) Cursor.lockState = CursorLockMode.Locked;
            // The pad has gone, flat or unplugged: the game waits, or a fish on the line would be lost while it is looked for.
            if (lost && falls.Darkness == 0) { if (photos && photos.Busy) photos.PutAway(); Pause(); return; }
            if (!Controls.Pressed(Key.Escape) || falls.Darkness > 0) return;
            if (photos && photos.Busy) photos.PutAway();
            else Pause();
            return; // the same press would close the page again
        }
        else if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        page?.Tick();
    }

    void Measure(float dt)
    {
        var now = new Vector2Int(cam.pixelWidth, cam.pixelHeight);
        if (now != size) { size = now; sized = 0.3f; }
        else if (sized > 0 && (sized -= dt) <= 0) Settings.Fit(now.x, now.y);
    }

    void Quieten(float dt)
    {
        float target = silent ? 1 : 0;
        soft.weight = Mathf.MoveTowards(soft.weight, phase == Phase.Pause && !clear ? 1 : 0, dt / 0.35f);
        if (hush == target) return;
        hush = Mathf.MoveTowards(hush, target, dt / 0.35f);
        AudioListener.volume = Settings.Now.master * (1 - hush);
        AudioListener.pause = hush == 1;
    }

    /// Behind the camp, drifting sideways so slowly that only the near things tell.
    Vector3 TitleView(float t, out Quaternion turn)
    {
        var start = falls.Camp;
        var p = start + new Vector3(9.5f, 0, 6.2f + 1.6f * Mathf.Sin(t * Mathf.PI * 2 / 90));
        p.y = ground.SampleHeight(p) + ground.transform.position.y + 1.9f;
        turn = Quaternion.LookRotation(start + new Vector3(-14, 1.5f, -8 + Mathf.Sin(t * Mathf.PI * 2 / 140)) - p);
        return p;
    }

    /// Everything on the player that moves it or listens to keys sleeps during the title. Falls stays awake: it knows the camp.
    void Rest(bool rest)
    {
        if (rest) asleep = player.GetComponents<MonoBehaviour>().Where(b => b.enabled && b != falls).ToList();
        foreach (var b in asleep) b.enabled = !rest;
    }

    // --- coming and going

    void Enter(Func<bool> load) => StartCoroutine(Go(load));

    IEnumerator Go(Func<bool> load)
    {
        phase = Phase.Between;
        Close();
        yield return Fade(1, 0.9f);
        if (!load())
        {
            phase = Phase.Title;
            Title("적어 둔 것을 읽지 못했습니다. 원본은 따로 남겨 두었습니다");
            yield return Fade(0, 0.9f);
            yield break;
        }
        eye.SetLocalPositionAndRotation(eyeRest, Quaternion.Euler(walker.Pitch, 0, 0));
        Rest(false);
        yield return Arrive();
    }

    IEnumerator Arrive()
    {
        trees.Spawn();
        StartCoroutine(FirstSight());
        yield return new WaitForSecondsRealtime(0.5f);
        phase = Phase.Play;
        if (Save.Harmed) Hint.Explain("적어 둔 것 가운데 읽지 못한 것이 있어, 읽히는 데서부터 이어 갑니다. 원본은 따로 남겨 두었습니다");
        yield return Fade(0, 2.2f);
        if (page == null) Hide(); // it may have been paused meanwhile
    }

    /// A new journey opens on the lake alone, with nothing in the hands and no words. Both come with the first steps; the words only when there are none.
    IEnumerator FirstSight()
    {
        if (!Hint.First("sight")) yield break;
        var from = player.transform.position;
        bool Stands() => (player.transform.position - from).sqrMagnitude < 1.5f * 1.5f;
        walker.HandsFull = walker.Gazing = true;
        for (float t = 0; t < 6 && Stands(); t += Time.deltaTime) yield return null;
        walker.HandsFull = walker.Gazing = false;
        if (Stands()) Hint.Once("walk", "W A S D로 걷고 마우스로 둘러봅니다. Esc에 조작 안내가 있습니다");
    }

    void Pause()
    {
        phase = Phase.Pause;
        silent = true;
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Show();
        fades++;
        black.style.opacity = 0;
        PauseWords();
    }

    /// Another feature's sheet over the world, which stands still but is not blurred: `make` fills it, and is called again by whoever wants it drawn anew. False when nothing can be opened now.
    public static bool Lay(Func<VisualElement, Page> make)
    {
        if (!self || self.phase is not (Phase.Play or Phase.Pause)) return false;
        if (self.phase == Phase.Play)
        {
            self.phase = Phase.Pause;
            self.clear = true;
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            self.Show();
            self.fades++;
            self.black.style.opacity = 0;
        }
        self.page = make(self.words);
        return true;
    }

    /// The sheet is put away and the world goes on.
    public static void Lift() { if (Laid) self.Resume(); }
    public static bool Laid => self && self.clear;

    bool clear; // what lies there is another feature's, to be read with the world in sight

    void Resume()
    {
        clear = false;
        phase = Phase.Play;
        silent = false;
        Time.timeScale = 1;
        Close();
        Hide();
    }

    IEnumerator Anew()
    {
        phase = Phase.Between;
        Close();
        yield return Fade(1, 0.9f);
        Save.Write();
        Save.Close();
        anew = true;
        silent = false;
        AudioListener.pause = false;
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// A newer fade takes over from one still running.
    IEnumerator Fade(float to, float seconds)
    {
        int mine = ++fades;
        float from = black.style.opacity.value;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
        {
            black.style.opacity = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
            yield return null;
            if (mine != fades) yield break;
        }
        black.style.opacity = to;
    }

    // --- pages

    /// The panel exists only while something is on it.
    void Show()
    {
        if (sheet.gameObject.activeSelf) return;
        sheet.gameObject.SetActive(true);
        sheet.rootVisualElement.StretchToParentSize();
        words = Page.Add(sheet.rootVisualElement, "all");
        black = Page.Add(sheet.rootVisualElement, "all black");
    }

    void Hide() => sheet.gameObject.SetActive(false);

    void Close() { page = null; words.Clear(); }

    void Title(string note = null)
    {
        bool readable = Save.Exists && note == null;
        page = new Page(words, "WildCamping", new()
        {
            new() { name = "이어하기", off = !readable, choose = () => Enter(Save.Continue) },
            new() { name = "새로 시작", choose = () => { if (Save.Exists) Ask(() => Enter(Begin), () => Title(note)); else Enter(Begin); } },
            new() { name = "설정", choose = () => Adjust(() => Title(note)) },
            new() { name = "만든 것들", choose = () => Credits(() => Title(note)) },
        }, null, "title", note);
    }

    static bool Begin() { Save.Restart(); return true; }

    void PauseWords(string note = null)
    {
        silent = true;
        page = new Page(words, "쉬어 가기", new()
        {
            new() { name = "이어하기", choose = Resume },
            new() { name = "새로 시작", choose = () => Ask(() => StartCoroutine(Anew()), () => PauseWords(note)) },
            new() { name = "설정", choose = () => Adjust(() => PauseWords(note)) },
            new() { name = "조작 안내", choose = () => Keys(() => PauseWords(note)) }, // where the first words say it is
            new() { name = "나가기", choose = () => { if (note != null || Save.Write()) Application.Quit(); else PauseWords("적어 두지 못했습니다. 한 번 더 고르면 그대로 나갑니다"); } },
        }, Resume, "title", note);
    }

    void Ask(Action yes, Action no) => page = new Page(words, "새로 시작", new()
    {
        new() { name = "그대로 둔다", choose = no },
        new() { name = "처음부터 시작한다", choose = yes },
    }, no, "title", "지금까지의 여행을 접고 첫날로 돌아갑니다");

    void Adjust(Action back)
    {
        silent = false; // so that the volumes can be heard while they are set
        var v = Settings.Now;
        Page.Line Slide(string name, Func<float> get, Action<float> set, float low, float high, Func<float, string> text, bool gap = false) => new()
        {
            name = name, gap = gap, level = () => Mathf.InverseLerp(low, high, get()), value = () => text(get()),
            slide = x => { set(Mathf.Lerp(low, high, x)); Settings.Apply(); },
        };
        Page.Line Choice(string name, Action<int> turn, Func<string> text, bool gap = false) => new() { name = name, gap = gap, value = text, turn = d => { turn(d); Settings.Apply(); } };
        string Percent(float x) => $"{x * 100:0}";
        int[] limits = { 30, 60, 120, 0 };
        bool full = Settings.FullScreen; // the window follows a frame later
        void Leave() { Settings.Remember(); back(); }
        page = new Page(words, "설정", new()
        {
            Slide("마우스 감도", () => v.sensitivity, x => v.sensitivity = x, 0.2f, 2.2f, x => $"{x:0.0}"),
            Slide("패드 감도", () => v.padSensitivity, x => v.padSensitivity = x, 0.2f, 2.2f, x => $"{x:0.0}"),
            Slide("패드 진동", () => v.rumble, x => v.rumble = x, 0, 1, x => x < 0.005f ? "끔" : Percent(x)),
            Choice("위아래 반전", _ => v.invertY = !v.invertY, () => v.invertY ? "켬" : "끔"),
            Slide("시야각", () => v.fieldOfView, x => v.fieldOfView = Mathf.Round(x), 50, 85, x => $"{x:0}"),
            Slide("머리 흔들림", () => v.headMovement, x => v.headMovement = x, 0, 1, Percent),
            Slide("전체 소리", () => v.master, x => v.master = x, 0, 1, Percent, true),
            Slide("음악", () => v.music, x => v.music = x, 0, 1, Percent),
            Slide("자연의 소리", () => v.ambience, x => v.ambience = x, 0, 1, Percent),
            Slide("효과음", () => v.effects, x => v.effects = x, 0, 1, Percent),
            Choice("안내와 외곽선", d => v.guide = (v.guide + d + 3) % 3, () => new[] { "끄기", "조금", "자세히" }[v.guide], true),
            Choice("화질", d => v.quality = (v.quality + d + 3) % 3, () => new[] { "가볍게", "보통", "곱게" }[v.quality], true),
            Choice("초당 장면", d => v.frameLimit = limits[(Array.IndexOf(limits, v.frameLimit) + d + 4) % 4], () => v.frameLimit > 0 ? v.frameLimit.ToString() : "화면에 맞춤"),
            Choice("화면", _ => Settings.FullScreen = full = !full, () => full ? "전체 화면" : "창"),
            new() { name = "조작 안내", gap = true, choose = () => Keys(() => Adjust(back)) },
            new() { name = "만든 것들", choose = () => Credits(() => Adjust(back)) },
            new() { name = "돌아가기", choose = Leave },
        }, Leave, "wide");
    }

    /// Who made what is in the game. The text is Assets/Art/Frame/Resources/credits.txt, with --- between its pages.
    void Credits(Action back, int at = 0)
    {
        var all = Resources.Load<TextAsset>("credits").text.Split("\n---\n");
        page = new Page(words, "만든 것들", new()
        {
            new() { name = "다음 장", value = () => $"{at + 1} / {all.Length}", turn = d => Credits(back, (at + d + all.Length) % all.Length) },
            new() { name = "돌아가기", choose = back },
        }, back, "wide credits", null, all[at]);
    }

    void Keys(Action back)
    {
        static Page.Line Key(string name, string keys, bool gap = false) => new() { name = name, value = () => Controls.Words(keys), off = true, gap = gap };
        page = new Page(words, "조작 안내", new()
        {
            Key("걷기 / 달리기", "W A S D / Shift"),
            Key("뛰기", "Space"),
            Key("보고 있는 것 쓰기 (앉기, 불, 요리, 바위, 배)", "E"),
            Key("노 젓기 / 힘껏 / 돌기 / 노 거두기, 닻", "W S / Shift / A D / E"),
            Key("던지기 (눌렀다 놓기) / 채기 (물면 낚싯대를 휙 당기기)", "왼쪽 버튼", true),
            Key("줄 감기 (세게 달아날 때는 놓기)", "오른쪽 버튼"),
            Trade.Have(Ware.Glasses) > 0 ? Key("낚싯대 바꿔 들기 / 편광 안경 쓰고 벗기", "Q / G") : Key("낚싯대 바꿔 들기", "Q"),
            Key("뜰채 담그기 / 기다리는 낚싯대 받침에 걸치고 들기", "F"),
            Key("루어 감기: 꾸준히 / 끊어서 / 톡톡 튕기며", "오른쪽 버튼 꾹 / 오른쪽 버튼 끊어 / 감으며 왼쪽 버튼"),
            Key("찌와 봉돌, 파리 바꾸기 / 새 루어 달기", "휠"),
            Key("줄 고쳐 놓기 (플라이, 흐르는 물 위에서)", "휠"),
            Key("물고기 챙기기 / 놓아주기", "왼쪽 / 오른쪽 버튼"),
            Key("꼬치 돌리기 / 꼬치와 냄비를 높고 낮게", "왼쪽 버튼 / 휠"),
            Key("바위에서 손 옮기기 / 발 옮기기", "왼쪽, 오른쪽 버튼 / Shift 와 버튼", true),
            Key("피톤 (쇠못) 박기 / 손 놓고 떨어지기", "F / Space"),
            Key("주머니 / 편 채로 미끼 한 줌 던지기 / 보온병", "Tab / F / T", true),
            Key("인벤토리: 가진 것 모두 보기 / 고르기 / 갈래", "I / 휠 / F"),
            Key("사진기 / 찍기 / 초점 / 당겨 보기", "C / 왼쪽 / 오른쪽 버튼 / 휠"),
            Key("찍은 사진 / 일지 / 수첩과 지도 보기", "P / J / N"),
            Key("수첩: 다음 장 / 앞 장 / 갈래", "E / Q / F"),
            Key("작업대: 고르기 / 갈래 / 덮기", "휠 / F / N"),
            Key("지도 / 둘러보며 쓸 것 찾기 / 안내 숨기기", "M / V 누르고 있기 / H"),
            Key("멈춤", "Esc"),
            new() { name = "돌아가기", choose = back, gap = true },
        }, back, "wide keys");
    }
}

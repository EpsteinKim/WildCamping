using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// Sheets of someone's journal. E lifts one to the eyes and then keeps it; J looks through the kept ones.
public class Journal : MonoBehaviour
{
    /// One per Place, in the same order, then the empty last page.
    public Renderer[] pages;

    /// Raised when a page is picked up.
    public static event Action<Place> Taken;
    public static bool Has(Place page) => kept.Contains((int)page);
    /// All seven found: the empty last page can be shown and filled.
    public static bool Complete => kept.Count == Last;

    const int Last = 7;
    const float Reach = 2.2f, Lift = 0.55f;
    static readonly SortedSet<int> kept = new();
    static readonly int Glow = Shader.PropertyToID("_EmissiveColor");
    static readonly Vector3 Held = new(0, -0.012f, 0.27f);

    readonly Queue<int> next = new();
    Transform eye, sheet, rod;
    Angler angler;
    MaterialPropertyBlock block;
    Vector3 from;
    Quaternion fromTurn;
    float lift, hintAge = 99;
    int near = -1;
    bool angling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { kept.Clear(); Taken = null; }

    void Start()
    {
        eye = GetComponentInChildren<Camera>().transform;
        angler = GetComponent<Angler>();
        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        hintAge += Time.deltaTime;
        near = sheet ? -1 : Nearest();
        if (keys.eKey.wasPressedThisFrame)
        {
            if (sheet) Turn();
            else if (near >= 0) Take(near);
        }
        else if (keys.jKey.wasPressedThisFrame)
        {
            if (sheet) { next.Clear(); Turn(); }
            else if (kept.Count > 0)
            {
                foreach (int page in kept) next.Enqueue(page);
                if (Complete) next.Enqueue(Last);
                Turn();
            }
        }
    }

    int Nearest()
    {
        for (int i = 0; i < Last; i++)
        {
            if (kept.Contains(i)) continue;
            var to = pages[i].bounds.center - eye.position;
            if (to.magnitude < Reach && Vector3.Dot(to.normalized, eye.forward) > 0.88f) return i;
        }
        return -1;
    }

    public void Take(int page)
    {
        kept.Add(page);
        next.Enqueue(page);
        if (Complete) next.Enqueue(Last);
        Turn();
        if (kept.Count == 1) hintAge = -1000;
        Taken?.Invoke((Place)page);
    }

    /// Puts the sheet in hand away and raises the next, if any.
    void Turn()
    {
        if (sheet) sheet.gameObject.SetActive(false);
        bool was = sheet;
        sheet = null;
        if (!next.TryDequeue(out int page))
        {
            if (rod) rod.gameObject.SetActive(true);
            if (angler) angler.enabled = angling;
            if (hintAge < 0) hintAge = 0;
            return;
        }
        if (!was && angler)
        {
            angling = angler.enabled;
            angler.enabled = false;
            rod = eye.Find("Rod");
            if (rod) rod.gameObject.SetActive(false);
        }
        sheet = pages[page].transform;
        // A page taken from the world rises from where it lay; a kept one comes up from the chest.
        bool lay = sheet.gameObject.activeSelf && !sheet.IsChildOf(eye);
        sheet.SetParent(eye, true);
        sheet.gameObject.SetActive(true);
        if (!lay) sheet.SetLocalPositionAndRotation(Held + new Vector3(0.03f, -0.26f, -0.02f), Quaternion.Euler(50, 0, 6) * Upright);
        from = sheet.localPosition;
        fromTurn = sheet.localRotation;
        lift = 0;
        // Paper in the hand never falls fully dark, so it can be read at dusk.
        block.SetColor(Glow, Color.white * 0.16f);
        pages[page].SetPropertyBlock(block);
    }

    static readonly Quaternion Upright = Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0);

    void LateUpdate()
    {
        if (!sheet) return;
        lift = Mathf.Min(1, lift + Time.deltaTime / Lift);
        float k = Mathf.SmoothStep(0, 1, lift), t = Time.time;
        var sway = new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.4f + 1)) * 0.0012f;
        sheet.SetLocalPositionAndRotation(Vector3.Lerp(from, Held + sway, k),
            Quaternion.Slerp(fromTurn, Quaternion.Euler(4 + Mathf.Sin(t * 1.1f) * 0.6f, 0, -1.5f + Mathf.Sin(t * 0.7f) * 0.5f) * Upright, k));
    }

    void OnGUI()
    {
        string hint = sheet ? next.Count > 0 ? "E  다음 장" : "E  접어 넣기" : near >= 0 ? "E  읽기" : hintAge is >= 0 and < 5 ? "J  모은 일지 보기" : null;
        if (hint == null) return;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Screen.height / 42 };
        var at = new Rect(0, Screen.height * 0.9f, Screen.width, Screen.height * 0.06f);
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.Label(new Rect(at.x + 1, at.y + 2, at.width, at.height), hint, style);
        GUI.color = new Color(1, 1, 1, 0.85f);
        GUI.Label(at, hint, style);
    }
}

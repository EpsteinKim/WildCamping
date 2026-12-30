using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

/// The player's own camera. C raises it and puts it away; wheel zooms, right button focuses on the middle, left button takes the picture. P takes the prints out.
[RequireComponent(typeof(Prints))]
public class PhotoCamera : MonoBehaviour
{
    public UIDocument finder;

    /// For sound.
    public event Action Raised, Lowered, Focused, Shot;
    /// The camera or the prints are in the hands.
    public bool Busy => up || prints.InHand;

    const float Wide = 28, Long = 120, Tall = 0.84f; // millimetres; the share of the screen's height inside the viewfinder

    Camera cam;
    Walker walker;
    Prints prints;
    Volume lens;
    DepthOfField blur;
    VisualElement window, mark, shutter;
    Label length, count;
    bool up, taking;
    float zoom = 35, zoomTo = 35, focus = 5, focusTo = 5, settled;

    void Start()
    {
        cam = GetComponentInChildren<Camera>();
        walker = GetComponent<Walker>();
        prints = GetComponent<Prints>();
        lens = new GameObject("Lens").AddComponent<Volume>();
        lens.priority = 15;
        lens.enabled = false;
        blur = lens.profile.Add<DepthOfField>();
        blur.focusMode.Override(DepthOfFieldMode.UsePhysicalCamera);
        blur.quality.Override((int)ScalableSettingLevelParameter.Level.High);
        Photos.Register();
    }

    /// Nothing else in the hands, and both feet on the ground or seated. The journal and the notebook ask this too.
    public bool Free()
    {
        if (!walker.enabled || walker.HandsFull && !Busy) return false;
        if (TryGetComponent<Camper>(out var camper) && !camper.HandsFree) return false;
        return !TryGetComponent<Angler>(out var angler) || angler.Sim == null || !angler.Engaged && (angler.Sim.Fish == FishState.None || angler.Laid);
    }

    void Update()
    {
        if (Time.timeScale == 0 || Cursor.lockState != CursorLockMode.Locked) return;
        if (Busy && !walker.enabled) { PutAway(); return; } // fell, or took hold of a rock
        // A fish in both hands: no viewfinder, the camera hangs at the chest and takes what the eyes see.
        if (!up && TryGetComponent<Angler>(out var holder) && holder.Holding)
        {
            if (Hint.Told("notebook")) Hint.Once("catch photo", "C를 누르면 손에 든 물고기를 사진으로 남깁니다"); // from the second fish: the first brings enough
            if (Controls.Pressed(Key.C) && !taking) StartCoroutine(Snap(holder.Kind, holder.Kilograms));
            return;
        }
        if (Controls.Pressed(Key.C))
        {
            if (up) PutAway();
            else if (Free()) { PutAway(); Raise(); }
            else if (!walker.Gazing) Hint.Say("두 손이 비어야 합니다. " + Crafts.First(TryGetComponent<Camper>(out var camper) ? camper.Down : null));
        }
        else if (Controls.Pressed(Key.P))
        {
            if (prints.InHand) PutAway();
            else if (Photos.All.Count == 0) Hint.Say("아직 찍은 사진이 없습니다. C로 사진기를 꺼냅니다");
            else if (Free()) { PutAway(); prints.Take(); walker.HandsFull = true; }
            else if (!walker.Gazing) Hint.Say("두 손이 비어야 합니다. " + Crafts.First(TryGetComponent<Camper>(out var camper) ? camper.Down : null));
        }
        if (up) Work();
    }

    void Raise()
    {
        up = walker.HandsFull = true;
        cam.usePhysicalProperties = true;
        cam.gateFit = Camera.GateFitMode.Vertical;
        cam.sensorSize = new Vector2(36, 24) / Tall;
        cam.aperture = 2.8f;
        lens.enabled = true;
        focus = focusTo = Distance();
        Draw();
        Raised?.Invoke();
    }

    public void PutAway()
    {
        if (!Busy) return;
        prints.PutAway();
        walker.HandsFull = false;
        if (!up) return;
        up = taking = false;
        StopAllCoroutines();
        lens.enabled = false;
        cam.usePhysicalProperties = false;
        cam.fieldOfView = Settings.Now.fieldOfView;
        Settings.Steady = 1;
        finder.gameObject.SetActive(false);
        Lowered?.Invoke();
    }

    void Work()
    {
        float dt = Time.deltaTime;
        float turn = Controls.Wheel + Controls.Axis(Key.UpArrow, Key.DownArrow) * dt * 8;
        zoomTo = Mathf.Clamp(zoomTo * Mathf.Pow(1.12f, turn), Wide, Long);
        zoom = Mathf.Lerp(zoom, zoomTo, 1 - Mathf.Exp(-9 * dt));
        cam.focalLength = zoom;
        Settings.Steady = cam.fieldOfView / Settings.Now.fieldOfView;

        if (Controls.RightPressed || Controls.Pressed(Key.Tab)) { focusTo = Distance(); settled = 0.35f; Focused?.Invoke(); }
        // A lens ring turns evenly in the reciprocal of the distance.
        focus = 1 / Mathf.Lerp(1 / focus, 1 / focusTo, 1 - Mathf.Exp(-7 * dt));
        blur.focusDistance.Override(focus);

        settled -= dt;
        mark.EnableInClassList("focusing", settled > 0);
        length.text = $"{zoom:0}mm";
        count.text = $"{Photos.All.Count}장";
        if (!taking && (Controls.LeftPressed || Controls.Pressed(Key.Enter))) StartCoroutine(Take());
    }

    /// To whatever is in the middle, the lake included.
    float Distance()
    {
        var ray = new Ray(cam.transform.position + cam.transform.forward * 0.3f, cam.transform.forward);
        float d = Physics.Raycast(ray, out var hit, 2000, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 2000;
        if (ray.direction.y < -0.001f) d = Mathf.Min(d, -ray.origin.y / ray.direction.y); // the water has no collider
        return Mathf.Clamp(d + 0.3f, 0.4f, 2000);
    }

    IEnumerator Snap(string kind, float kg)
    {
        taking = true;
        yield return new WaitForEndOfFrame();
        int h = cam.pixelHeight, w = Mathf.Min(h * 3 / 2, cam.pixelWidth);
        var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var before = RenderTexture.active;
        RenderTexture.active = cam.targetTexture;
        picture.ReadPixels(new Rect((cam.pixelWidth - w) / 2, 0, w, h), 0, 0);
        RenderTexture.active = before;
        Photos.Keep(picture.GetPixels32(), w, h, kind, kg);
        Destroy(picture);
        Shot?.Invoke();
        taking = false;
    }

    IEnumerator Take()
    {
        taking = true;
        var root = finder.rootVisualElement;
        root.style.display = DisplayStyle.None;
        yield return new WaitForEndOfFrame();
        int h = (int)(cam.pixelHeight * Tall), w = Mathf.Min(h * 3 / 2, cam.pixelWidth);
        var picture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var before = RenderTexture.active;
        RenderTexture.active = cam.targetTexture;
        picture.ReadPixels(new Rect((cam.pixelWidth - w) / 2, (cam.pixelHeight - h) / 2, w, h), 0, 0);
        RenderTexture.active = before;
        Photos.Keep(picture.GetPixels32(), w, h);
        Destroy(picture);
        // The mirror is up for a moment.
        root.style.display = DisplayStyle.Flex;
        shutter.style.display = DisplayStyle.Flex;
        Shot?.Invoke();
        yield return new WaitForSeconds(0.11f);
        shutter.style.display = DisplayStyle.None;
        taking = false;
    }

    void Draw()
    {
        finder.gameObject.SetActive(true);
        var root = finder.rootVisualElement;
        root.Clear();
        root.StretchToParentSize();
        var all = Page.Add(root, "all finder");
        Page.Add(all, "side");
        var middle = Page.Add(all, "middle");
        Page.Add(all, "side");
        Page.Add(middle, "lid");
        window = Page.Add(middle, "window");
        var below = Page.Add(middle, "lid");
        length = Page.Write(below, "reading", "");
        Page.Write(below, "reading", Controls.Words("왼쪽 찍기,  오른쪽 초점,  휠 당겨 보기,  C 넣기"));
        count = Page.Write(below, "reading", "");
        foreach (var corner in new[] { "top left", "top right", "bottom left", "bottom right" }) Page.Add(window, "corner " + corner);
        mark = Page.Add(window, "mark");
        shutter = Page.Add(window, "all shutter");
        shutter.style.display = DisplayStyle.None;
        // Three to two, whatever the shape of the screen.
        window.RegisterCallback<GeometryChangedEvent>(e => window.style.width = e.newRect.height * 1.5f);
    }
}

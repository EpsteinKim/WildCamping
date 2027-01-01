using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

/// The notebook's paper held open before the eyes and written anew at every choice: the bench's sheet (Workbench) and the one of what is carried (Bag).
public abstract class HeldPage : Chore
{
    static readonly Vector3 Before = new(0, -0.012f, 0.27f); // as the journal is held (Journal)
    static readonly Quaternion Upright = Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 180, 0);

    protected Notebook notebook;
    /// Set by Keys: put away in the next frame, or the same press opened the pouch or the sheet again.
    protected bool shut;
    Journal journal;
    Renderer sheet;
    MaterialPropertyBlock block;
    float lift;
    int opened; // the frame of the key that opened it: the same press must not choose something too
    bool stale, printing, padded;

    public bool Open { get; private set; }

    protected abstract void Write(LastPage paper, VisualElement root);
    /// One frame of the keys.
    protected abstract void Keys();
    /// It is away and the hands are free.
    protected abstract void Closed();

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (notebook, journal) = (GetComponent<Notebook>(), GetComponent<Journal>());
    }

    protected void Raise()
    {
        Hint.Page = Open = true;
        (lift, shut, opened) = (0, false, Time.frameCount);
        walker.HandsFull = true;
        sheet = notebook.Bare;
        sheet.transform.SetParent(eye, false);
        sheet.gameObject.SetActive(true);
        var size = sheet.GetComponent<MeshFilter>().sharedMesh.bounds;
        for (int i = 0; i < 2; i++) camper.Reading[i] = HandHold.Leaf(sheet.transform, i * 2 - 1, size.extents.x, size.max.z);
        Rustle();
        Print();
        Hold(0);
    }

    protected void Rustle() { if (journal) Voices.Play(journal.rustles, eye.position + eye.forward * 0.3f, 0.5f, 1, 1, 0.08f); }

    /// One print after another: turned quickly, only the last choice is drawn.
    protected void Print() { (stale, padded) = (true, Controls.PadLast); if (!printing && isActiveAndEnabled && Application.isPlaying) StartCoroutine(Printing()); }
    IEnumerator Printing()
    {
        printing = true;
        var paper = GetComponent<LastPage>();
        while (stale && Open) { stale = false; yield return paper.Print(notebook.Spread, root => Write(paper, root)); }
        printing = false;
    }

    protected void Update()
    {
        if (!Open || Time.timeScale == 0 || Time.frameCount == opened) return;
        if (padded != Controls.PadLast) Print(); // the other keys
        if (shut) Shut();
        else if (Cursor.lockState == CursorLockMode.Locked) Keys();
    }

    protected void LateUpdate() { if (Open) Hold(Time.deltaTime); }

    protected void Hold(float dt)
    {
        Journal.Lit(sheet, block ??= new(), camper.fire);
        lift = Mathf.Min(1, lift + dt / 0.55f);
        float k = Mathf.SmoothStep(0, 1, lift);
        sheet.transform.SetLocalPositionAndRotation(Vector3.Lerp(Before + new Vector3(0.03f, -0.26f, -0.02f), Before, k), Quaternion.Slerp(Quaternion.Euler(50, 0, 6), Quaternion.Euler(4, 0, -1.5f), k) * Upright);
    }

    /// Closed at once; also for the picture checks.
    public void Shut()
    {
        if (!Open) return;
        Hint.Page = Open = shut = false;
        sheet.gameObject.SetActive(false);
        walker.HandsFull = false;
        camper.Reading[0] = camper.Reading[1] = null;
        Rustle();
        Closed();
    }
}

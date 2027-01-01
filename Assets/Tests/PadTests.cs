using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

public class PadTests
{
    [Test]
    public void EveryKeyTheGameReadsHasItsOwnPadControl()
    {
        var keys = new[] { Key.E, Key.Space, Key.F, Key.Tab, Key.Escape, Key.N, Key.J, Key.C, Key.T, Key.Q, Key.P, Key.LeftShift };
        var pads = keys.Select(PadMap.For).ToArray();
        Assert.That(pads, Has.None.EqualTo(PadInput.None));
        Assert.That(pads.Distinct().Count(), Is.EqualTo(pads.Length), "two keys on one button");
        Assert.That(pads, Has.None.EqualTo(PadMap.LeftButton).And.None.EqualTo(PadMap.RightButton).And.None.EqualTo(PadMap.WheelUp));
        Assert.That(PadMap.For(Key.E), Is.EqualTo(PadInput.South));
        Assert.That(PadMap.For(Key.Escape), Is.EqualTo(PadInput.Start));
        Assert.That(PadMap.For(Key.Enter), Is.EqualTo(PadInput.South), "Enter takes a picture, like E");
        Assert.That(PadMap.LeftButton, Is.EqualTo(PadInput.RightTrigger), "cast on the right trigger");
    }

    [Test]
    public void HintsNameThePadsOwnButtons()
    {
        // Marked to be drawn as keys and buttons.
        Assert.That(PadMap.Signs("모닥불을 보고 E로 장작", null), Is.EqualTo("모닥불을 보고 \u0001E\u0002로 장작"));
        Assert.That(PadMap.Signs("왼쪽 버튼을 1초", null), Is.EqualTo("\u0003L왼쪽 버튼을 1초"));
        Assert.That(PadMap.Signs("왼쪽 버튼을 1초", PadFamily.Xbox), Is.EqualTo("\u0001RT\u0002를 1초"));
        Assert.That(PadMap.Signs("왼쪽 버튼: 누르고", null), Is.EqualTo("\u0003L왼쪽 버튼  누르고"));
        Assert.That(PadMap.Signs("왼쪽 버튼: 누르고", PadFamily.Xbox), Is.EqualTo("\u0001RT\u0002  누르고"));
        Assert.That(PadMap.Signs("왼쪽 버튼으로 챕니다: 찌가", null), Is.EqualTo("\u0003L왼쪽 버튼으로 챕니다: 찌가"));
        Assert.That(PadMap.Signs("W S  노 젓기", null), Is.EqualTo("\u0001W\u0002 \u0001S\u0002  노 젓기"));
        Assert.That(PadMap.Signs("W S  노 젓기", PadFamily.Xbox), Is.EqualTo("\u0001스틱↑↓\u0002  노 젓기"));
        Assert.That(PadMap.Words("I  가진 것 모두 보기", PadFamily.Xbox), Is.EqualTo("십자↓ 꾹  가진 것 모두 보기"));
        Assert.That(PadMap.Words("E  바위 잡기", PadFamily.Xbox), Is.EqualTo("A  바위 잡기"));
        Assert.That(PadMap.Words("E  바위 잡기", PadFamily.PlayStation), Is.EqualTo("×  바위 잡기"));
        Assert.That(PadMap.Words("왼쪽 버튼을 눌렀다 놓으면 던집니다", PadFamily.Xbox), Is.EqualTo("RT를 눌렀다 놓으면 던집니다"));
        Assert.That(PadMap.Words("왼쪽 버튼을 눌렀다 놓으면 던집니다", PadFamily.PlayStation), Is.EqualTo("R2를 눌렀다 놓으면 던집니다"));
        Assert.That(PadMap.Words("걸렸다! 오른쪽 버튼으로 감되", PadFamily.Xbox), Is.EqualTo("걸렸다! LT로 감되"));
        Assert.That(PadMap.Words("왼쪽 버튼  챙기기        오른쪽 버튼  놓아주기", PadFamily.PlayStation), Is.EqualTo("R2  챙기기        L2  놓아주기"));
        Assert.That(PadMap.Words("W A S D로 걷고 마우스로 둘러봅니다. Esc에 조작 안내가 있습니다", PadFamily.Xbox), Is.EqualTo("왼쪽 스틱으로 걷고 오른쪽 스틱으로 둘러봅니다. 메뉴 단추에 조작 안내가 있습니다"));
        Assert.That(PadMap.Words("W 줄을 타고 오르기  /  S 내려가기  /  E 바위 잡기", PadFamily.Xbox), Is.EqualTo("스틱↑ 줄을 타고 오르기  /  스틱↓ 내려가기  /  A 바위 잡기"));
        Assert.That(PadMap.Words("W S  노 젓기      A D  돌기", PadFamily.Xbox), Is.EqualTo("스틱↑↓  노 젓기      스틱←→  돌기"));
        Assert.That(PadMap.Words("Tab  펴 보기, T로 꺼내 마십니다, 휠  고르기", PadFamily.PlayStation), Is.EqualTo("△  펴 보기, 십자↓로 꺼내 마십니다, L1 R1  고르기"));
        Assert.That(PadMap.Words("Shift 와 버튼", PadFamily.Xbox), Is.EqualTo("LB 와 트리거"));
        Assert.That(PadMap.Words("E  닻 내리기", PadFamily.PlayStation), Is.EqualTo("×  닻 내리기"));
        Assert.That(PadMap.Words("휠을 굴려 줄을 물살 위쪽으로 고쳐 놓으세요", PadFamily.PlayStation), Is.EqualTo("L1, R1 단추로 줄을 물살 위쪽으로 고쳐 놓으세요"));
        Assert.That(PadMap.Words("오른쪽 버튼을 꾹 또는 끊어 누르며 감고, 감으며 왼쪽 버튼으로 톡톡 채 보세요", PadFamily.Xbox), Is.EqualTo("LT를 꾹 또는 끊어 누르며 감고, 감으며 RT로 톡톡 채 보세요"));
        Assert.That(PadMap.Words("C를 누르면 손에 든 물고기를 사진으로 남깁니다", PadFamily.Xbox), Is.EqualTo("십자↑를 누르면 손에 든 물고기를 사진으로 남깁니다"));
        Assert.That(PadMap.Words("줄을 감아 들이고 휠로 파리를 고르세요", PadFamily.Xbox), Is.EqualTo("줄을 감아 들이고 LB RB로 파리를 고르세요"));
        Assert.That(PadMap.Words("오른쪽 버튼으로 늘어진 줄을 감고, 왼쪽 버튼으로 툭 들었다 떨어뜨리세요", PadFamily.PlayStation), Is.EqualTo("L2로 늘어진 줄을 감고, R2로 툭 들었다 떨어뜨리세요"));
        Assert.That(PadMap.Words("E  바위 잡기   왼쪽 버튼  던지기   Space  뛰기", PadFamily.Nintendo), Is.EqualTo("B  바위 잡기   ZR  던지기   A  뛰기"), "Nintendo labels by position");
        Assert.That(PadMap.Words("T로 담고, 휠  고르기", PadFamily.Nintendo), Is.EqualTo("십자↓로 담고, L R  고르기"));
        Assert.That(PadMap.Words("M / V 누르고 있기 / H", PadFamily.PlayStation), Is.EqualTo("CREATE 꾹 / R3 꾹 / R3 꾹 + CREATE"));
        Assert.That(PadMap.Words("물이 20°C, 1.5kg, RT", PadFamily.Xbox), Is.EqualTo("물이 20°C, 1.5kg, RT"), "only keys change");
    }

    /// With the hands full: the key that really frees them, on each pad its button, and at the bell before all else.
    [Test]
    public void WhatFreesTheHandsIsNamedByItsOwnKey()
    {
        Assert.That(Crafts.First("E로"), Is.EqualTo("먼저 손에 든 것을 E로 내려놓으세요"));
        Assert.That(Crafts.First("Tab으로"), Is.EqualTo("먼저 손에 든 것을 Tab으로 내려놓으세요"));
        Assert.That(Crafts.First(null), Does.Not.Match("[A-Z]"), "no key where none helps");
        Assert.That(Crafts.Bells("왼쪽", "Tab으로"), Does.StartWith("Tab으로 내려놓고 왼쪽의 낚싯대로"));
        Assert.That(Crafts.Bells("뒤", null), Does.StartWith("뒤에서 방울이"));
        Assert.That(Crafts.Bells("앞", null, false, true), Does.Not.Contain("돌아가"), "one sits beside it");
        Assert.That(Crafts.Bells("뒤", null, true, true), Is.EqualTo("뒤의 낚싯대로! 방울이 세게 울린다. 지금 왼쪽 버튼으로 챕니다"));
        Assert.That(PadMap.Words(Crafts.First("Tab으로"), PadFamily.Xbox), Is.EqualTo("먼저 손에 든 것을 Y로 내려놓으세요"));
        Assert.That(PadMap.Words(Crafts.Bells("앞", "Tab으로"), PadFamily.PlayStation), Is.EqualTo("△로 내려놓고 앞의 낚싯대로! 방울이 세게 울리면 R2로 챕니다"));
    }

    /// Every sentence of the game's own code, as each pad shows it: no key or mouse button is left, and no particle hangs on a name that says how it is pressed (R스틱 누르기, 꾹).
    [Test]
    public void NoSentenceKeepsAKeyOnAPad([Values] PadFamily pad)
    {
        var key = new Regex("(?<![A-Za-z0-9])([A-Z]|Shift|Tab|Esc|Space|Enter)(?![A-Za-z0-9])|마우스|휠|버튼|\u0001[^\u0002]*누르기\u0002[가-힣]|꾹[가-힣]");
        int n = 0;
        foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Where(f => !Regex.IsMatch(f, "(Play|Check|Probe|Bench|PadMap)\\.cs$")))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "\"((?:[^\"\\\\\n]|\\\\.)*)\""))
            {
                string text = Regex.Replace(m.Groups[1].Value, @"\{[^}]*\}", "");
                if (!Regex.IsMatch(text, "[가-힣]") || text == "마우스 감도") continue; // the setting is the mouse's own
                string shown = PadMap.Signs(text, pad), left = Regex.Replace(shown, "\u0001(?![^\u0002]*누르기\u0002[가-힣])[^\u0002]*\u0002", "");
                if (shown != text) n++;
                Assert.That(key.IsMatch(left), Is.False, $"{Path.GetFileName(file)}: {shown}");
            }
        Assert.That(n, Is.GreaterThan(150), "the sentences were found");
    }

    [Test]
    public void ParticlesFollowHowTheNameIsRead()
    {
        Assert.That(PadMap.Words("왼쪽 버튼을 눌렀다", PadFamily.Nintendo), Is.EqualTo("ZR을 눌렀다"), "제트알");
        Assert.That(PadMap.Words("왼쪽 버튼으로 챕니다", PadFamily.Nintendo), Is.EqualTo("ZR로 챕니다"), "ㄹ takes 로");
        Assert.That(PadMap.Words("E가 아니라 E는", PadFamily.Xbox), Is.EqualTo("A가 아니라 A는"), "에이");
        Assert.That(PadMap.Words("휠을 돌리면", PadFamily.PlayStation), Is.EqualTo("L1 R1을 돌리면"), "알원");
        Assert.That(PadMap.Words("휠을 돌리면", PadFamily.Xbox), Is.EqualTo("LB RB를 돌리면"));
        Assert.That(PadMap.Words("P로 넣습니다", PadFamily.Xbox), Is.EqualTo("십자→으로 넣습니다"), "오른쪽");
        Assert.That(PadMap.Words("F를 누르고", PadFamily.PlayStation), Is.EqualTo("□를 누르고"), "네모");
        Assert.That(PadMap.Words("Esc은", PadFamily.Xbox), Is.EqualTo("메뉴 단추는"));
        Assert.That(PadMap.Words("N이", PadFamily.Nintendo), Is.EqualTo("- 단추가"));
        Assert.That(PadMap.Particle("L3", "을") + PadMap.Particle("R2", "을") + PadMap.Particle("OPTIONS", "로") + PadMap.Particle("스틱", "로"), Is.EqualTo("을를로으로"));
    }

    [Test]
    public void TheStickHasADeadZoneACurveAndSpeedsUpWhenHeldOver()
    {
        float held = 0;
        Assert.That(PadMap.Look(new Vector2(0.1f, 0.05f), 0.016f, ref held, 1), Is.EqualTo(Vector2.zero));
        var little = PadMap.Look(new Vector2(0.4f, 0), 1, ref held, 1).x;
        var full = PadMap.Look(new Vector2(1, 0), 1, ref held, 1).x;
        Assert.That(little, Is.GreaterThan(0).And.LessThan(full * 0.15f), "squared: fine aim near the middle");
        held = 0;
        Assert.That(PadMap.Look(Vector2.right, 0.1f, ref held, 1).x, Is.EqualTo(PadMap.Across * 0.1f).Within(0.01f), "full speed before it speeds up");
        for (int i = 0; i < 20; i++) PadMap.Look(Vector2.right, 0.1f, ref held, 1);
        Assert.That(PadMap.Look(Vector2.right, 0.1f, ref held, 1).x, Is.EqualTo(PadMap.Across * PadMap.Boost * 0.1f).Within(0.01f));
        held = 0;
        Assert.That(PadMap.Look(Vector2.up, 0.1f, ref held, 2).y, Is.EqualTo(PadMap.Upward * 0.2f).Within(0.01f), "slower upwards, sensitivity counts");
        PadMap.Look(new Vector2(0.5f, 0), 0.1f, ref held, 1);
        Assert.That(held, Is.Zero, "the boost is lost when the stick eases off");
        Assert.That(PadMap.Walk(new Vector2(0.1f, 0.1f)), Is.EqualTo(Vector2.zero));
        Assert.That(PadMap.Walk(new Vector2(0, 1)).y, Is.EqualTo(1).Within(1e-5f));
        Assert.That(PadMap.Sprint(false, true, Vector2.up) && PadMap.Sprint(true, false, Vector2.up) && !PadMap.Sprint(true, false, Vector2.zero));
    }

    static (Vector2 mean, Vector2 peak, int beats) Felt(string kind, float kg, float load = 0.6f)
    {
        var n = Species.Of(kind).nature;
        Vector2 sum = default, peak = default;
        int beats = 0;
        float was = 0;
        for (int i = 0; i < 1000; i++)
        {
            var f = Buzz.Fight(load, i * 0.004f, kg, n.wriggle, n.hugs, n.pace);
            sum += f;
            peak = Vector2.Max(peak, f);
            if (f.y > was * 2 && f.y > 0.01f) beats++;
            was = f.y;
        }
        return (sum / 1000, peak, beats);
    }

    [Test]
    public void EachKindFeelsItsOwnWay()
    {
        var mandarin = Felt("쏘가리", 1.2f);
        var carp = Felt("잉어", 4);
        var smelt = Felt("빙어", 0.015f);
        Assert.That(mandarin.peak.y, Is.GreaterThan(carp.peak.y * 2).And.GreaterThan(smelt.peak.y * 2), "the mandarin shakes hard");
        Assert.That(carp.mean.x, Is.GreaterThan(mandarin.mean.x * 1.5f).And.GreaterThan(smelt.mean.x * 3), "the carp pulls heavily");
        Assert.That(smelt.beats, Is.GreaterThan(carp.beats * 2), "the smelt buzzes finely");
        Assert.That(smelt.peak.y, Is.LessThan(0.35f), "and only faintly");
        Assert.That(Buzz.Fight(0.9f, 0, 1, 1, false, 1).x, Is.GreaterThan(Buzz.Fight(0.2f, 0, 1, 1, false, 1).x), "more tension, more pull");
    }

    [Test]
    public void KicksAndWarnings()
    {
        Assert.That(Buzz.Of(Kick.Take).low, Is.GreaterThan(Buzz.Of(Kick.Nibble).low), "going under is deeper than a touch");
        Assert.That(Buzz.Of(Kick.Snag).hard, "a snag stops dead");
        Assert.That(Buzz.Fade(0.1f, 0.14f, true), Is.EqualTo(1));
        Assert.That(Buzz.Fade(0.1f, 0.2f, false), Is.EqualTo(0.25f).Within(1e-5f));
        Assert.That(Buzz.Fade(0.3f, 0.2f, false), Is.Zero);
        Assert.That(Buzz.Warning(0.7f, 0), Is.EqualTo(Vector2.zero), "no shudder far from breaking");
        Assert.That(Buzz.Of(Kick.Tick).hard && Buzz.Of(Kick.Tick).seconds < Buzz.Of(Kick.Knock).seconds, "a jig take is a sharp tick");
        Assert.That(Buzz.Of(Kick.Soft).high, Is.GreaterThan(Buzz.Of(Kick.Bump).high).And.LessThan(Buzz.Of(Kick.Knock).high), "a soft take is felt, lightly");
        Assert.That(Buzz.Cut(0.5f).y == 0 && Buzz.Cut(4).y < Buzz.Fight(0.6f, 0, 1.2f, 0.8f, true, 1).y, "the cut hisses under the fight, never over it");
        Assert.That(!Buzz.Taut(false, 0.3f) && Buzz.Taut(false, 0.05f) && Buzz.Taut(true, 0.3f) && !Buzz.Taut(true, 0.6f), "a rope goes tight once, not with every wave");
        Assert.That(Buzz.Warning(0.98f, 0).y, Is.GreaterThan(0.8f));
        foreach (Kick k in System.Enum.GetValues(typeof(Kick)))
        {
            var (low, high, seconds, _) = Buzz.Of(k);
            Assert.That(low <= 1 && high <= 1 && seconds is > 0 and < 1, k.ToString());
        }
    }

    /// A mouse wheel's notches each give a step, however quickly rolled; a trackpad swipe (scroll in every frame, gliding on) gives one to three.
    [Test]
    public void TheWheelStepsOncePerNotchOrSwipe([Values(60, 30)] int fps)
    {
        int frame = 0;
        float Now() => frame++ / (float)fps;
        var w = new WheelSteps();
        int steps = 0;
        for (int f = 0; f < 20; f++) steps += w.Step(f % 2 == 0 ? 1 : 0, Now()); // ten notches in alternate frames, rolled fast
        Assert.That(steps, Is.EqualTo(10), "a mouse rolled quickly");
        w = new WheelSteps();
        steps = 0;
        var notches = new[] { 0, 2, 4, 6, 7, 9, 11, 13, 15, 17 }; // ten notches, once two in neighbouring frames
        for (int f = 0; f < 20; f++) steps += w.Step(System.Array.IndexOf(notches, f) >= 0 ? 1 : 0, Now());
        Assert.That(steps, Is.InRange(9, 10), "two notches in neighbouring frames lose at most one");
        w = new WheelSteps();
        steps = 0;
        float k = 60f / fps; // the same swipe at 30 frames comes in half as many, twice as large amounts
        for (int f = 0; f < 1.5f * fps; f++) steps += w.Step(k * (f < fps / 2 ? 0.35f : 0.35f * Mathf.Exp(-(f - fps / 2) * k / 20f)), Now());
        Assert.That(steps, Is.InRange(1, 3), "one swipe of two fingers and its glide");
        w = new WheelSteps();
        steps = 0;
        for (int f = 0; f < 10; f++) steps += w.Step(-0.3f * k, Now());
        Assert.That(steps, Is.EqualTo(-1), "and down the same");
        // A slow wheel on a Mac: ten notches of 0.1, 0.3 s apart.
        w = new WheelSteps();
        steps = 0;
        for (int n = 0; n < 10; n++) { steps += w.Step(0.1f, 100 + n * 0.3f); steps += w.Step(0, 100 + n * 0.3f + 1f / fps); }
        Assert.That(steps, Is.EqualTo(10), "a slow wheel, notch by notch");
        // A glide that thins out: falling amounts with empty frames between, the gaps up to 0.1 s.
        w = new WheelSteps();
        steps = 0;
        float t = 200;
        w.Step(2, t); // the swipe's last full amount
        for (int g = 1; g <= 12; g++) { t += Mathf.Min(0.1f, g * 0.01f); steps += w.Step(0, t); t += 1f / fps; steps += w.Step(0.6f / g, t); }
        Assert.That(steps, Is.EqualTo(0), "a thinning glide gives nothing more");
    }

    /// At 120 frames a second a trackpad that reports 60 times leaves every other frame empty; notches are still told apart.
    [Test]
    public void TheWheelStepsTheSameAt120Frames()
    {
        var w = new WheelSteps();
        int steps = 0;
        for (int f = 0; f < 180; f++) steps += w.Step(f % 2 == 1 ? 0 : 1.2f * (f < 60 ? 1 : Mathf.Exp(-(f - 60) / 40f)), f / 120f);
        Assert.That(steps, Is.InRange(1, 7), "one brisk swipe, not a step for each of its reports");
        w = new WheelSteps();
        steps = 0;
        for (int f = 0; f < 40; f++) steps += w.Step(f % 4 == 0 ? 1 : 0, f / 120f);
        Assert.That(steps, Is.EqualTo(10), "a mouse rolled quickly");
    }

    [Test]
    public void TheHoldingFishNodsAndTheDragHums()
    {
        Assert.That(Buzz.Fight(0.6f, 0, 2, 0.5f, false, 1, 1).x, Is.GreaterThan(Buzz.Fight(0.6f, 0, 2, 0.5f, false, 1, -1).x * 1.8f), "the slow pull goes with the rod's nods");
        Assert.That(Buzz.Drag(0).y, Is.EqualTo(0), "no line going, no buzz");
        Assert.That(Buzz.Drag(0.5f).y, Is.InRange(0.1f, 0.2f), "light");
    }
}

using System;

public enum Fear { None, Steps, Run, Wade, Shadow, Line, Splash }

/// What has frightened one fish, and how much each: when it bolts one is told the greatest of them, and what to do another time.
public class Fright
{
    readonly float[] by = new float[7];

    public void Add(Fear what, float alarm) { if (alarm > 0) by[(int)what] += alarm; }
    /// It has calmed down again, or is back.
    public void Clear() => Array.Clear(by, 0, by.Length);

    public Fear Worst
    {
        get
        {
            int most = 0;
            for (int i = 1; i < by.Length; i++) if (by[i] > by[most]) most = i;
            return (Fear)most;
        }
    }

    /// From a walk (2.4 m/s) up to the pace of a run; in the water every step is a wave.
    public static Fear Feet(float pace, bool wading) => wading ? Fear.Wade : pace > 3.4f ? Fear.Run : Fear.Steps;

    /// Why it fled, and what to do next.
    public static string Words(Fear what) => what switch
    {
        Fear.Steps => "발소리에 달아났습니다. 여덟 걸음쯤 떨어져 멈춰 서세요",
        Fear.Run => "뛰는 발소리에 달아났습니다. 물가에서는 천천히 걸으세요",
        Fear.Wade => "물에 들어선 발에 달아났습니다. 물 밖에 서서 던지세요",
        Fear.Shadow => "사람 그림자에 달아났습니다. 그림자가 물에 닿지 않게 비켜 서세요",
        Fear.Line => "줄이 머리 위로 지나가 달아났습니다. 조금 옆으로 던지세요",
        Fear.Splash => "바로 곁에 떨어져 놀랐습니다. 더 위쪽에 던져 흘려보내세요",
        _ => null,
    };

    /// The same in the notebook.
    public static string Note(Fear what) => what switch
    {
        Fear.Steps => "발소리에 달아났다.", Fear.Run => "뛰다가 쫓아 버렸다.", Fear.Wade => "물에 들어섰다가 쫓아 버렸다.", Fear.Shadow => "내 그림자에 달아났다.",
        Fear.Line => "줄이 머리 위로 지나가자 달아났다.", Fear.Splash => "바로 곁에 떨구어 쫓아 버렸다.", _ => null,
    };
}

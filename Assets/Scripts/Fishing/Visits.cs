/// When the trader's boat lies on the camp's shore: two days in five, first on the second day of a journey. The clock alone tells, so nothing of it is saved.
public static class Visits
{
    public const float From = 8, Until = 15;

    /// `day` counts from 0, as clock / 24 does.
    public static bool Comes(int day) => day > 0 && day % 5 is 1 or 3;
    public static bool Here(double clock) => Comes((int)(clock / 24)) && clock % 24 is >= From and < Until;
    /// The last hour before it goes.
    public static bool Going(double clock) => Here(clock) && clock % 24 >= Until - 1;

    /// The notebook's word on it: in the evening of the day before, and on the day until it has gone. Null for nothing.
    public static string Ahead(double clock, bool tomorrow)
    {
        int day = (int)(clock / 24);
        if (tomorrow) return Comes(day + 1) ? "내일 아침 여덟 시쯤 상인의 배가 온다. 물고기를 챙겨 둘 것." : null;
        return Comes(day) && clock % 24 < Until ? "상인의 배가 야영지 물가에 오는 날이다. 오후 세 시면 떠난다." : null;
    }
}

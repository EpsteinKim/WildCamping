using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Every text that CREDITS.md requires on screen must be in credits.txt, word for word. A build without it stops.
/// Tools/unity.sh CreditsCheck.Run "CREDITS COMPLETE"
public class CreditsCheck : IPreprocessBuildWithReport
{
    const string Shown = "Assets/Art/Frame/Resources/credits.txt";
    static readonly Regex Entry = new("\"[^\"]+\" by .+?, https?://\\S+, licensed under CC BY \\d\\.\\d \\(https?://[^)]+\\)\\. Modified: [^.]+\\.");

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        var missing = Missing(File.ReadAllText("CREDITS.md"), File.ReadAllText(Shown));
        if (missing.Count > 0) throw new BuildFailedException("credits.txt lacks what CREDITS.md requires:\n" + string.Join("\n", missing));
    }

    public static void Run()
    {
        string credits = File.ReadAllText("CREDITS.md"), shown = File.ReadAllText(Shown);
        var missing = Missing(credits, shown);
        foreach (var m in missing) Debug.Log("CREDITS MISSING " + m);
        // The check itself must notice a lost entry and one written in a form it cannot compare.
        bool sharp = Missing(credits, shown.Replace("Lassi Kaukonen", "someone")).Count > missing.Count && Missing(credits + "\n- Something, CC BY 4.0", shown).Count > missing.Count;
        Debug.Log(missing.Count == 0 && sharp ? $"CREDITS COMPLETE {Required(credits).Count()} entries" : $"CREDITS FAILED, sharp {sharp}");
    }

    static IEnumerable<string> Required(string credits)
    {
        foreach (var line in credits.Split('\n').Where(l => l.StartsWith("- ") && (l.Contains("CC BY") || l.Contains("반드시 표시"))))
        {
            var m = Entry.Match(line);
            yield return m.Success ? m.Value : "(not in the form of the other CC BY entries) " + line;
        }
        // A font's licence asks for its copyright line.
        foreach (var file in Directory.GetFiles("Assets", "*-OFL.txt", SearchOption.AllDirectories))
            yield return File.ReadLines(file).First(l => l.StartsWith("Copyright")).Trim().TrimEnd(',');
    }

    static List<string> Missing(string credits, string shown) => Required(credits).Where(r => !shown.Contains(r)).ToList();
}

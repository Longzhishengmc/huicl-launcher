using System;
using MCLauncher;
static class UProgram
{
    static void Main()
    {
        try
        {
            var info = Updater.CheckAsync().Result;
            Console.WriteLine("HasUpdate=" + info.HasUpdate);
            Console.WriteLine("Tag=" + info.LatestTag);
            Console.WriteLine("Msg=" + info.Message);
            Console.WriteLine("Url=" + info.DownloadUrl);
            Console.WriteLine("Notes=" + (info.Notes ?? "").Replace("\n", " | "));
            Console.WriteLine("cmp: " + Updater.CompareVersions("v1.0.1", "1.0.0") + " " + Updater.CompareVersions("v1.0.0", "1.0.0"));
        }
        catch (Exception ex) { Console.WriteLine("ERR " + ex); }
    }
}

using System;
using CodexStartup;
class EngineCommandsTests {
    static int failures;
    static void Check(bool value, string name) { Console.WriteLine((value ? "PASS " : "FAIL ") + name); if (!value) failures++; }
    static bool Reject(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
    static int Main() {
        string id = "CodexStartup-0123456789abcdef0123456789abcdef";
        Check(EngineCommands.Close(id) == "-control closeWallpaper -location \"" + id + "\"", "Cleanup targets only this splash, never all desktop wallpapers");
        Check(Reject(delegate { EngineCommands.Close(""); }), "Empty cleanup destination is rejected");
        Check(Reject(delegate { EngineCommands.Close("Desktop"); }), "Non-splash cleanup destination is rejected");
        string open = EngineCommands.Open(@"D:\Steam Library\wallpaper\project.json",id,-100,20,960,600);
        Check(open.Contains("-file \"D:\\Steam Library\\wallpaper\\project.json\"") && open.Contains("-playInWindow \"" + id + "\"") && open.Contains("-x -100") && open.Contains("-width 960"), "Paths with spaces and secondary-monitor coordinates reach the named window");
        Check(Reject(delegate { EngineCommands.Open("bad\"file",id,0,0,960,600); }), "Quotes cannot escape the file argument");
        Check(Reject(delegate { EngineCommands.Open("x",id,0,0,0,600); }), "Invalid render size is rejected");
        return failures == 0 ? 0 : 1;
    }
}

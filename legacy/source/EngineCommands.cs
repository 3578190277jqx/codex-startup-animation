using System;
using System.Text.RegularExpressions;
namespace CodexStartup {
    public static class EngineCommands {
        static string WindowName(string value) {
            if (value == null || !Regex.IsMatch(value, "^CodexStartup-[a-f0-9]{32}$")) throw new ArgumentException("无效的动画窗口标识。");
            return "\"" + value + "\"";
        }
        public static string Open(string file, string window, int x, int y, int width, int height) {
            if (String.IsNullOrWhiteSpace(file) || file.IndexOfAny(new char[] {'\"','\r','\n'}) >= 0) throw new ArgumentException("壁纸文件路径无效。");
            if (width < 1 || height < 1 || width > 32768 || height > 32768) throw new ArgumentException("壁纸窗口尺寸无效。");
            return "-control openWallpaper -file \"" + file + "\" -playInWindow " + WindowName(window) +
                " -width " + width + " -height " + height + " -x " + x + " -y " + y + " -borderless -activate";
        }
        public static string Close(string window) {
            return "-control closeWallpaper -location " + WindowName(window);
        }
    }
}

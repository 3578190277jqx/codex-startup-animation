using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace CodexStartup
{
    public class AssetInfo
    {
        public string Title { get; set; }
        public string Kind { get; set; }
        public string SourcePath { get; set; }
        public string ContentPath { get; set; }
        public string PreviewPath { get; set; }
    }

    public static class AssetImporter
    {
        private const int MetadataLimit = 1024 * 1024;

        public static AssetInfo Import(string path)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(path)) throw new InvalidDataException("请选择动画文件或 Wallpaper Engine 项目文件夹。");
                string source = Path.GetFullPath(path.Trim());
                if (Directory.Exists(source)) source = Path.Combine(source, "project.json");
                if (!File.Exists(source)) throw new InvalidDataException("找不到所选文件，请检查文件是否已移动或删除。");
                if (String.Equals(Path.GetFileName(source), "project.json", StringComparison.OrdinalIgnoreCase))
                    return ImportProject(source);
                string kind = KindForFile(source);
                if (kind == null) throw new InvalidDataException("不支持此文件。请选择 MP4、WebM、MKV、MOV、GIF、PNG、JPG 或 Wallpaper Engine 的 project.json。");
                return new AssetInfo { Title = Path.GetFileNameWithoutExtension(source), Kind = kind, SourcePath = source, ContentPath = source,
                    PreviewPath = kind == "image" || kind == "gif" ? source : null };
            }
            catch (InvalidDataException) { throw; }
            catch (Exception e)
            {
                if (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException || e is System.Security.SecurityException)
                    throw new InvalidDataException("无法读取所选动画：" + e.Message, e);
                throw;
            }
        }

        private static AssetInfo ImportProject(string source)
        {
            if (new FileInfo(source).Length > MetadataLimit) throw new InvalidDataException("项目说明文件过大（最多 1 MB）。");
            Dictionary<string, object> project;
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = MetadataLimit, RecursionLimit = 64 };
                project = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(source, Encoding.UTF8));
            }
            catch (Exception e)
            {
                if (e is ArgumentException || e is InvalidOperationException)
                    throw new InvalidDataException("project.json 格式无效，无法导入此项目。", e);
                throw;
            }
            if (project == null) throw new InvalidDataException("project.json 未包含有效项目信息。");
            string kind = GetString(project, "type").Trim().ToLowerInvariant();
            if (kind != "video" && kind != "scene" && kind != "web" && kind != "image" && kind != "gif")
                throw new InvalidDataException("不支持此 Wallpaper Engine 项目类型。可导入视频、场景、网页或图片；不支持应用程序项目。");

            string folder = Path.GetDirectoryName(source);
            string file = GetString(project, "file");
            string content = String.IsNullOrWhiteSpace(file) ? null : ResolveProjectPath(folder, file);
            if (content != null && String.Equals(Path.GetExtension(content), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("不支持导入可执行应用程序。");
            if (kind == "scene")
            {
                if (content != null && !String.Equals(Path.GetExtension(content), ".json", StringComparison.OrdinalIgnoreCase) &&
                    !String.Equals(Path.GetExtension(content), ".pkg", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("场景项目应引用 JSON 或 PKG 场景文件。");
                if (content == null || !File.Exists(content))
                {
                    if (!File.Exists(Path.Combine(folder, "scene.pkg")))
                        throw new InvalidDataException("场景文件缺失：未找到场景文件或 scene.pkg。");
                    // Workshop scene.json often lives inside scene.pkg. The engine opens project.json.
                    content = null;
                }
            }
            else
            {
                if (content == null || !File.Exists(content)) throw new InvalidDataException("项目引用的媒体文件不存在，请先在 Steam 中完整下载壁纸。");
                if (kind == "web")
                {
                    string extension = Path.GetExtension(content);
                    if (!String.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase) && !String.Equals(extension, ".htm", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("网页壁纸必须引用 HTML 文件。");
                }
                else if (KindForFile(content) != kind)
                    throw new InvalidDataException("项目媒体格式与项目类型不匹配，或该媒体格式不受支持。");
            }

            string previewValue = GetString(project, "preview");
            string preview = String.IsNullOrWhiteSpace(previewValue) ? null : ResolveProjectPath(folder, previewValue);
            if (preview != null && !File.Exists(preview)) preview = null;
            string title = GetString(project, "title").Trim();
            return new AssetInfo { Title = title.Length == 0 ? new DirectoryInfo(folder).Name : title,
                Kind = kind, SourcePath = source, ContentPath = content, PreviewPath = preview };
        }

        private static string GetString(Dictionary<string, object> values, string key)
        {
            object value;
            return values.TryGetValue(key, out value) && value is string ? (string)value : String.Empty;
        }

        private static string ResolveProjectPath(string folder, string reference)
        {
            if (Path.IsPathRooted(reference) || reference.IndexOf(':') >= 0)
                throw new InvalidDataException("项目中的文件路径必须位于该项目文件夹内。");
            string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string resolved = Path.GetFullPath(Path.Combine(root, reference));
            if (!resolved.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("项目引用了文件夹以外的文件，无法导入。");
            return resolved;
        }

        private static string KindForFile(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".mp4": case ".webm": case ".mkv": case ".mov": return "video";
                case ".gif": return "gif";
                case ".png": case ".jpg": case ".jpeg": return "image";
                default: return null;
            }
        }
    }

    public static class WallpaperDiscovery
    {
        public static string FindEngineExecutable()
        {
            foreach (string library in FindSteamLibraries())
            {
                string folder = Path.Combine(library, "steamapps", "common", "wallpaper_engine");
                foreach (string name in new[] { "wallpaper64.exe", "wallpaper32.exe" })
                {
                    string path = Path.Combine(folder, name);
                    if (File.Exists(path)) return path;
                }
            }
            return null;
        }

        public static List<string> FindWorkshopFolders()
        {
            List<string> result = new List<string>();
            foreach (string library in FindSteamLibraries())
            {
                string folder = Path.Combine(library, "steamapps", "workshop", "content", "431960");
                if (Directory.Exists(folder)) result.Add(folder);
            }
            return result;
        }

        public static List<AssetInfo> Discover()
        {
            List<AssetInfo> result = new List<AssetInfo>();
            foreach (string workshop in FindWorkshopFolders())
            {
                string[] directories;
                try { directories = Directory.GetDirectories(workshop); }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                foreach (string directory in directories)
                {
                    string project = Path.Combine(directory, "project.json");
                    if (!File.Exists(project)) continue;
                    try { result.Add(AssetImporter.Import(project)); }
                    catch (InvalidDataException) { }
                }
            }
            result.Sort(delegate(AssetInfo first, AssetInfo second) {
                int order = StringComparer.CurrentCultureIgnoreCase.Compare(first.Title, second.Title);
                return order != 0 ? order : StringComparer.OrdinalIgnoreCase.Compare(first.SourcePath, second.SourcePath);
            });
            return result;
        }

        private static List<string> FindSteamLibraries()
        {
            List<string> roots = new List<string>();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null)
                    {
                        AddExisting(roots, key.GetValue("SteamPath") as string);
                        string executable = key.GetValue("SteamExe") as string;
                        if (!String.IsNullOrWhiteSpace(executable)) AddExisting(roots, Path.GetDirectoryName(executable));
                    }
                }
            }
            catch (Exception e)
            {
                if (!(e is System.Security.SecurityException) && !(e is UnauthorizedAccessException) && !(e is IOException) && !(e is ArgumentException)) throw;
            }
            AddExisting(roots, @"D:\steam");
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!String.IsNullOrEmpty(programFiles)) AddExisting(roots, Path.Combine(programFiles, "Steam"));
            List<string> libraries = new List<string>(roots);
            foreach (string root in roots)
            {
                string config = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                try
                {
                    if (!File.Exists(config) || new FileInfo(config).Length > 4 * 1024 * 1024) continue;
                    string contents = File.ReadAllText(config);
                    foreach (Match match in Regex.Matches(contents, "\"(?:path|[0-9]+)\"\\s*\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.IgnoreCase))
                    {
                        string path = match.Groups[1].Value.Replace(@"\\", @"\").Replace("\\\"", "\"");
                        if (Path.IsPathRooted(path)) AddExisting(libraries, path);
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (ArgumentException) { }
            }
            return libraries;
        }

        private static void AddExisting(List<string> paths, string path)
        {
            if (String.IsNullOrWhiteSpace(path)) return;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (!Directory.Exists(full)) return;
                if (!paths.Exists(delegate(string candidate) { return String.Equals(candidate, full, StringComparison.OrdinalIgnoreCase); })) paths.Add(full);
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (IOException) { }
        }
    }

    public class ScreenKeyframe
    {
        public double t { get; set; }
        public double[] rect { get; set; }
    }

    public class LauncherSettings
    {
        public string AssetPath { get; set; }
        public string StartupRenderer { get; set; }
        public double DurationSeconds { get; set; }
        public bool Muted { get; set; }
        public bool Fullscreen { get; set; }
        public string EnginePath { get; set; }
        public List<string> ImportedPaths { get; set; }
        public double? RevealWaitSeconds { get; set; }
        public double? RevealStartSeconds { get; set; }
        public double? RevealEndSeconds { get; set; }
        public List<ScreenKeyframe> ScreenKeyframes { get; set; }
        public string RevealEasing { get; set; }
        public double? RevealFadeOutSeconds { get; set; }
        public double? RevealContentStartSeconds { get; set; }
        public double? RevealFlashSeconds { get; set; }
        public double? RevealSweepStartSeconds { get; set; }
        public double? RevealSweepEndSeconds { get; set; }

        public LauncherSettings()
        {
            AssetPath = String.Empty;
            DurationSeconds = 3;
            Muted = true;
            Fullscreen = false;
            EnginePath = String.Empty;
            ImportedPaths = new List<string>();
        }
    }

    public static class SettingsStore
    {
        public static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexStartup", "settings.json"); }
        }

        public static LauncherSettings Load()
        {
            try
            {
                if (!File.Exists(FilePath) || new FileInfo(FilePath).Length > 1024 * 1024) return new LauncherSettings();
                JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = 1024 * 1024, RecursionLimit = 32 };
                return Normalize(serializer.Deserialize<LauncherSettings>(File.ReadAllText(FilePath, Encoding.UTF8)));
            }
            catch (Exception e)
            {
                if (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException || e is System.Security.SecurityException)
                    return new LauncherSettings();
                throw;
            }
        }

        public static void Save(LauncherSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            LauncherSettings normalized = Normalize(settings);
            string destination = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, new JavaScriptSerializer().Serialize(normalized), new UTF8Encoding(false));
                if (File.Exists(destination)) File.Replace(temporary, destination, null);
                else File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static LauncherSettings Normalize(LauncherSettings settings)
        {
            if (settings == null) settings = new LauncherSettings();
            double duration = settings.DurationSeconds;
            if (Double.IsNaN(duration) || Double.IsInfinity(duration)) duration = 3;
            return new LauncherSettings { AssetPath = settings.AssetPath ?? String.Empty, DurationSeconds = Math.Max(1, Math.Min(20, duration)),
                StartupRenderer = String.Equals(settings.StartupRenderer,"dragon",StringComparison.OrdinalIgnoreCase)?"dragon":null,
                Muted = settings.Muted, Fullscreen = settings.Fullscreen, EnginePath = settings.EnginePath ?? String.Empty,
                ImportedPaths = settings.ImportedPaths == null ? new List<string>() : settings.ImportedPaths.GetRange(0, Math.Min(1000, settings.ImportedPaths.Count)),
                RevealWaitSeconds = settings.RevealWaitSeconds, RevealStartSeconds = settings.RevealStartSeconds,
                RevealEndSeconds = settings.RevealEndSeconds, ScreenKeyframes = settings.ScreenKeyframes,
                RevealEasing = String.Equals(settings.RevealEasing,"cubic",StringComparison.OrdinalIgnoreCase)?"cubic":"expo",
                RevealFadeOutSeconds = SafeSeconds(settings.RevealFadeOutSeconds,2),
                RevealContentStartSeconds = SafeSeconds(settings.RevealContentStartSeconds,60),
                RevealFlashSeconds = SafeSeconds(settings.RevealFlashSeconds,0.2),
                RevealSweepStartSeconds = SafeSeconds(settings.RevealSweepStartSeconds,60),
                RevealSweepEndSeconds = SafeSeconds(settings.RevealSweepEndSeconds,60) };
        }
        private static double? SafeSeconds(double? value,double max) {
            return !value.HasValue?(double?)null:(Double.IsNaN(value.Value)||Double.IsInfinity(value.Value)?0:Math.Max(0,Math.Min(max,value.Value)));
        }
    }
}

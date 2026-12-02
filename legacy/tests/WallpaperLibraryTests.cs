using System;
using System.IO;
using CodexStartup;

internal static class WallpaperLibraryTests
{
    private static string root;
    private static int failures;

    public static int Main()
    {
        root = Path.Combine(Path.GetTempPath(), "CodexStartup-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Run("uppercase packed Scene is importable", delegate {
                string folder = MakeProject("packed", "{\"title\":\"Packed scene\",\"type\":\"Scene\",\"file\":\"scene.json\",\"preview\":\"preview.jpg\"}");
                File.WriteAllText(Path.Combine(folder, "scene.pkg"), "packed");
                File.WriteAllText(Path.Combine(folder, "preview.jpg"), "preview");
                AssetInfo asset = AssetImporter.Import(folder);
                Equal("scene", asset.Kind);
                Equal("Packed scene", asset.Title);
                Equal(Path.Combine(folder, "project.json"), asset.SourcePath);
                Equal(Path.Combine(folder, "preview.jpg"), asset.PreviewPath);
                Check(asset.ContentPath == null || !File.Exists(asset.ContentPath), "Missing scene.json must not claim to be an existing media file.");
            });
            Run("parent traversal is rejected", delegate {
                File.WriteAllText(Path.Combine(root, "outside.mp4"), "outside");
                string folder = MakeProject("traversal", "{\"type\":\"video\",\"file\":\"../outside.mp4\"}");
                Reject(delegate { AssetImporter.Import(folder); });
            });
            Run("preview traversal is rejected", delegate {
                File.WriteAllText(Path.Combine(root, "outside.jpg"), "outside");
                string folder = MakeProject("preview-traversal", "{\"type\":\"video\",\"file\":\"clip.mp4\",\"preview\":\"../outside.jpg\"}");
                File.WriteAllText(Path.Combine(folder, "clip.mp4"), "video");
                Reject(delegate { AssetImporter.Import(folder); });
            });
            Run("project video resolves the nested media file", delegate {
                string folder = MakeProject("video", "{\"title\":\"Video title\",\"type\":\"Video\",\"file\":\"media/clip.webm\"}");
                Directory.CreateDirectory(Path.Combine(folder, "media"));
                string media = Path.Combine(folder, "media", "clip.webm");
                File.WriteAllText(media, "video");
                AssetInfo asset = AssetImporter.Import(Path.Combine(folder, "project.json"));
                Equal("video", asset.Kind);
                Equal(media, asset.ContentPath);
                Equal("Video title", asset.Title);
            });
            Run("application projects are rejected", delegate {
                string folder = MakeProject("application", "{\"type\":\"application\",\"file\":\"wallpaper.exe\"}");
                File.WriteAllText(Path.Combine(folder, "wallpaper.exe"), "app");
                Reject(delegate { AssetImporter.Import(folder); });
            });
            Run("missing video media gives a data error", delegate {
                string folder = MakeProject("missing", "{\"type\":\"video\",\"file\":\"missing.mp4\"}");
                Reject(delegate { AssetImporter.Import(folder); });
            });
            Run("oversize project metadata is rejected", delegate {
                string folder = MakeProject("oversize", new string(' ', 1024 * 1024 + 1));
                Reject(delegate { AssetImporter.Import(folder); });
            });
            Run("a plain GIF preserves filename and kind", delegate {
                string file = Path.Combine(root, "My animation.GIF");
                File.WriteAllText(file, "gif");
                AssetInfo asset = AssetImporter.Import(file);
                Equal("gif", asset.Kind);
                Equal("My animation", asset.Title);
                Equal(file, asset.ContentPath);
            });
        }
        finally
        {
            if (root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
                Directory.Delete(root, true);
        }
        Console.WriteLine(failures == 0 ? "All 8 importer tests passed." : failures + " importer tests failed.");
        return failures == 0 ? 0 : 1;
    }

    private static string MakeProject(string name, string json)
    {
        string folder = Path.Combine(root, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "project.json"), json);
        return folder;
    }

    private static void Run(string name, Action test)
    {
        try { test(); Console.WriteLine("PASS " + name); }
        catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + ": " + e.Message); }
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException e) { Check(!String.IsNullOrWhiteSpace(e.Message), "Error should explain why import failed."); return; }
        throw new Exception("Expected InvalidDataException.");
    }

    private static void Equal(string expected, string actual)
    {
        Check(String.Equals(expected, actual, StringComparison.Ordinal), "Expected '" + expected + "', got '" + actual + "'.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}

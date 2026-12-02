using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace CodexStartup
{
    public sealed class SettingsWindow : Window
    {
        private readonly ListBox library = new ListBox();
        private readonly List<AssetInfo> assets = new List<AssetInfo>();
        private readonly TextBlock countLabel = Label("壁纸库", 13, "#C9C9C3");
        private readonly TextBlock detailTitle = Label("Codex · 内置动画", 19, "#F5F5F2");
        private readonly TextBlock detailKind = Label("内置动画", 12, "#B0B0AA");
        private readonly TextBlock sourceLabel = Label("", 11, "#A3A39E");
        private readonly Grid previewContent = new Grid();
        private readonly Slider duration = new Slider();
        private readonly TextBlock durationLabel = Label("3.0 秒", 13, "#EEEEEA");
        private readonly CheckBox fullscreen = new CheckBox();
        private readonly CheckBox videoMuted = new CheckBox();
        private readonly CheckBox originalEntry = new CheckBox();
        private readonly TextBlock engineLabel = Label("正在查找 Wallpaper Engine…", 12, "#B0B0AA");
        private readonly TextBlock status = Label("可导入文件，或直接拖放到此窗口。", 12, "#B0B0AA");
        private readonly Button previewButton;
        private readonly Button applyButton;
        private readonly TextBox searchBox = new TextBox();
        private readonly Dictionary<string, Button> filters = new Dictionary<string, Button>();
        private string typeFilter = "all";
        private LauncherSettings loadedSettings;
        private string enginePath = "";
        private bool initialized;

        public SettingsWindow()
        {
            Title = "Codex 启动画面";
            Width = 1160;
            Height = 780;
            MinWidth = 960;
            MinHeight = 690;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Brush("#181818");
            Foreground = Brush("#F5F5F2");
            FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            FontSize = 13;
            AllowDrop = true;
            Resources.Add(typeof(Button), ButtonStyle());
            Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), ScrollStyle());

            Grid shell = new Grid { Margin = new Thickness(24, 20, 24, 18), Background=Brush("#181818") };
            shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Content = shell;

            StackPanel heading = new StackPanel();
            heading.Children.Add(Label("启动画面", 27, "#F5F5F2"));
            TextBlock introduction = Label("你喜欢的壁纸，就在 Codex 里。", 13, "#B0B0AA");
            introduction.Margin = new Thickness(0, 5, 0, 15);
            heading.Children.Add(introduction);
            WrapPanel toolbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 16) };
            toolbar.Children.Add(ActionButton("导入文件", delegate { ImportFile(); }));
            toolbar.Children.Add(ActionButton("导入壁纸文件夹", delegate { ImportFolder(); }));
            toolbar.Children.Add(ActionButton("刷新壁纸库", delegate { RefreshLibrary(SelectedPath(), true); }));
            heading.Children.Add(toolbar);
            shell.Children.Add(heading);

            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330) });
            Grid.SetRow(body, 1);
            shell.Children.Add(body);

            Grid libraryArea = new Grid();
            libraryArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            libraryArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            libraryArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            countLabel.Margin = new Thickness(0, 0, 0, 9);
            libraryArea.Children.Add(countLabel);
            Grid browsing = new Grid { Margin = new Thickness(0, 0, 10, 14) };
            browsing.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            browsing.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid search = new Grid();
            searchBox.Background = Brush("#212121");searchBox.Foreground=Brush("#F5F5F2");searchBox.BorderBrush=Brush("#353535");searchBox.BorderThickness=new Thickness(1);searchBox.Padding=new Thickness(10,7,10,7);searchBox.CaretBrush=Brush("#F5F5F2");searchBox.VerticalContentAlignment=VerticalAlignment.Center;
            System.Windows.Automation.AutomationProperties.SetName(searchBox,"搜索壁纸");
            search.Children.Add(searchBox);
            TextBlock placeholder=Label("搜索壁纸",12,"#AAAAA6");placeholder.Margin=new Thickness(11,0,0,0);placeholder.VerticalAlignment=VerticalAlignment.Center;placeholder.IsHitTestVisible=false;search.Children.Add(placeholder);
            searchBox.TextChanged+=delegate{placeholder.Visibility=String.IsNullOrEmpty(searchBox.Text)?Visibility.Visible:Visibility.Collapsed;if(initialized)RebuildList(SelectedPath());};
            browsing.Children.Add(search);
            WrapPanel kinds=new WrapPanel{Margin=new Thickness(10,0,0,0)};
            kinds.Children.Add(FilterButton("全部","all"));kinds.Children.Add(FilterButton("视频","video"));kinds.Children.Add(FilterButton("场景","scene"));kinds.Children.Add(FilterButton("动图","gif"));
            Grid.SetColumn(kinds,1);browsing.Children.Add(kinds);Grid.SetRow(browsing,1);libraryArea.Children.Add(browsing);
            library.Background = Brush("#181818");
            library.BorderThickness = new Thickness(0);
            library.Padding = new Thickness(0, 0, 4, 0);
            library.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            library.ItemContainerStyle = ItemStyle();
            library.ItemsPanel = (ItemsPanelTemplate)XamlReader.Parse("<ItemsPanelTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><WrapPanel IsItemsHost='True'/></ItemsPanelTemplate>");
            ScrollViewer.SetHorizontalScrollBarVisibility(library, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(library, ScrollBarVisibility.Auto);
            System.Windows.Automation.AutomationProperties.SetName(library, "启动动画壁纸库");
            library.SelectionChanged += delegate { ShowSelection(); };
            Grid.SetRow(library, 2);
            libraryArea.Children.Add(library);
            body.Children.Add(libraryArea);

            ScrollViewer detailScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 5, 0)
            };
            Grid.SetColumn(detailScroll, 2);
            body.Children.Add(detailScroll);
            StackPanel details = new StackPanel();
            detailScroll.Content = details;
            Border previewFrame = new Border
            {
                Height = 184, Background = Brush("#181818"), BorderBrush = Brush("#393939"),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                Child = previewContent, ClipToBounds = true
            };
            details.Children.Add(previewFrame);
            detailTitle.TextWrapping = TextWrapping.Wrap;
            detailTitle.Margin = new Thickness(0, 13, 0, 3);
            details.Children.Add(detailTitle);
            details.Children.Add(detailKind);
            sourceLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            sourceLabel.Margin = new Thickness(0, 5, 0, 15);
            details.Children.Add(sourceLabel);

            DockPanel durationHeading = new DockPanel();
            DockPanel.SetDock(durationLabel, Dock.Right);
            durationHeading.Children.Add(durationLabel);
            durationHeading.Children.Add(Label("素材预览时长", 13, "#C9C9C3"));
            details.Children.Add(durationHeading);
            duration.Minimum = 1;
            duration.Maximum = 20;
            duration.Value = 3;
            duration.TickFrequency = 0.5;
            duration.SmallChange = 0.5;
            duration.LargeChange = 1;
            duration.IsSnapToTickEnabled = true;
            duration.Margin = new Thickness(0, 8, 0, 12);
            duration.ToolTip = "1 到 20 秒；方向键可调整时长";
            System.Windows.Automation.AutomationProperties.SetName(duration, "素材预览时长（秒）");
            duration.ValueChanged += delegate { durationLabel.Text = duration.Value.ToString("0.0", CultureInfo.InvariantCulture) + " 秒"; };
            details.Children.Add(duration);

            fullscreen.Content = "素材预览全屏";
            fullscreen.Foreground = Brush("#D5D5CF");
            fullscreen.Margin = new Thickness(0, 0, 0, 5);
            fullscreen.ToolTip = "关闭时使用 960 × 600 的窗口播放自定义动画";
            details.Children.Add(fullscreen);
            videoMuted.Content="视频静音";videoMuted.Foreground=Brush("#D5D5CF");videoMuted.Margin=new Thickness(0,4,0,6);details.Children.Add(videoMuted);
            TextBlock windowHint = Label("加载完成后自动进入 Codex，按 Esc 可跳过。上方选项只控制预览。", 11, "#A3A39E");
            windowHint.ToolTip="正式启动使用界面就绪检测，最长显示 12 秒。";
            windowHint.TextWrapping = TextWrapping.Wrap;
            windowHint.Margin = new Thickness(0, 0, 0, 14);
            details.Children.Add(windowHint);

            Border divider = new Border { Height = 1, Background = Brush("#353535"), Margin = new Thickness(0, 0, 0, 12) };
            details.Children.Add(divider);
            originalEntry.Content="接入原来的 Codex 入口";originalEntry.Foreground=Brush("#D5D5CF");originalEntry.Margin=new Thickness(0,0,0,8);originalEntry.ToolTip="后台仅监听原版 Codex 新窗口，让任务栏与开始菜单入口也能播放动画；随 Windows 登录启动，可取消勾选后应用以关闭。";details.Children.Add(originalEntry);
            engineLabel.TextWrapping = TextWrapping.Wrap;
            details.Children.Add(engineLabel);
            Button locateEngine = ActionButton("定位 Wallpaper Engine", delegate { LocateEngine(); });
            locateEngine.HorizontalAlignment = HorizontalAlignment.Left;
            locateEngine.Margin = new Thickness(0, 8, 0, 9);
            details.Children.Add(locateEngine);
            TextBlock soundNote = Label("MP4 / WebM 使用内置播放器；仅 Steam 场景和网页需要 Wallpaper Engine。", 11, "#A3A39E");
            soundNote.TextWrapping = TextWrapping.Wrap;
            details.Children.Add(soundNote);

            Grid footer = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel messages = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            status.TextWrapping = TextWrapping.Wrap;
            messages.Children.Add(status);
            TextBlock keepFiles = Label("导入只引用原文件，请保留文件与壁纸项目文件夹。", 11, "#A3A39E");
            keepFiles.TextWrapping = TextWrapping.Wrap;
            keepFiles.Margin = new Thickness(0, 5, 0, 0);
            messages.Children.Add(keepFiles);
            footer.Children.Add(messages);
            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            previewButton = ActionButton("预览启动效果", delegate { Preview(); });
            actions.Children.Add(previewButton);
            Button save = applyButton = ActionButton("应用到启动画面", delegate { Save(); });
            save.Background = Brush("#F1F1EB");
            save.Foreground = Brush("#202020");
            save.BorderBrush = Brush("#F5F5F2");
            save.Margin = new Thickness(0);
            actions.Children.Add(save);
            Grid.SetColumn(actions, 1);
            footer.Children.Add(actions);
            Grid.SetRow(footer, 2);
            shell.Children.Add(footer);

            Loaded += delegate { Initialize(); };
            SourceInitialized += delegate { NativeWindowTheme.Apply(this); };
            PreviewDragOver += delegate(object sender, DragEventArgs e)
            {
                e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            Drop += OnFilesDropped;
            RoutedCommand saveCommand = new RoutedCommand();
            CommandBindings.Add(new CommandBinding(saveCommand, delegate { Save(); }));
            InputBindings.Add(new KeyBinding(saveCommand, Key.S, ModifierKeys.Control));
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            string loadError = null;
            try { loadedSettings = SettingsStore.Load(); }
            catch (Exception ex) { loadError = "设置未能读取，已显示默认值。" + ex.Message; }
            if (loadedSettings == null) loadedSettings = new LauncherSettings { DurationSeconds = 3, Muted = true };
            double seconds = loadedSettings.DurationSeconds;
            duration.Value = Double.IsNaN(seconds) || Double.IsInfinity(seconds) || seconds <= 0 ? 3 : Math.Max(1, Math.Min(20, seconds));
            fullscreen.IsChecked = loadedSettings.Fullscreen;
            videoMuted.IsChecked=loadedSettings.Muted;originalEntry.IsChecked=OriginalIntegration.Enabled;
            enginePath = loadedSettings.EnginePath ?? "";
            if (!ValidEngine(enginePath))
            {
                try { enginePath = WallpaperDiscovery.FindEngineExecutable() ?? ""; }
                catch { enginePath = ""; }
            }
            UpdateEngineLabel();
            if (loadedSettings.ImportedPaths != null) foreach (string path in loadedSettings.ImportedPaths)
            {
                try { AddUnique(AssetImporter.Import(path)); }
                catch (InvalidDataException) { }
            }
            RefreshLibrary(loadedSettings.AssetPath ?? "", false);
            if (loadError != null) ShowStatus(loadError, true);
        }

        private void RefreshLibrary(string selectedPath, bool report)
        {
            List<AssetInfo> previous = new List<AssetInfo>(assets);
            assets.Clear();
            assets.Add(new AssetInfo { Title = "Codex · 内置动画", Kind = "builtin", SourcePath = "", ContentPath = "", PreviewPath = "" });
            string issue = null;
            try
            {
                List<AssetInfo> discovered = WallpaperDiscovery.Discover();
                if (discovered != null) foreach (AssetInfo item in discovered) AddUnique(item);
            }
            catch (Exception ex) { issue = "壁纸库读取失败。" + ex.Message; }
            foreach (AssetInfo item in previous) AddUnique(item);
            if (!String.IsNullOrWhiteSpace(selectedPath) && FindAsset(selectedPath) == null)
            {
                try { AddUnique(AssetImporter.Import(selectedPath)); }
                catch (Exception ex) { issue = "上次选择的动画无法读取，请重新导入。" + ex.Message; }
            }
            RebuildList(selectedPath);
            if (issue != null) ShowStatus(issue, true);
            else if (report) ShowStatus("壁纸库已刷新，找到 " + (assets.Count - 1) + " 个自定义项目。", false);
        }

        private void RebuildList(string selectedPath)
        {
            library.Items.Clear();
            ListBoxItem selected = null;
            foreach (AssetInfo asset in assets)
            {
                string query=searchBox.Text.Trim();
                if(typeFilter!="all" && !String.Equals(asset.Kind,typeFilter,StringComparison.OrdinalIgnoreCase))continue;
                if(query.Length>0 && (asset.Title??"").IndexOf(query,StringComparison.OrdinalIgnoreCase)<0 && KindLabel(asset).IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
                StackPanel row = new StackPanel();
                Border thumb = new Border { Height = 110, Background = Brush("#191919"), CornerRadius = new CornerRadius(5), ClipToBounds = true };
                ImageSource image = IsBuiltin(asset)?BuiltinThumbnail(400):ReadThumbnail(asset.PreviewPath, 400);
                if (image != null) thumb.Child = new Image { Source = image, Stretch = Stretch.UniformToFill };
                else thumb.Child = new TextBlock
                {
                    Text = IsBuiltin(asset) ? ">_" : ShortKind(asset.Kind), FontSize = IsBuiltin(asset) ? 27 : 16,
                    Foreground = Brush("#D5D5CF"), FontFamily = new FontFamily("Segoe UI Semibold"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                };
                row.Children.Add(thumb);
                StackPanel text = new StackPanel { Margin = new Thickness(2, 9, 2, 0) };
                TextBlock title = Label(asset.Title ?? "未命名壁纸", 13, "#EEEEEA");
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                title.ToolTip = asset.Title;
                text.Children.Add(title);
                TextBlock kind = Label(KindLabel(asset), 11, "#B0B0AA");
                kind.Margin = new Thickness(0, 4, 0, 0);
                text.Children.Add(kind);
                row.Children.Add(text);
                ListBoxItem item = new ListBoxItem { Width=214, Height=178, Content = row, Tag = asset, ToolTip = IsBuiltin(asset) ? "粒子聚合 · 终端标识" : asset.SourcePath };
                System.Windows.Automation.AutomationProperties.SetName(item, (asset.Title ?? "未命名壁纸") + "，" + KindLabel(asset));
                library.Items.Add(item);
                if (String.Equals(asset.SourcePath ?? "", selectedPath ?? "", StringComparison.OrdinalIgnoreCase)) selected = item;
            }
            countLabel.Text = "壁纸库   " + library.Items.Count + " / " + assets.Count;
            library.SelectedItem = selected ?? (library.Items.Count > 0 ? library.Items[0] : null);
            if (library.SelectedItem != null) library.ScrollIntoView(library.SelectedItem);
        }

        private void ShowSelection()
        {
            AssetInfo asset = SelectedAsset();
            if(previewButton!=null)previewButton.IsEnabled=asset!=null;
            if(applyButton!=null)applyButton.IsEnabled=asset!=null;
            if (asset == null){previewContent.Children.Clear();detailTitle.Text="没有匹配的壁纸";detailKind.Text="试试其他名称，或选择“全部”。";sourceLabel.Text="";return;}
            detailTitle.Text = asset.Title ?? "未命名壁纸";
            detailKind.Text = KindLabel(asset);
            if(DragonStartup.IsReferenceAsset(asset.SourcePath))detailKind.Text="龙娘预设 · 完整动画接入实时窗口 · 按窗口边框与可用屏幕自动缩放";
            sourceLabel.Text = IsBuiltin(asset) ? "粒子聚合成标识，随后平滑进入工作空间。" : asset.SourcePath;
            sourceLabel.ToolTip = sourceLabel.Text;
            previewContent.Children.Clear();
            ImageSource image = IsBuiltin(asset)?BuiltinThumbnail(720):ReadThumbnail(asset.PreviewPath, 720);
            if (image != null) previewContent.Children.Add(new Image { Source = image, Stretch = Stretch.UniformToFill });
            else
            {
                StackPanel fallback = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                TextBlock symbol = Label(IsBuiltin(asset) ? ">_" : ShortKind(asset.Kind), 40, "#F5F5F2");
                symbol.HorizontalAlignment = HorizontalAlignment.Center;
                fallback.Children.Add(symbol);
                TextBlock caption = Label(IsBuiltin(asset) ? "Codex" : "点击下方预览素材", 14, "#B0B0AA");
                caption.HorizontalAlignment = HorizontalAlignment.Center;
                caption.Margin = new Thickness(0, 8, 0, 0);
                fallback.Children.Add(caption);
                previewContent.Children.Add(fallback);
            }
        }

        private Button FilterButton(string text,string kind){
            Button button=ActionButton(text,delegate{
                typeFilter=kind;foreach(var pair in filters){pair.Value.Background=Brush(pair.Key==kind?"#454545":"#212121");pair.Value.BorderBrush=Brush(pair.Key==kind?"#777773":"#353535");}
                RebuildList(SelectedPath());
            });
            button.Padding=new Thickness(8,6,8,6);button.MinHeight=32;button.Margin=new Thickness(0,0,4,0);button.Background=Brush(kind=="all"?"#454545":"#212121");filters.Add(kind,button);return button;
        }

        private static ImageSource BuiltinThumbnail(int width){
            using(var bitmap=new System.Drawing.Bitmap(width,width*9/16)){
                using(var graphics=System.Drawing.Graphics.FromImage(bitmap))StartupArtwork.Paint(graphics,new System.Drawing.Rectangle(0,0,bitmap.Width,bitmap.Height),2.6,true);
                using(var memory=new MemoryStream()){
                    bitmap.Save(memory,System.Drawing.Imaging.ImageFormat.Png);memory.Position=0;
                    var source=new BitmapImage();source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;source.StreamSource=memory;source.EndInit();source.Freeze();return source;
                }
            }
        }

        private void ImportFile()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "导入启动动画或 Wallpaper Engine 项目", CheckFileExists = true, Multiselect = true,
                Filter = "支持的动画与壁纸|*.mp4;*.webm;*.mkv;*.mov;*.gif;*.png;*.jpg;*.jpeg;project.json|视频文件|*.mp4;*.webm;*.mkv;*.mov|图片与 GIF|*.gif;*.png;*.jpg;*.jpeg|Wallpaper Engine 项目|project.json"
            };
            if (dialog.ShowDialog(this) == true) ImportPaths(dialog.FileNames);
        }

        private void ImportFolder()
        {
            using (Forms.FolderBrowserDialog dialog = new Forms.FolderBrowserDialog())
            {
                dialog.Description = "选择包含 project.json 的 Wallpaper Engine 壁纸文件夹";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog(new NativeOwner(new WindowInteropHelper(this).Handle)) == Forms.DialogResult.OK)
                    ImportPaths(new string[] { dialog.SelectedPath });
            }
        }

        private void OnFilesDropped(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null) ImportPaths(paths);
            e.Handled = true;
        }

        private void ImportPaths(string[] paths)
        {
            int imported = 0;
            string lastPath = SelectedPath();
            string error = null;
            foreach (string path in paths)
            {
                try
                {
                    AssetInfo asset = AssetImporter.Import(path);
                    if (asset == null) throw new InvalidOperationException("无法识别这个文件。");
                    AddUnique(asset);
                    lastPath = asset.SourcePath;
                    imported++;
                }
                catch (Exception ex) { error = Path.GetFileName(path) + "：" + ex.Message; }
            }
            RebuildList(lastPath);
            if (error != null) ShowStatus((imported > 0 ? "已导入 " + imported + " 项。部分文件未能导入：" : "导入失败：") + error, true);
            else ShowStatus("已导入 " + imported + " 项。预览后点击“保存设置”应用。", false);
        }

        private void LocateEngine()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择 Wallpaper Engine 程序", CheckFileExists = true,
                Filter = "Wallpaper Engine|wallpaper64.exe;wallpaper32.exe"
            };
            if (ValidEngine(enginePath)) dialog.InitialDirectory = Path.GetDirectoryName(enginePath);
            if (dialog.ShowDialog(this) != true) return;
            if (!ValidEngine(dialog.FileName)) { ShowStatus("请选择 Wallpaper Engine 安装目录中的 wallpaper64.exe 或 wallpaper32.exe。", true); return; }
            enginePath = dialog.FileName;
            UpdateEngineLabel();
            ShowStatus("已选择 Wallpaper Engine，保存后生效。", false);
        }

        private LauncherSettings Snapshot()
        {
            AssetInfo asset = SelectedAsset();
            if (asset == null) throw new InvalidOperationException("请先选择一个启动动画。");
            if (!IsBuiltin(asset))
            {
                AssetImporter.Import(asset.SourcePath);
                string kind = (asset.Kind ?? "").ToLowerInvariant();
                if ((kind == "scene" || kind == "web") && !ValidEngine(enginePath))
                    throw new InvalidOperationException("这个动画需要 Wallpaper Engine，请先点击“定位 Wallpaper Engine”。");
            }
            List<string> importedPaths = new List<string>();
            foreach (AssetInfo item in assets) if (!IsBuiltin(item)) importedPaths.Add(item.SourcePath);
            return new LauncherSettings
            {
                AssetPath = IsBuiltin(asset) ? "" : asset.SourcePath,
                StartupRenderer = DragonStartup.IsReferenceAsset(asset.SourcePath) ? "dragon" : (SameRevealAsset(asset) ? loadedSettings.StartupRenderer : null),
                DurationSeconds = Math.Round(duration.Value * 2) / 2,
                Fullscreen = fullscreen.IsChecked == true,
                Muted = videoMuted.IsChecked != false,
                EnginePath = enginePath,
                  ImportedPaths = importedPaths,
                  RevealWaitSeconds = SameRevealAsset(asset) ? loadedSettings.RevealWaitSeconds : null,
                  RevealStartSeconds = SameRevealAsset(asset) ? loadedSettings.RevealStartSeconds : null,
                  RevealEndSeconds = SameRevealAsset(asset) ? loadedSettings.RevealEndSeconds : null,
                  ScreenKeyframes = SameRevealAsset(asset) ? loadedSettings.ScreenKeyframes : null,
                  RevealEasing = SameRevealAsset(asset) ? loadedSettings.RevealEasing : null,
                  RevealFadeOutSeconds = SameRevealAsset(asset) ? loadedSettings.RevealFadeOutSeconds : null,
                  RevealContentStartSeconds = SameRevealAsset(asset) ? loadedSettings.RevealContentStartSeconds : null,
                  RevealFlashSeconds = SameRevealAsset(asset) ? loadedSettings.RevealFlashSeconds : null,
                  RevealSweepStartSeconds = SameRevealAsset(asset) ? loadedSettings.RevealSweepStartSeconds : null,
                  RevealSweepEndSeconds = SameRevealAsset(asset) ? loadedSettings.RevealSweepEndSeconds : null
            };
        }

        private bool SameRevealAsset(AssetInfo asset)
        {
            return loadedSettings != null && String.Equals(loadedSettings.AssetPath, asset.SourcePath, StringComparison.OrdinalIgnoreCase);
        }

        private void Preview()
        {
            try
            {
                LauncherSettings snapshot = Snapshot();
                previewButton.IsEnabled = false;
                if(DragonStartup.Supports(snapshot)){DragonStartup.Run(snapshot,true);return;}
                  if(RevealStartupWindow.Supports(snapshot)){
                      RevealStartupWindow.Preview(snapshot,System.IO.Path.GetDirectoryName(typeof(SettingsWindow).Assembly.Location));
                      return;
                  }
                NativePreviewWindow player = new NativePreviewWindow(snapshot);
                player.Owner = this;
                player.ShowDialog();
            }
            catch (Exception ex) { ShowStatus("预览未能开始：" + ex.Message, true); }
            finally { previewButton.IsEnabled = true; }
        }

        private void Save()
        {
            try
            {
                LauncherSettings snapshot = Snapshot();
                SettingsStore.Save(snapshot);
                if(originalEntry.IsChecked==true)OriginalIntegration.Enable();else OriginalIntegration.Disable();
                loadedSettings = snapshot;
                ShowStatus("已应用。完整退出 Codex 后重新打开时生效。", false);
            }
            catch (Exception ex) { ShowStatus("设置未能保存：" + ex.Message, true); }
        }

        private void UpdateEngineLabel()
        {
            engineLabel.Text = ValidEngine(enginePath) ? "Wallpaper Engine 已定位（用于场景兼容模式）" : "未找到 Wallpaper Engine；视频、GIF 和内置动画仍可播放。";
            engineLabel.ToolTip = enginePath;
        }

        private static bool ValidEngine(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
            string name = Path.GetFileName(path);
            return name.Equals("wallpaper64.exe", StringComparison.OrdinalIgnoreCase) || name.Equals("wallpaper32.exe", StringComparison.OrdinalIgnoreCase);
        }

        private AssetInfo SelectedAsset() { ListBoxItem item = library.SelectedItem as ListBoxItem; return item == null ? null : item.Tag as AssetInfo; }
        private string SelectedPath() { AssetInfo asset = SelectedAsset(); return asset == null ? "" : asset.SourcePath ?? ""; }
        private static bool IsBuiltin(AssetInfo asset) { return asset == null || String.IsNullOrEmpty(asset.SourcePath); }
        private AssetInfo FindAsset(string path) { return assets.Find(delegate(AssetInfo asset) { return String.Equals(asset.SourcePath ?? "", path ?? "", StringComparison.OrdinalIgnoreCase); }); }
        private void AddUnique(AssetInfo asset) { if (asset != null && !IsBuiltin(asset) && FindAsset(asset.SourcePath) == null){if(DragonStartup.IsReferenceAsset(asset.SourcePath))asset.Title="龙娘启动动画 · Dragon Codex Boot";assets.Add(asset);} }
        private void ShowStatus(string message, bool error) { status.Text = message; status.Foreground = Brush(error ? "#FFC6BA" : "#BDD6ED"); status.ToolTip = message; }

        private static string KindLabel(AssetInfo asset)
        {
            if (IsBuiltin(asset)) return "内置动画";
            switch ((asset.Kind ?? "").ToLowerInvariant())
            {
                case "video": return "视频 · 内置播放器";
                case "scene": return "场景 · 外部引擎兼容模式";
                case "web": return "网页 · Wallpaper Engine";
                case "gif": return "GIF 动图";
                case "image": return "图片";
                default: return "自定义动画";
            }
        }

        private static string ShortKind(string kind)
        {
            switch ((kind ?? "").ToLowerInvariant())
            {
                case "video": return "▶";
                case "scene": return "场景";
                case "web": return "</>";
                case "gif": return "GIF";
                case "image": return "图片";
                default: return ">_";
            }
        }

        private static ImageSource ReadThumbnail(string path, int pixels)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = pixels;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch { return null; }
        }

        private static TextBlock Label(string text, double size, string color) { return new TextBlock { Text = text, FontSize = size, Foreground = Brush(color) }; }
        private static SolidColorBrush Brush(string color) { SolidColorBrush brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color); brush.Freeze(); return brush; }
        private static Button ActionButton(string label, RoutedEventHandler action) { Button button = new Button { Content = label, Margin = new Thickness(0, 0, 8, 0) }; button.Click += action; return button; }

        private static Style ButtonStyle()
        {
            return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type Button}'>
<Setter Property='Background' Value='#292929'/><Setter Property='Foreground' Value='#EEEEEA'/><Setter Property='BorderBrush' Value='#444444'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='13,8'/><Setter Property='MinHeight' Value='36'/><Setter Property='FontSize' Value='12'/><Setter Property='Cursor' Value='Hand'/>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type Button}'><Border x:Name='Chrome' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Chrome' Property='Opacity' Value='0.84'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='Chrome' Property='Opacity' Value='0.65'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Chrome' Property='BorderBrush' Value='#F5F5F2'/><Setter TargetName='Chrome' Property='BorderThickness' Value='2'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='Chrome' Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        }

        private static Style ScrollStyle(){
            return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ScrollBar}'>
<Setter Property='Width' Value='9'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type ScrollBar}'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True' Minimum='{TemplateBinding Minimum}' Maximum='{TemplateBinding Maximum}' Value='{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}' ViewportSize='{TemplateBinding ViewportSize}' Orientation='Vertical'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='{x:Type Thumb}'><Border x:Name='Handle' Background='#555552' Margin='1,0,1,0' CornerRadius='3'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Handle' Property='Background' Value='#85857F'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
        }

        private static Style ItemStyle()
        {
            return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ListBoxItem}'>
<Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='Background' Value='#202020'/><Setter Property='BorderBrush' Value='#343434'/><Setter Property='BorderThickness' Value='1'/><Setter Property='Padding' Value='8'/><Setter Property='Margin' Value='0,0,10,12'/>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type ListBoxItem}'><Border x:Name='Row' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Row' Property='Background' Value='#2B2B2B'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='Row' Property='Background' Value='#303030'/><Setter TargetName='Row' Property='BorderBrush' Value='#B8C8BD'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Row' Property='BorderBrush' Value='#F5F5F2'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        }

        private sealed class NativeOwner : Forms.IWin32Window
        {
            private readonly IntPtr handle;
            public NativeOwner(IntPtr handle) { this.handle = handle; }
            public IntPtr Handle { get { return handle; } }
        }
    }
}

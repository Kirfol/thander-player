using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Thander Player")]
[assembly: AssemblyDescription("Thander Player for Windows")]
[assembly: AssemblyProduct("Thander Player")]
[assembly: AssemblyCompany("shadow bird")]
[assembly: AssemblyVersion("0.4.0.0")]
[assembly: AssemblyFileVersion("0.4.0.0")]

namespace ShadowBird.Player
{
    internal static class Program
    {
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int handle);
        [DllImport("kernel32.dll")] static extern bool AttachConsole(uint processId);

        [STAThread]
        public static int Main(string[] args)
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                if (args.Length == 0)
                    return new Application().Run(new PlayerWindow(root));

                var output = GetStdHandle(-11);
                if (output == IntPtr.Zero || output == new IntPtr(-1)) AttachConsole(uint.MaxValue);
                using (var cli = Process.Start(new ProcessStartInfo {
                    FileName = Runtime(root),
                    WorkingDirectory = root,
                    Arguments = string.Join(" ", args.Select(Quote)),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }))
                {
                    var stdout = cli.StandardOutput.BaseStream.CopyToAsync(Console.OpenStandardOutput());
                    var stderr = cli.StandardError.BaseStream.CopyToAsync(Console.OpenStandardError());
                    cli.WaitForExit();
                    Task.WaitAll(stdout, stderr);
                    return cli.ExitCode;
                }
            }
            catch (Exception e)
            {
                if (args.Length == 0)
                    MessageBox.Show("Could not open Thander Player. / Не удалось открыть Thander Player.\n\n" + e.GetBaseException().Message,
                        "Thander Player", MessageBoxButton.OK, MessageBoxImage.Error);
                else
                    Console.Error.WriteLine(e.GetBaseException().Message);
                return 1;
            }
        }

        internal static string Runtime(string root)
        {
            var preferences = PortableSettings.Read(Path.Combine(root, "launcher.ini"));
            string selected = PortableSettings.Get(preferences, "runtime_file", "");
            if (selected.Length != 0) return PortableSettings.Resolve(root, selected);
            string standard = Path.Combine(root, "bin", "thander-runtime.exe");
            string beside = Path.Combine(root, "thander-runtime.exe");
            return !File.Exists(standard) && File.Exists(beside) ? beside : standard;
        }

        internal static string Quote(string value)
        {
            if (value.Length != 0 && !value.Any(c => char.IsWhiteSpace(c) || c == '"')) return value;
            var result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char c in value)
            {
                if (c == '\\') { ++slashes; continue; }
                result.Append('\\', c == '"' ? 2 * slashes + 1 : slashes).Append(c);
                slashes = 0;
            }
            return result.Append('\\', 2 * slashes).Append('"').ToString();
        }
    }

    public partial class PlayerWindow : Window
    {
        const string LegacyTitle = GameDiscovery.Executable;
        readonly string root;
        readonly DispatcherTimer poll;
        Process job;
        bool playing, closed, initializing = true, motionEnabled = true;
        bool graphicsReady;
        string uiLanguage = "ru", displayedLanguage, currentTitle;
        string savedDevice = "auto", game = "", runtime = "", resolution = "default", rate = "60";
        FrameworkElement currentPage;
        CancellationTokenSource scan;
        readonly Dictionary<GraphicsOption, (Label Label, ComboBox Input)> graphicsControls =
            new Dictionary<GraphicsOption, (Label, ComboBox)>();
        const string OptionsName = "options.ini";
        const string BindingsName = "bindings.ini";
        const string PreferencesName = "launcher.ini";

        public PlayerWindow(string packageRoot)
        {
            root = Path.GetFullPath(packageRoot);
            InitializeComponent();
            CreateGraphicsFields(PictureFields, GraphicsProfile.Picture);
            CreateGraphicsFields(ExperimentalFields, GraphicsProfile.Experimental);
            RefreshOptions();
            Navigate(LibraryPage, LibraryNav, "Библиотека", false);
            initializing = false;

            poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            poll.Tick += delegate { RefreshAvailability(); if (job != null && LogPage.IsVisible) ReadLog(); };
            Loaded += delegate {
                RefreshAvailability();
                Animate(HeroCopy);
                poll.Start();
                if (!File.Exists(game)) ScanGame(true);
            };
            Activated += delegate { RefreshOptions(); };
            Closed += delegate { closed = true; poll.Stop(); if (scan != null) scan.Cancel(); };
        }

        string Local(string path) { return Path.Combine(root, path); }
        string T(string text) { return UiText.Translate(text, uiLanguage); }

        void ApplyLanguage(string language)
        {
            uiLanguage = language == "en" ? "en" : "ru";
            if (displayedLanguage == uiLanguage) return;
            displayedLanguage = uiLanguage;
            UiText.Apply(Resources, uiLanguage);
            VersionLabel.Text = T("Версия ") + typeof(PlayerWindow).Assembly.GetName().Version.ToString(3);
            if (currentTitle != null) PageTitle.Text = T(currentTitle);
            foreach (var item in graphicsControls)
            {
                var option = item.Key;
                var (label, box) = item.Value;
                label.Content = T(option.Label);
                AutomationProperties.SetName(box, T(option.Label));
                for (int i = 0; i < option.Labels.Length; i++)
                    ((ComboBoxItem)box.Items[i]).Content = T(option.Labels[i]);
            }
            if (scan != null) ScanStatus.Text = T("Проверяю папки игр и локальные диски…");
            else ScanStatus.Visibility = Visibility.Collapsed;
            if (LogPage.IsVisible) ReadLog();
        }

        void RefreshOptions()
        {
            bool before = initializing;
            initializing = true;
            try
            {
                var options = PortableSettings.Read(Local(OptionsName));
                var preferences = PortableSettings.Read(Local(PreferencesName));
                ApplyLanguage(PortableSettings.Get(preferences, "language", "ru"));
                LanguageChoice.SelectedValue = uiLanguage;
                string path = PortableSettings.Get(preferences, "title_file", "");
                string folder = PortableSettings.Get(options, "game_dir", "");
                if (path.Length == 0 && folder.Length != 0) path = Path.Combine(folder, LegacyTitle);
                game = PortableSettings.Resolve(root, path);
                runtime = Program.Runtime(root);
                resolution = PortableSettings.Get(options, "resolution", "default");
                rate = PortableSettings.Get(options, "frame_rate", "60");
                motionEnabled = PortableSettings.Get(preferences, "animations", "on") != "off";
                var bindings = PortableSettings.Read(Local(BindingsName));
                savedDevice = PortableSettings.Get(bindings, "PromptStyle", "auto").ToLowerInvariant();
                DeviceChoice.SelectedValue = savedDevice;
                if (DeviceChoice.SelectedIndex < 0) DeviceChoice.SelectedValue = savedDevice = "auto";
                TitlePath.Text = game.Length == 0 ? "" : PortableSettings.ForStorage(root, game);
                TitlePath.ToolTip = game;
                RateChoice.SelectedValue = rate;
                ResolutionChoice.SelectedValue = resolution;
                ResolutionSummary.Text = resolution == "default" ? T("Как в игре") : resolution.Replace("x", " × ");
                RateSummary.Text = rate + " FPS";
                Motion.IsChecked = motionEnabled;
            }
            catch (Exception e)
            {
                ApplyLanguage(uiLanguage);
                game = runtime = "";
                Message(T("Не удалось прочитать параметры. ") + e.Message);
            }
            finally { initializing = before; }
            RefreshGraphics();
            RefreshAvailability();
        }

        bool RuntimeOpen()
        {
            if (runtime.Length == 0) return false;
            foreach (var item in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(runtime)))
                using (item)
                {
                    try { if (SamePath(item.MainModule.FileName, runtime)) return true; }
                    catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                }
            return false;
        }

        static bool SamePath(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        void RefreshAvailability()
        {
            bool external = job == null && RuntimeOpen();
            bool idle = job == null && !external;
            bool hasGame = File.Exists(game), hasRuntime = File.Exists(runtime);
            Play.IsEnabled = idle && hasGame && hasRuntime;
            Warm.IsEnabled = idle && hasRuntime;
            BrowseTitle.IsEnabled = VideoSettings.IsEnabled = DeviceChoice.IsEnabled = Bindings.IsEnabled = idle;
            LanguageChoice.IsEnabled = idle;
            ScanButton.IsEnabled = idle || scan != null;
            ScanButton.Content = T(scan != null ? "Остановить поиск" : "Найти игру");
            UseDetected.IsEnabled = idle && FoundTitles.Items.Count != 0;
            PictureFields.IsEnabled = ExperimentalGraphics.IsEnabled = idle && graphicsReady;
            PlayLabel.Text = external || (job != null && playing) ? T("Игра запущена") : T("Играть");
            ReadyState.Text = !idle ? (external || playing ? T("Игра запущена") : T("Подготовка кэша")) :
                scan != null && !hasGame ? T("Ищу игру…") :
                !hasRuntime ? T("Требуется среда запуска") : !hasGame ? T("Требуется игровой файл") : T("Готов к запуску");
            StateDot.Fill = !idle || (hasRuntime && hasGame) ? Brushes.MediumAquamarine : (Brush)FindResource("Accent");
            GameDetails.Text = hasGame
                ? (SamePath(Path.GetFileName(game), LegacyTitle) ? "Grand Theft Auto VI" : Path.GetFileNameWithoutExtension(game))
                : T("Добавь игровой файл в настройках");
        }

        void Navigate(FrameworkElement page, Button active, string title, bool animate = true)
        {
            foreach (var view in new FrameworkElement[] { LibraryPage, SettingsPage, GraphicsPage, LogPage, AboutPage })
                view.Visibility = view == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var button in new[] { LibraryNav, SettingsNav, GraphicsNav, LogNav, AboutNav })
            {
                button.Background = button == active ? new SolidColorBrush(Color.FromRgb(54, 38, 47)) : Brushes.Transparent;
                button.Foreground = button == active ? (Brush)FindResource("Accent") : Brushes.Gainsboro;
            }
            currentTitle = title;
            PageTitle.Text = T(title);
            if (animate && currentPage != page) Animate(page);
            currentPage = page;
        }

        void Animate(FrameworkElement element)
        {
            if (!motionEnabled || !SystemParameters.ClientAreaAnimation) return;
            var transform = new TranslateTransform();
            element.RenderTransform = transform;
            var duration = TimeSpan.FromMilliseconds(240);
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
            transform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(9, 0, duration) { EasingFunction = easing });
            element.BeginAnimation(OpacityProperty, new DoubleAnimation(0.30, 1, duration) { EasingFunction = easing });
        }

        void Message(string text)
        {
            Status.Text = text;
            Status.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        void SaveOption(string file, string key, string value, bool path = false)
        {
            try { PortableSettings.Set(Local(file), key, value, path); Message(""); }
            catch (Exception ex) { Message(T("Не удалось сохранить параметр. ") + ex.Message); }
            RefreshOptions();
        }

        void BrowseTitleClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog {
                Title = T("Выбери игровой файл"),
                Filter = T("Исполняемый файл Windows (*.exe)|*.exe"), CheckFileExists = true
            };
            if (dialog.ShowDialog(this) != true) return;
            if (SamePath(dialog.FileName, Assembly.GetExecutingAssembly().Location) ||
                SamePath(dialog.FileName, runtime))
            {
                Message(T("Выбери отдельные файлы для лаунчера, среды запуска и игры."));
                return;
            }
            SaveTitle(dialog.FileName);
        }

        void SaveTitle(string path)
        {
            try
            {
                var profile = PortableSettings.Read(Local(PreferencesName));
                if (SamePath(Path.GetFileName(path), LegacyTitle) &&
                    PortableSettings.Get(profile, "title_file", "").Length == 0)
                    SaveOption(OptionsName, "game_dir", PortableSettings.ForStorage(root, Path.GetDirectoryName(path)), true);
                else
                    SaveOption(PreferencesName, "title_file", PortableSettings.ForStorage(root, path), true);
            }
            catch (Exception ex) { Message(T("Не удалось сохранить путь к игре. ") + ex.Message); }
        }

        void ScanClick(object sender, RoutedEventArgs e)
        {
            if (scan != null) scan.Cancel();
            else ScanGame(false);
        }

        async void ScanGame(bool automatic)
        {
            if (scan != null) return;
            var search = new CancellationTokenSource();
            scan = search;
            FoundTitles.Items.Clear();
            ScanResults.Visibility = Visibility.Collapsed;
            ScanStatus.Visibility = Visibility.Visible;
            ScanStatus.Text = T("Проверяю папки игр и локальные диски…");
            ScanButton.Content = T("Остановить поиск");
            RefreshAvailability();
            string error = null;
            try
            {
                await Task.Run(() => {
                    var disks = GameDiscovery.LocalDrives().ToArray();
                    GameDiscovery.Scan(GameDiscovery.PriorityRoots(root, disks), disks, search.Token, path => {
                        Dispatcher.BeginInvoke(new Action(() => AddSearchResult(search, automatic, path)));
                        return !automatic;
                    });
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { error = ex.Message; }
            finally { CompleteSearch(search, error); }
        }

        void AddSearchResult(CancellationTokenSource search, bool automatic, string path)
        {
            if (closed || scan != search || search.IsCancellationRequested) return;
            FoundTitles.Items.Add(path);
            if (FoundTitles.SelectedIndex == -1) FoundTitles.SelectedIndex = 0;
            ScanResults.Visibility = Visibility.Visible;
            if (automatic && !File.Exists(game))
                SaveTitle(path);
            RefreshAvailability();
        }

        void CompleteSearch(CancellationTokenSource search, string error)
        {
            if (Dispatcher.HasShutdownStarted) { search.Dispose(); return; }
            Dispatcher.BeginInvoke(new Action(() => {
                bool canceled = search.IsCancellationRequested;
                if (scan == search) scan = null;
                search.Dispose();
                if (closed) return;
                ScanButton.Content = T("Найти игру");
                ScanStatus.Text = error != null ? T("Поиск завершился с ошибкой. ") + error :
                    canceled ? T("Поиск остановлен.") :
                    FoundTitles.Items.Count == 0 ? T("Совместимая сборка не найдена. Можно выбрать EXE вручную.") :
                    T("Найдено совместимых расположений: ") + FoundTitles.Items.Count + ".";
                RefreshAvailability();
            }));
        }

        void UseDetectedClick(object sender, RoutedEventArgs e)
        {
            string path = FoundTitles.SelectedItem as string;
            if (path != null && File.Exists(path)) SaveTitle(path);
            else Message(T("Файл больше недоступен. Запусти поиск ещё раз."));
        }

        void CreateGraphicsFields(Panel fields, IEnumerable<GraphicsOption> options)
        {
            foreach (var option in options)
            {
                var box = new ComboBox { SelectedValuePath = "Tag" };
                AutomationProperties.SetName(box, option.Label);
                AutomationProperties.SetAutomationId(box, option.Key);
                for (int i = 0; i < option.Values.Length; i++)
                    box.Items.Add(new ComboBoxItem { Content = option.Labels[i], Tag = option.Values[i] });
                var stack = new StackPanel { Margin = new Thickness(6, 0, 6, 13) };
                var label = new Label {
                    Content = option.Label, Target = box, Padding = new Thickness(0),
                    Foreground = (Brush)FindResource("Muted"), Margin = new Thickness(0, 0, 0, 5)
                };
                stack.Children.Add(label);
                stack.Children.Add(box);
                fields.Children.Add(stack);
                graphicsControls.Add(option, (label, box));
                box.SelectionChanged += (sender, args) => GraphicsChanged(option, args);
            }
        }

        void RefreshGraphics()
        {
            bool before = initializing;
            initializing = true;
            try
            {
                graphicsReady = File.Exists(game) && GameDiscovery.HasSupportedManifest(game);
                GraphicsStatus.Text = graphicsReady
                    ? T("Изменения вступят в силу при следующем запуске. DLSS, FSR и генерация кадров зависят от GPU и библиотек среды.")
                    : T("Для редактирования графики выбери совместимую сборку GTA VI с MicrosoftGame.config.");
                var options = graphicsReady ? PortableSettings.Read(GraphicsProfile.PathFor(root)) : new Dictionary<string, string>();
                foreach (var entry in graphicsControls)
                {
                    string selection = PortableSettings.Get(options, entry.Key.Key, "default");
                    entry.Value.Input.SelectedValue = selection;
                    if (entry.Value.Input.SelectedIndex < 0) entry.Value.Input.SelectedValue = "default";
                }
            }
            catch (Exception ex)
            {
                graphicsReady = false;
                GraphicsStatus.Text = T("Не удалось прочитать профиль графики. ") + ex.Message;
            }
            finally { initializing = before; }
        }

        void GraphicsChanged(GraphicsOption option, SelectionChangedEventArgs e)
        {
            if (initializing || !graphicsReady || job != null || RuntimeOpen()) return;
            var choice = e.AddedItems.OfType<ComboBoxItem>().FirstOrDefault();
            if (choice == null) return;
            try
            {
                GraphicsProfile.Save(GraphicsProfile.PathFor(root), option, (string)choice.Tag);
                Message(T("Параметр графики сохранён."));
            }
            catch (Exception ex)
            {
                Message(T("Не удалось сохранить графику. ") + ex.Message);
                RefreshGraphics();
            }
        }

        void VideoChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initializing) return;
            var combo = (ComboBox)sender;
            var item = e.AddedItems.OfType<ComboBoxItem>().FirstOrDefault();
            var value = item == null ? null : item.Tag as string;
            if (value != null) SaveOption(OptionsName, combo == RateChoice ? "frame_rate" : "resolution", value);
        }

        void MotionChanged(object sender, RoutedEventArgs e)
        {
            if (!initializing) SaveOption(PreferencesName, "animations", Motion.IsChecked == true ? "on" : "off");
        }

        void LanguageChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initializing) return;
            var item = e.AddedItems.OfType<ComboBoxItem>().FirstOrDefault();
            if (item != null) SaveOption(PreferencesName, "language", (string)item.Tag);
        }

        void DeviceChanged(object sender, SelectionChangedEventArgs e)
        {
            if (initializing) return;
            var item = e.AddedItems.OfType<ComboBoxItem>().FirstOrDefault();
            string value = item == null ? null : item.Tag as string;
            if (value == null || value == savedDevice) return;
            string path = Local(BindingsName);
            try
            {
                string original = File.Exists(path) ? File.ReadAllText(path) : DefaultBindings();
                PortableSettings.Write(path, PortableSettings.Update(original, "PromptStyle", value, false));
                Message("");
            }
            catch (Exception ex) { Message(T("Не удалось сохранить выбор устройства. ") + ex.Message); }
            RefreshOptions();
        }

        static string DefaultBindings()
        {
            using (var reader = new StreamReader(typeof(PlayerWindow).Assembly.GetManifestResourceStream("DefaultBindings.ini")))
                return reader.ReadToEnd();
        }

        ProcessStartInfo BuildStart(bool launchGame, out bool portable)
        {
            string script = Local(@"bin\launch.ps1");
            string originalGame = PortableSettings.Get(PortableSettings.Read(Local(OptionsName)), "game_dir", "");
            portable = !File.Exists(script) || !SamePath(runtime, Local(@"bin\thander-runtime.exe")) ||
                (launchGame && (originalGame.Length == 0 || !SamePath(game, PortableSettings.Resolve(root, Path.Combine(originalGame, LegacyTitle)))));
            var start = new ProcessStartInfo {
                WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardErrorEncoding = Encoding.UTF8, StandardOutputEncoding = Encoding.UTF8
            };
            if (!portable)
            {
                start.FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
                start.Arguments = "-NoProfile -STA -ExecutionPolicy Bypass -File " + Program.Quote(script) +
                    (launchGame ? " -PromptStyle " + savedDevice : " -WarmCache");
                // Older launch scripts clear THANDER_* before starting the runtime.
                start.EnvironmentVariables["LARP_LANGUAGE"] = uiLanguage;
                start.EnvironmentVariables["LARP_LAUNCHER_PROFILE"] = Local(PreferencesName);
                return start;
            }
            start.FileName = runtime;
            start.Arguments = launchGame ? "run " + Program.Quote(game) + " --execute" : "warm-cache";
            foreach (string key in start.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("THANDER_", StringComparison.OrdinalIgnoreCase)).ToArray())
                start.EnvironmentVariables.Remove(key);
            start.EnvironmentVariables["THANDER_CACHE_DIR"] = Local("cache");
            start.EnvironmentVariables["THANDER_DATA_DIR"] = Local("data");
            start.EnvironmentVariables["THANDER_FRAME_RATE"] = rate;
            start.EnvironmentVariables["THANDER_PROMPTS"] = savedDevice;
            start.EnvironmentVariables["THANDER_LANGUAGE"] = uiLanguage;
            start.EnvironmentVariables["THANDER_LAUNCHER_PROFILE"] = Local(PreferencesName);
            if (resolution != "default") start.EnvironmentVariables["THANDER_RESOLUTION"] = resolution;
            if (File.Exists(Local(BindingsName))) start.EnvironmentVariables["THANDER_MNK_BINDINGS"] = Local(BindingsName);
            string binaryFolder = Path.GetDirectoryName(runtime);
            foreach (string sdk in new[] { "dlss", "fsr" })
            {
                string folder = Path.Combine(binaryFolder, sdk);
                if (Directory.Exists(folder)) start.EnvironmentVariables["THANDER_" + sdk.ToUpperInvariant() + "_PATH"] = folder;
            }
            return start;
        }

        async void StartJob(bool launchGame)
        {
            RefreshOptions();
            if (job != null || RuntimeOpen()) { Message(T("Дождись завершения текущего запуска.")); return; }
            if (!File.Exists(runtime) || (launchGame && !File.Exists(game))) return;
            string error = null;
            int exitCode = 0;
            Process child = null;
            try
            {
                bool portable;
                var start = BuildStart(launchGame, out portable);
                Directory.CreateDirectory(Local("logs"));
                using (var diagnostics = OpenLog("launcher.log"))
                {
                    var header = Encoding.UTF8.GetBytes(DateTimeOffset.Now.ToString("O") + "  " + Path.GetFileName(start.FileName) + "  " + start.Arguments + Environment.NewLine);
                    diagnostics.Write(header, 0, header.Length);
                    using (var output = OpenLog(portable && launchGame ? "play.log" : "launch-output.log"))
                    {
                        child = new Process { StartInfo = start };
                        if (!child.Start()) throw new InvalidOperationException(T("Windows не запустила процесс."));
                        job = child;
                        playing = launchGame;
                        Message(launchGame ? T("Запуск игры…") : T("Подготовка кэша…"));
                        RefreshAvailability();
                        Task stdout = child.StandardOutput.BaseStream.CopyToAsync(output);
                        Task stderr = child.StandardError.BaseStream.CopyToAsync(diagnostics);
                        await Task.WhenAll(Task.Run((Action)child.WaitForExit), stdout, stderr).ConfigureAwait(false);
                        exitCode = child.ExitCode;
                        var footer = Encoding.UTF8.GetBytes(Environment.NewLine + "Exit code: " + exitCode + Environment.NewLine);
                        diagnostics.Write(footer, 0, footer.Length);
                    }
                }
            }
            catch (Exception ex) { error = ex.GetBaseException().Message; }
            finally
            {
                if (child != null) child.Dispose();
                CompleteJob(launchGame, exitCode, error);
            }
        }

        void CompleteJob(bool launchGame, int exitCode, string error)
        {
            if (Dispatcher.HasShutdownStarted) return;
            Dispatcher.BeginInvoke(new Action(delegate {
                job = null;
                playing = false;
                if (closed) return;
                RefreshOptions();
                Message(error != null ? T("Ошибка запуска. ") + error :
                    exitCode != 0 ? T("Код завершения ") + exitCode + T(". Подробности во вкладке «Журнал».") :
                    launchGame ? T("Игра завершена.") : T("Кэш подготовлен."));
                if (LogPage.IsVisible) ReadLog();
            }));
        }

        FileStream OpenLog(string name)
        {
            return new FileStream(Local(Path.Combine("logs", name)), FileMode.Create, FileAccess.Write, FileShare.Read, 4096, true);
        }

        void LibraryClick(object s, RoutedEventArgs e) { Navigate(LibraryPage, LibraryNav, "Библиотека"); RefreshOptions(); }
        void SettingsClick(object s, RoutedEventArgs e) { Navigate(SettingsPage, SettingsNav, "Настройки"); }
        void GraphicsClick(object s, RoutedEventArgs e) { RefreshOptions(); Navigate(GraphicsPage, GraphicsNav, "Графика"); }
        void LogClick(object s, RoutedEventArgs e) { Navigate(LogPage, LogNav, "Журнал"); ReadLog(); }
        void AboutClick(object s, RoutedEventArgs e) { Navigate(AboutPage, AboutNav, "О программе"); }
        void PlayClick(object s, RoutedEventArgs e) { StartJob(true); }
        void WarmClick(object s, RoutedEventArgs e) { StartJob(false); }
        void RefreshLogClick(object s, RoutedEventArgs e) { ReadLog(); }
        void LogChoiceChanged(object s, SelectionChangedEventArgs e) { if (!initializing) ReadLog(); }

        void BindingsClick(object s, RoutedEventArgs e)
        {
            try
            {
                string script = Local(@"bin\keyboard-mouse.ps1");
                if (File.Exists(script) && SamePath(runtime, Local(@"bin\thander-runtime.exe")))
                {
                    using (Process.Start(new ProcessStartInfo {
                        FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                        Arguments = "-NoProfile -STA -ExecutionPolicy Bypass -File " + Program.Quote(script),
                        WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true
                    })) { }
                    return;
                }
                string file = Local(BindingsName);
                if (!File.Exists(file)) PortableSettings.Write(file, DefaultBindings());
                OpenLocal(file);
            }
            catch (Exception ex) { Message(ex.Message); }
        }

        void OpenLogsClick(object s, RoutedEventArgs e)
        {
            try { OpenLocal(Directory.CreateDirectory(Local("logs")).FullName); }
            catch (Exception ex) { Message(ex.Message); }
        }
        void LicenseClick(object s, RoutedEventArgs e) { OpenLocal(Local("LICENSE.txt")); }
        void OpenLocal(string file)
        {
            try { using (Process.Start(new ProcessStartInfo(file) { UseShellExecute = true })) { } }
            catch (Exception ex) { Message(ex.Message); }
        }

        void ReadLog()
        {
            if (LogText == null) return;
            var item = LogChoice.SelectedItem as ComboBoxItem;
            string file = Local(Path.Combine("logs", item == null ? "launcher.log" : (string)item.Tag));
            try
            {
                if (!File.Exists(file)) { LogText.Text = T("Журнал появится после первого запуска."); return; }
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    stream.Position = Math.Max(0, stream.Length - 64000);
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        if (stream.Position > 0) reader.ReadLine();
                        LogText.Text = Regex.Replace(reader.ReadToEnd(), @"\x1b\[[0-9;]*[A-Za-z]", "");
                    }
                }
                LogText.ScrollToEnd();
            }
            catch (Exception e) { LogText.Text = e.Message; }
        }
    }
}

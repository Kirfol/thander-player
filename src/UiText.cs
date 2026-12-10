using System.Collections.Generic;
using System.Windows;

namespace ShadowBird.Player
{
    internal static class UiText
    {
        static readonly (string Key, string Russian, string English)[] Labels = {
            ("OpenList", "Открыть список", "Open list"),
            ("Library", "Библиотека", "Library"),
            ("Settings", "Настройки", "Settings"),
            ("Graphics", "Графика", "Graphics"),
            ("Log", "Журнал", "Log"),
            ("About", "О программе", "About"),
            ("Play", "Играть", "Play"),
            ("Configure", "Настроить", "Configure"),
            ("LaunchSettings", "Параметры запуска", "Launch settings"),
            ("Resolution", "Разрешение", "Resolution"),
            ("FrameRate", "Частота кадров", "Frame rate"),
            ("Prompts", "Подсказки управления", "Controller prompts"),
            ("Automatic", "Автоматически", "Automatic"),
            ("Xbox", "Геймпад Xbox", "Xbox controller"),
            ("KeyboardMouse", "Клавиатура и мышь", "Keyboard and mouse"),
            ("Both", "Клавиши и DualSense", "Keys and DualSense"),
            ("Files", "Файлы", "Files"),
            ("GameExecutable", "Игровой файл", "Game executable"),
            ("ChooseExecutable", "Выбрать EXE", "Choose EXE"),
            ("FindGame", "Найти игру", "Find game"),
            ("UseDetected", "Выбрать найденную", "Use selected"),
            ("FoundGames", "Найденные игры", "Found games"),
            ("RelativePaths", "Файлы внутри папки Thander Player сохраняются относительными путями.", "Files inside the Thander Player folder use relative paths."),
            ("Display", "Изображение", "Display"),
            ("InGame", "Как в игре", "In-game default"),
            ("FrameLimit", "Ограничение FPS", "Frame rate limit"),
            ("NextLaunch", "Изменения применяются при следующем запуске.", "Changes take effect the next time you launch."),
            ("More", "Дополнительно", "More"),
            ("Language", "Язык", "Language"),
            ("Animations", "Анимации интерфейса", "Interface animations"),
            ("WarmCache", "Подготовить кэш шейдеров", "Prepare shader cache"),
            ("PicturePerformance", "Изображение и производительность", "Picture and performance"),
            ("Experimental", "Тени, освещение и отражения · экспериментально", "Shadows, lighting and reflections · experimental"),
            ("BuildDependent", "Эффект этих параметров зависит от сборки игры.", "These settings depend on the game build."),
            ("LogFile", "Файл журнала", "Log file"),
            ("Launcher", "Лаунчер", "Launcher"),
            ("Game", "Игра", "Game"),
            ("CommandOutput", "Вывод команды", "Command output"),
            ("Refresh", "Обновить", "Refresh"),
            ("OpenFolder", "Открыть папку", "Open folder"),
            ("LaunchLog", "Журнал запуска", "Launch log"),
            ("Author", "Автор интерфейса — shadow bird", "Interface by shadow bird"),
            ("PortableDescription", "Переносимый лаунчер для Windows. Для запуска выбери свой игровой файл.", "A portable Windows launcher. Choose your game executable to get started."),
            ("License", "Лицензия", "License")
        };

        static readonly Dictionary<string, string> English = new Dictionary<string, string> {
            { "Версия ", "Version " },
            { "Не удалось прочитать параметры. ", "Could not read settings. " },
            { "Игра запущена", "Game running" },
            { "Подготовка кэша", "Preparing cache" },
            { "Ищу игру…", "Finding game…" },
            { "Требуется среда запуска", "Runtime is missing" },
            { "Требуется игровой файл", "Game executable required" },
            { "Готов к запуску", "Ready to play" },
            { "Добавь игровой файл в настройках", "Add your game executable in Settings" },
            { "Не удалось сохранить параметр. ", "Could not save the setting. " },
            { "Выбери игровой файл", "Choose the game executable" },
            { "Исполняемый файл Windows (*.exe)|*.exe", "Windows executable (*.exe)|*.exe" },
            { "Выбери отдельные файлы для лаунчера, среды запуска и игры.", "Choose a game executable separate from the launcher and its runtime." },
            { "Не удалось сохранить путь к игре. ", "Could not save the game path. " },
            { "Проверяю папки игр и локальные диски…", "Scanning game folders and local drives…" },
            { "Остановить поиск", "Cancel search" },
            { "Поиск завершился с ошибкой. ", "Search failed. " },
            { "Поиск остановлен.", "Search canceled." },
            { "Совместимая сборка не найдена. Можно выбрать EXE вручную.", "No compatible build found. You can choose the game EXE manually." },
            { "Найдено совместимых расположений: ", "Compatible locations found: " },
            { "Файл больше недоступен. Запусти поиск ещё раз.", "The file is no longer available. Search again." },
            { "Изменения вступят в силу при следующем запуске. DLSS, FSR и генерация кадров зависят от GPU и библиотек среды.", "Changes take effect on the next launch. DLSS, FSR and frame generation depend on the GPU and runtime libraries." },
            { "Для редактирования графики выбери совместимую сборку GTA VI с MicrosoftGame.config.", "Select a compatible GTA VI build with MicrosoftGame.config to edit graphics." },
            { "Не удалось прочитать профиль графики. ", "Could not read the graphics profile. " },
            { "Параметр графики сохранён.", "Graphics setting saved." },
            { "Не удалось сохранить графику. ", "Could not save graphics settings. " },
            { "Не удалось сохранить выбор устройства. ", "Could not save the controller preference. " },
            { "Дождись завершения текущего запуска.", "Wait for the active process to finish." },
            { "Windows не запустила процесс.", "Windows did not start the process." },
            { "Запуск игры…", "Starting the game…" },
            { "Подготовка кэша…", "Preparing cache…" },
            { "Ошибка запуска. ", "Launch failed. " },
            { "Код завершения ", "Exit code " },
            { ". Подробности во вкладке «Журнал».", ". See the Log tab for details." },
            { "Игра завершена.", "Game closed." },
            { "Кэш подготовлен.", "Cache ready." },
            { "Журнал появится после первого запуска.", "The log will appear after the first launch." },
            { "Масштабирование", "Upscaling" },
            { "Режим масштабирования", "Upscaling preset" },
            { "Ультракачество", "Ultra quality" },
            { "Качество", "Quality" },
            { "Баланс", "Balanced" },
            { "Производительность", "Performance" },
            { "Макс. производительность", "Ultra performance" },
            { "Генерация кадров", "Frame generation" },
            { "Технология генерации", "Frame generation technology" },
            { "Выкл.", "Off" },
            { "Вкл.", "On" },
            { "Детализация текстур", "Texture detail" },
            { "Полная", "Full" },
            { "На один уровень ниже", "One level lower" },
            { "На два уровня ниже", "Two levels lower" },
            { "Масштаб рендера без DLSS / FSR", "Render scale without DLSS / FSR" },
            { "Резкость масштабирования", "Upscaler sharpening" },
            { "Временное сглаживание", "Temporal antialiasing" },
            { "Режим 1", "Mode 1" },
            { "Режим 2", "Mode 2" },
            { "Размытие в движении", "Motion blur" },
            { "Гамма", "Gamma" },
            { "По умолчанию", "Default" },
            { "Низкое", "Low" },
            { "Среднее", "Medium" },
            { "Высокое", "High" },
            { "Ультра", "Ultra" },
            { "Тени от солнца", "Sun shadows" },
            { "Локальные тени", "Local shadows" },
            { "Освещение", "Lighting" },
            { "Глобальное освещение", "Global illumination" },
            { "Отражения", "Reflections" },
            { "Вода", "Water" }
        };

        internal static void Apply(ResourceDictionary resources, string language)
        {
            foreach (var label in Labels)
                resources["Ui." + label.Key] = language == "en" ? label.English : label.Russian;
        }

        internal static string Translate(string russian, string language)
        {
            if (language != "en") return russian;
            string translated;
            if (English.TryGetValue(russian, out translated)) return translated;
            foreach (var label in Labels)
                if (label.Russian == russian) return label.English;
            return russian;
        }
    }
}

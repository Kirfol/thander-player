using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace ShadowBird.Player
{
    internal sealed class GraphicsOption
    {
        internal readonly string Key;
        internal readonly string Label;
        internal readonly string[] Values;
        internal readonly string[] Labels;

        internal GraphicsOption(string key, string label, string values, string labels = null)
        {
            Key = key;
            Label = label;
            Values = new[] { "default" }.Concat(values.Split('|')).ToArray();
            Labels = new[] { "По умолчанию" }.Concat((labels ?? values).Split('|')).ToArray();
        }
    }

    internal static class GraphicsProfile
    {
        internal static readonly GraphicsOption[] Picture = {
            new GraphicsOption("upscaler", "Масштабирование", "off|dlss|fsr", "Как в игре|NVIDIA DLSS|AMD FSR"),
            new GraphicsOption("upscaler_mode", "Режим масштабирования",
                "ultra quality|quality|balanced|performance|ultra performance",
                "Ультракачество|Качество|Баланс|Производительность|Макс. производительность"),
            new GraphicsOption("frame_generation", "Генерация кадров", "off|2x|3x|4x", "Выкл.|2×|3×|4×"),
            new GraphicsOption("frame_generator", "Технология генерации", "dlss|fsr", "NVIDIA DLSS|AMD FSR"),
            new GraphicsOption("reflex", "NVIDIA Reflex", "off|on|boost", "Выкл.|Вкл.|Boost"),
            new GraphicsOption("texture_detail", "Детализация текстур", "full|1 level down|2 levels down",
                "Полная|На один уровень ниже|На два уровня ниже"),
            new GraphicsOption("scaling_mode", "Масштаб рендера без DLSS / FSR",
                "1/1|1/2|2/3|3/4|4/5|5/6|7/8|9/10|11/12|14/15|29/30",
                "100%|50%|66,7%|75%|80%|83,3%|87,5%|90%|91,7%|93,3%|96,7%"),
            new GraphicsOption("upscaler_sharpening", "Резкость масштабирования",
                "off|0.1|0.2|0.3|0.4|0.5|0.6|0.7|0.8|0.9|1", "Выкл.|10%|20%|30%|40%|50%|60%|70%|80%|90%|100%"),
            new GraphicsOption("taa", "Временное сглаживание", "0|1|2", "Выкл.|Режим 1|Режим 2"),
            new GraphicsOption("motion_blur", "Размытие в движении", "off|on", "Выкл.|Вкл."),
            new GraphicsOption("gamma", "Гамма", string.Join("|", Enumerable.Range(0, 31).Select(v => v.ToString(CultureInfo.InvariantCulture)))),
        };

        const string Quality = "low|medium|high|ultra";
        const string QualityLabels = "Низкое|Среднее|Высокое|Ультра";

        internal static readonly GraphicsOption[] Experimental = {
            new GraphicsOption("directional_shadow_quality", "Тени от солнца", Quality, QualityLabels),
            new GraphicsOption("local_shadow_quality", "Локальные тени", Quality, QualityLabels),
            new GraphicsOption("lighting_quality", "Освещение", Quality, QualityLabels),
            new GraphicsOption("global_illumination_quality", "Глобальное освещение", Quality, QualityLabels),
            new GraphicsOption("reflection_quality", "Отражения", Quality, QualityLabels),
            new GraphicsOption("water_quality", "Вода", Quality, QualityLabels),
        };

        internal static string PathFor(string root)
        {
            return Path.Combine(root, "data", GameDiscovery.TitleId, "settings.ini");
        }

        internal static void Save(string path, GraphicsOption option, string value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string original = File.Exists(path) ? File.ReadAllText(path) : "[picture]\r\n";
            var entries = PortableSettings.Read(path);
            if (!entries.ContainsKey(option.Key))
            {
                string section = Experimental.Contains(option) ? "[untested]" : "[picture]";
                string newline = original.Contains("\r\n") ? "\r\n" : "\n";
                var lines = original.Replace("\r\n", "\n").Split('\n').ToList();
                int header = lines.FindIndex(line => line.Trim().Equals(section, StringComparison.OrdinalIgnoreCase));
                if (header == -1)
                {
                    if (lines.Count > 1 && lines.Last().Length != 0) lines.Add("");
                    lines.Add(section);
                    lines.Add("");
                    header = lines.Count - 2;
                }
                lines.Insert(header + 1, option.Key + " = " + value);
                PortableSettings.Write(path, string.Join(newline, lines));
                return;
            }
            PortableSettings.Write(path, PortableSettings.Update(original, option.Key, value, false));
        }
    }
}

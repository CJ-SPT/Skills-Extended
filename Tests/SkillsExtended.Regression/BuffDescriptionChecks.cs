using System.Text.Json;
using EFT;
using SkillsExtended;
using SkillsExtended.Hacking;
using SkillsExtended.Signals;
using SkillsExtended.Skills.UI.Patches;

internal static class BuffDescriptionChecks
{
    public static void Run(Action<bool, string> check)
    {
        string Describe(SkillManager.Buff buff)
        {
            var result = "native";
            check(!BuffDescriptionPatch.Prefix(buff, ref result), $"Custom buff {(int)buff.Id} handled");
            return result;
        }

        var native = "native";
        foreach (var id in new[] { 1, 999, 1034 })
            check(BuffDescriptionPatch.Prefix(new() { Id = (EBuffId)id }, ref native) && native == "native",
                $"Unrelated buff {id} keeps the original formatter");

        foreach (var (id, key) in BuffIdentifiers.Names)
        {
            var text = Describe(new SkillManager.FloatBuff { Id = id, Value = .125f });
            check(text != key && text != ((int)id).ToString() && !text.Contains("{0"),
                $"English template resolves and formats for {key}");
        }
        check(Describe(new SkillManager.BooleanBuff { Id = (EBuffId)SignalsIds.Memory })
            == LocalizedText.Get("SignalsReadingMemory"), "Elite descriptions need no value");

        try
        {
            var chinese = Locale("ch");
            LocalizedText.Resolver = key => chinese.GetValueOrDefault(key, key);
            var manager = new SkillsExtendedManager(new SkillManager(), SkillsExtendedPlugin.SkillData);
            foreach (var buff in manager.FieldMedicineBuffs().Cast<SkillManager.FloatBuff>())
            {
                var template = chinese[BuffIdentifiers.Names[buff.Id]];
                foreach (var value in new[] { 0f, .125f })
                {
                    buff.Value = value;
                    check(Describe(buff) == string.Format(template, value),
                        $"Field Medicine {(int)buff.Id} updates in Chinese");
                }
            }

            var russian = Locale("ru");
            LocalizedText.Resolver = key => russian.GetValueOrDefault(key, key);
            check(Describe(new SkillManager.FloatBuff { Id = (EBuffId)HackingIds.CoherenceBuff, Value = .25f })
                == string.Format(russian["HackingCoherence"], .25f), "Russian hacking buff");
            check(Describe(new SkillManager.FloatBuff { Id = (EBuffId)SignalsIds.Accuracy, Value = .5f })
                == LocalizedText.Get("SignalsBearingAccuracy", .5f), "Signals fallback when untranslated");
        }
        finally
        {
            LocalizedText.Resolver = null;
        }
    }

    private static Dictionary<string, string> Locale(string code) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Locales", code + ".json")))!;
}

namespace EFT.UI
{
    internal static class BuffIcon
    {
        public static string GetBuffDescription(SkillManager.Buff buff) => buff.Id.ToString();
    }
}

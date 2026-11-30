using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace OnionHunter.Services;

/// <summary>
/// Fast, indexed wrapper over the Lumina Item sheet with O(1) lookups.
/// </summary>
internal static class Items
{
    private static readonly Dictionary<string, (uint Id, string Name)> NameIndex = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<uint, string> IdIndex = new();
    private static bool _initialized;
    private static readonly object Lock = new();

    private static void EnsureIndex()
    {
        if (_initialized) return;
        lock (Lock)
        {
            if (_initialized) return;

            var sheet = Plugin.Data.GetExcelSheet<Item>();
            if (sheet != null)
            {
                foreach (var row in sheet)
                {
                    var n = row.Name.ExtractText();
                    if (!string.IsNullOrWhiteSpace(n))
                    {
                        var trimmed = n.Trim();
                        if (!NameIndex.ContainsKey(trimmed))
                        {
                            NameIndex[trimmed] = (row.RowId, trimmed);
                        }
                        if (!IdIndex.ContainsKey(row.RowId))
                        {
                            IdIndex[row.RowId] = trimmed;
                        }
                    }
                }
            }
            _initialized = true;
        }
    }

    public static (uint Id, string Name)? Resolve(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;

        // Clean non-printable SeString control codes, HQ icons, and non-breaking spaces
        name = Regex.Replace(name, @"[\u0000-\u001F\u007F-\u009F\u00a0]", "").Trim();

        // Strip prefix quantity (e.g. "1 Peregrine Helm" -> "Peregrine Helm", "20 Fire Shard" -> "Fire Shard")
        name = Regex.Replace(name, @"^\d+\s+", "", RegexOptions.IgnoreCase).Trim();

        // Strip suffix quantity (e.g. "Fire Shard x 20" or "Fire Shard × 20" -> "Fire Shard")
        name = Regex.Replace(name, @"\s+[xX×]\s*\d+$", "", RegexOptions.IgnoreCase).Trim();

        EnsureIndex();

        if (NameIndex.TryGetValue(name, out var entry))
            return entry;

        return null;
    }

    public static string NameOf(uint id)
    {
        if (id == 0) return "(unresolved)";
        EnsureIndex();
        if (IdIndex.TryGetValue(id, out var name))
            return name;

        var sheet = Plugin.Data.GetExcelSheet<Item>();
        var row = sheet?.GetRowOrDefault(id);
        return row?.Name.ExtractText() ?? $"#{id}";
    }
}
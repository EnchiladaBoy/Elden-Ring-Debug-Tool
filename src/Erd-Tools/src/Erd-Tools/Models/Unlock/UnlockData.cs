using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using static Erd_Tools.Models.Item;

namespace Erd_Tools.Models.Unlock
{
    /// <summary>
    /// What the Unlock panel leaves out, which items come with Shadow of the Erdtree, and the items with more than
    /// one pickup flag. The lists are built into the tool, made from the game's own data (see the files next to
    /// this class).
    /// </summary>
    public class UnlockData
    {
        /// <summary>An item or site of grace the panel leaves out, and why.</summary>
        public record Exclusion(string Kind, int Id, string Reason, string Name);

        /// <summary>Kind of an excluded site of grace. Its ID is the entity ID of the grace in the map.</summary>
        public const string GraceKind = "Grace";

        public Dictionary<(Category, int), Exclusion> ExcludedItems { get; } = new();
        public Dictionary<int, Exclusion> ExcludedGraces { get; } = new();
        public HashSet<(Category, int)> DlcItems { get; } = new();
        public Dictionary<int, int[]> ExtraFlags { get; } = new();

        private const string ResourcePrefix = "Erd_Tools.Models.Unlock.";

        private static UnlockData? _builtIn;

        /// <summary>The lists built into the tool. Read once.</summary>
        public static UnlockData BuiltIn => _builtIn ??= new UnlockData(Read("Excluded.txt"), Read("DlcItems.txt"), Read("ExtraFlags.txt"));

        private static string Read(string name)
        {
            using Stream? stream = typeof(UnlockData).Assembly.GetManifestResourceStream(ResourcePrefix + name);
            if (stream == null)
                throw new InvalidOperationException($"The Unlock list {name} is missing from Erd-Tools.");

            using StreamReader reader = new(stream);
            return reader.ReadToEnd();
        }

        public UnlockData(string excluded, string dlcItems, string extraFlags)
        {
            foreach ((string line, string comment) in Lines(excluded))
            {
                string[] parts = line.Split(';', 3);
                if (parts.Length != 3)
                    throw new FormatException($"Unlock list Excluded.txt: \"{line}\" is not Kind;ID;Reason.");

                Exclusion exclusion = new(parts[0].Trim(), ParseInt(parts[1]), parts[2].Trim(), comment);
                if (exclusion.Kind == GraceKind)
                    ExcludedGraces[exclusion.Id] = exclusion;
                else
                    ExcludedItems[(KindToCategory(exclusion.Kind), exclusion.Id)] = exclusion;
            }

            foreach ((string line, _) in Lines(dlcItems))
            {
                string[] parts = line.Split(';');
                if (parts.Length != 2)
                    throw new FormatException($"Unlock list DlcItems.txt: \"{line}\" is not Kind;ID.");

                DlcItems.Add((KindToCategory(parts[0].Trim()), ParseInt(parts[1])));
            }

            foreach ((string line, _) in Lines(extraFlags))
            {
                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                    throw new FormatException($"Unlock list ExtraFlags.txt: \"{line}\" is not ItemID Flag ....");

                int[] flags = new int[parts.Length - 1];
                for (int i = 1; i < parts.Length; i++) flags[i - 1] = ParseInt(parts[i]);
                ExtraFlags[ParseInt(parts[0])] = flags;
            }
        }

        /// <summary>The lines with something on them, without the // comment, and the comment.</summary>
        private static IEnumerable<(string Line, string Comment)> Lines(string text)
        {
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim().TrimStart('﻿');
                string comment = "";
                int slashes = line.IndexOf("//", StringComparison.Ordinal);
                if (slashes >= 0)
                {
                    comment = line[(slashes + 2)..].Trim();
                    line = line[..slashes].Trim();
                }

                if (line.Length > 0) yield return (line, comment);
            }
        }

        private static int ParseInt(string text) => int.Parse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture);

        public static Category KindToCategory(string kind) => kind switch
        {
            "Weapon" => Category.Weapons,
            "Armor" => Category.Protector,
            "Talisman" => Category.Accessory,
            "Goods" => Category.Goods,
            "Gem" => Category.Gem,
            _ => throw new FormatException($"Unknown kind of item in an Unlock list: {kind}"),
        };
    }
}

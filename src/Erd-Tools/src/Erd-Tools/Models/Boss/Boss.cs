using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Erd_Tools.Models
{
    /// <summary>
    /// What the game calls a boss on the banner it shows once the boss is defeated.
    /// </summary>
    public enum BossRank
    {
        /// <summary>"Great Enemy Felled"</summary>
        GreatEnemy,
        /// <summary>"Legend Felled": the bosses that leave a Remembrance</summary>
        Legend,
        /// <summary>"Demigod Felled": the bosses that hold a Great Rune</summary>
        Demigod,
        /// <summary>"God Slain"</summary>
        God
    }

    /// <summary>
    /// A boss the tool can travel to. The tool does not move the player to the boss itself: it travels to the last
    /// site of grace on the way there, with the game's own travel.
    /// </summary>
    public class Boss
    {
        /// <summary>The name on the boss's health bar, in English.</summary>
        public string Name { get; }

        /// <summary>The area of the game the boss is listed under, such as "Limgrave" or "Mt. Gelmir".</summary>
        public string Region { get; }
        public BossRank Rank { get; }

        /// <summary>The event flag the game sets once the boss is defeated.</summary>
        public int DefeatFlagID { get; }

        /// <summary>The site of grace to land at, by the ID the game's list of graces has for it.</summary>
        public int GraceEntityID { get; }

        /// <summary>
        /// Metres in a straight line from the grace to where the boss stands. Null where that says nothing,
        /// because the boss is reached through a waygate, a coffin or the like.
        /// </summary>
        public int? Distance { get; }

        /// <summary>What has to be done or known to get from the grace to the boss, where it is not a plain walk.</summary>
        public string Note { get; }

        /// <summary>
        /// The site of grace to land at, as the running game lists it. Set by <see cref="ErdHook.GetBosses"/>.
        /// </summary>
        public Grace? Grace { get; internal set; }

        public Boss(string name, string region, BossRank rank, int defeatFlagId, int graceEntityId, int? distance,
            string note)
        {
            Name = name;
            Region = region;
            Rank = rank;
            DefeatFlagID = defeatFlagId;
            GraceEntityID = graceEntityId;
            Distance = distance;
            Note = note;
        }

        public override string ToString()
        {
            return Name;
        }

        private const string ResourceName = "Erd_Tools.Models.Boss.Bosses.txt";

        /// <summary>
        /// Reads the list of bosses that is built into the tool. The bosses come back in the order of the list,
        /// which is the order of progress through the game: area by area, by the scaling the game gives the
        /// enemies of each place. They are new objects on every call.
        /// </summary>
        public static List<Boss> ReadAll()
        {
            using Stream? stream = typeof(Boss).Assembly.GetManifestResourceStream(ResourceName);
            if (stream == null)
                throw new InvalidOperationException($"The list of bosses ({ResourceName}) is missing from Erd-Tools.");

            using StreamReader reader = new(stream);
            return Parse(reader.ReadToEnd());
        }

        /// <summary>
        /// Reads a list of bosses. A line in [brackets] starts a region, a line that starts with # is a comment,
        /// and every other line is "name | rank | defeat flag | grace entity ID | metres | note", the last two
        /// of which can be empty.
        /// </summary>
        public static List<Boss> Parse(string text)
        {
            List<Boss> bosses = new();
            string? region = null;
            int lineNumber = 0;

            foreach (string rawLine in text.Split('\n'))
            {
                lineNumber++;
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    region = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                // The note is the last field and is free text
                string[] fields = line.Split('|', 6);
                if (region == null || fields.Length < 4)
                    throw new FormatException($"Line {lineNumber} of the list of bosses is not a boss: {line}");

                string name = fields[0].Trim();
                string rankText = fields[1].Trim();
                string distanceText = fields.Length > 4 ? fields[4].Trim() : "";
                string note = fields.Length > 5 ? fields[5].Trim() : "";

                if (name.Length == 0
                    // By name only: Enum.Parse alone would also take a number
                    || !Enum.IsDefined(typeof(BossRank), rankText)
                    || !int.TryParse(fields[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int flag)
                    || !int.TryParse(fields[3].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int grace)
                    || flag <= 0 || grace <= 0)
                    throw new FormatException($"Line {lineNumber} of the list of bosses is not a boss: {line}");

                int? distance = null;
                if (distanceText.Length > 0)
                {
                    if (!int.TryParse(distanceText, NumberStyles.None, CultureInfo.InvariantCulture, out int metres))
                        throw new FormatException($"Line {lineNumber} of the list of bosses has no distance: {line}");
                    distance = metres;
                }

                bosses.Add(new Boss(name, region, Enum.Parse<BossRank>(rankText), flag, grace, distance, note));
            }

            return bosses;
        }
    }
}

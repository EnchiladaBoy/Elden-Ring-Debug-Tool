using Erd_Tools.Models;
using Erd_Tools.Models.System.Dlc;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    /// <summary>
    /// One boss in the list of the boss panel.
    /// </summary>
    public class BossViewModel : ViewModelBase
    {
        public Boss Boss { get; }

        public string Name => Boss.Name;
        public string Region => Boss.Region;

        /// <summary>The site of grace the tool travels to for this boss, by the name the game has for it.</summary>
        public string GraceName => Boss.Grace?.Name ?? "";

        /// <summary>The area the game lists that grace under.</summary>
        public string Area => Boss.Grace?.Hub ?? "";

        public DlcName Dlc => Boss.Grace?.Dlc ?? DlcName.None;
        public string Note => Boss.Note;
        public bool HasNote => Boss.Note.Length > 0;

        public string RankName => Boss.Rank switch
        {
            BossRank.God => "God",
            BossRank.Demigod => "Demigod",
            BossRank.Legend => "Legend",
            _ => "Great enemy"
        };

        public string RankToolTip => Boss.Rank switch
        {
            BossRank.God => "The game's banner for this boss: God Slain",
            BossRank.Demigod => "The game's banner for this boss: Demigod Felled. It holds a Great Rune.",
            BossRank.Legend => "The game's banner for this boss: Legend Felled. It leaves a Remembrance.",
            _ => "The game's banner for this boss: Great Enemy Felled"
        };

        /// <summary>The grace and, where the area has another name, the area: "Secluded Cell, Stormveil Castle".</summary>
        public string Place => Area.Length == 0 || Area == GraceName ? GraceName : $"{GraceName}, {Area}";

        /// <summary>Where the tool lands and how far that is from the boss, for the line under the boss's name.</summary>
        public string LandsAt => Boss.Distance is int metres
            ? $"Lands at {Place}  ·  {metres:N0} m from the boss"
            : $"Lands at {Place}";

        private bool _defeated;

        /// <summary>Whether the loaded character has defeated the boss. False while no character is loaded.</summary>
        public bool Defeated
        {
            get => _defeated;
            set => SetField(ref _defeated, value);
        }

        public BossViewModel(Boss boss)
        {
            Boss = boss;
        }

        /// <summary>
        /// Whether the boss matches what was typed in the search box: part of its name, its region, its rank,
        /// or the grace or area the tool lands at.
        /// </summary>
        public bool Matches(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return true;

            foreach (string word in search.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Contains(Name, word) && !Contains(Region, word) && !Contains(RankName, word)
                    && !Contains(GraceName, word) && !Contains(Area, word))
                    return false;
            }

            return true;
        }

        private static bool Contains(string text, string word)
        {
            return text.Contains(word, StringComparison.InvariantCultureIgnoreCase);
        }

        public override string ToString()
        {
            return Name;
        }
    }
}

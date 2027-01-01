using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    // A set is transient. Only a completed tour show may change the checkpoint.
    public sealed class CrowdSession
    {
        public const int Rounds = 5, WinOver = 70, HandSize = 5;
        private static readonly string[] Sections = { "Opening", "Verse", "Chorus", "Breakdown", "Finale" };
        public static readonly string[] Sounds = { "Noise", "Groove", "Heart" };
        public enum Trick { None, Double, Spread, Refund, Rally, Comeback, Encore }

        public sealed class Move
        {
            public Musician player;
            public string title;
            public int sound, cost, power;
            public Trick trick;
            public bool critical, spent;
        }

        public sealed class Group
        {
            public string name, reward;
            public int hype, gained, request, face;
            public bool Won => hype >= WinOver;
            public bool Satisfied => gained >= request;
        }

        public readonly Musician[] Band;
        public readonly TrackData Track;
        public readonly bool Practice;
        public readonly int Difficulty, CrowdGoal, RequestGoal;
        public readonly string[] Specials;
        public readonly HashSet<string> Used = new HashSet<string>();
        public readonly Group[] Groups;
        public readonly Move[] Hand = new Move[HandSize];
        private readonly TourRules rules;
        private readonly List<Move> deck = new List<Move>();
        private readonly HashSet<int> sounds = new HashSet<int>();
        private readonly int[] requests;
        private readonly int attrition, penalty, bonus;
        private readonly bool strings;
        private readonly string venue, effect;
        public int Round { get; private set; }
        public int Energy { get; private set; }
        public int Target { get; private set; }
        public int Met { get; private set; }
        public int Redraws { get; private set; }
        public bool Doubled { get; private set; }
        public bool Shielded { get; private set; }
        public string Status { get; private set; }
        public string Twist { get; private set; }
        public bool Finished { get; private set; }
        public int Crowd => Mathf.RoundToInt((float)Groups.Average(g => g.hype));
        public int Variety => sounds.Count;
        public int TrioBonus => Round == 3 ? 10 : 6;
        public string MissingSounds => string.Join(" + ", Sounds.Where((_, i) => !sounds.Contains(i)));
        private Musician spotlight;
        public bool Ready => Groups.All(g => g.Satisfied);
        public string Section => Sections[Round - 1];
        public int Penalty => Shielded ? 0 : penalty;
        public int Decay => Shielded || Round == Rounds ? 0 : attrition;
        public int ExtraFans => Groups[0].Won ? 6 : 0;
        public int TipBoost => Groups[1].Won ? 15 : 0;
        public int ExtraPay => Groups[2].Won ? 20 : 0;
        public static int Required(int percent) => (percent * Rounds + 99) / 100;

        public static int Level(Tour run, TrackData track)
        {
            var stop = run.nodes[run.pos];
            int distance = 3 * stop.depth / Math.Max(1, run.nodes.Last().depth);
            bool clash = !run.Performers.First().styles.Any(style => run.Performers.All(m => m.styles.Contains(style)));
            return Math.Min(4, distance + (clash ? 1 : 0) + (stop.dislikes.Contains(track.genre) ? 1 : 0));
        }

        public CrowdSession(TourRules rules, Tour run, TrackData track, bool practice)
        {
            this.rules = rules;
            Track = track;
            Practice = practice;
            Band = run.Performers.ToArray();
            if (Band.Length == 0) throw new ArgumentException("A show needs a playable musician.");
            var stop = practice ? null : rules.Current(run);
            bool final = stop?.type == "final" && run.phase != "warmup";
            venue = final ? stop.city : "";
            effect = stop?.effect ?? "House crowd";
            Difficulty = practice ? 0 : Level(run, track);
            CrowdGoal = final ? rules.Terms(run).crowd : 35;
            RequestGoal = final ? Required(rules.Terms(run).accuracy) : 2;
            Specials = practice ? new[] { "ballad", "shield", "chant" } : run.cards.ToArray();
            Redraws = run.mods.Contains("beat") ? 2 : 1;
            strings = run.cargo.Contains("strings");
            var chemistry = rules.Chemistry(run);
            bonus = Mathf.RoundToInt(chemistry.hit * 3);
            attrition = 4 + Difficulty;
            penalty = 10 + Difficulty * 2 + (effect == "Heckler" ? 5 : 0)
                + (int)Band.Sum(m => rules.Trait(m, g => g.miss));
            int start = 12 + (int)chemistry.opening + (int)Band.Average(m => m.equipped.look) / 10
                + (practice ? 0 : (int)rules.Venue(run, track).opening)
                + (run.mods.Contains("stereo") ? 5 : 0) + (effect == "House crowd" ? 4 : 0);
            var faces = rules.Shuffle(Enumerable.Range(0, 15));
            Groups = new[] {
                new Group { name = "The Pit", face = faces[0], reward = "+6 fans" },
                new Group { name = "Locals", face = faces[1], reward = "+15% tip chance" },
                new Group { name = "Press", face = faces[2], reward = "+$20 door" }
            };
            foreach (var group in Groups) group.hype = start;
            requests = rules.Shuffle(new[] { 0, 1, 2 }).Concat(rules.Shuffle(new[] { 0, 1, 2 }).Take(2)).ToArray();
            foreach (var player in Band) AddPlayer(player);
            StartRound();
            Status = "Pick a section of the crowd, then play a card. Match its sound for +5 hype.";
        }

        private void AddPlayer(Musician player)
        {
            void Add(string title, int sound, int cost, int power, Trick trick = Trick.None) =>
                deck.Add(new Move { player = player, title = title, sound = sound, cost = cost, power = power, trick = trick });
            switch (player.role)
            {
                case "Vocals": Add("Scream", 0, 2, 21); Add("Singalong", 2, 1, 5, Trick.Spread); break;
                case "Guitar": Add("Guitar Solo", 0, 2, 25); Add("Palm Mute", 1, 1, 10); break;
                case "Bass": Add("Deep Groove", 1, 1, 5, Trick.Double); Add("Bass Drop", 0, 2, 18, Trick.Spread); break;
                case "Drums": Add("Drum Fill", 1, 1, 4, Trick.Double); Add("Double Kick", 0, 1, 4, Trick.Refund); break;
                case "Keys": Add("Synth Wave", 1, 2, 16, Trick.Spread); Add("Soft Intro", 2, 1, 5, Trick.Double); break;
            }
            Add("Shout Out", 2, 1, 9);
            Add("Stomp", 0, 1, 9);
            Add("Clap Along", 1, 1, 8);
            foreach (var style in player.styles)
                switch (style)
                {
                    case "country": Add("Road Story", 2, 2, 15, Trick.Rally); break;
                    case "folk": Add("Harmony", 2, 1, 4, Trick.Refund); break;
                    case "punk": Add("Mosh Pit", 0, 2, 20, Trick.Spread); break;
                    case "emo": Add("Heartbreak", 2, 1, 9, Trick.Comeback); break;
                    case "rock": Add("Power Chord", 1, 1, 6, Trick.Double); break;
                }
            if (player.legend == "draw") Add("Crowd Surf", 0, 1, 15, Trick.Spread);
            if (player.legend == "closer") Add("Showstopper", 2, 1, 13, Trick.Encore);
        }

        private void Deal()
        {
            // Give different performers a turn and avoid duplicate moves in a hand.
            var draw = rules.Shuffle(deck);
            var titles = new HashSet<string>();
            var players = new HashSet<Musician>();
            for (int i = 0; i < Hand.Length; i++)
            {
                var card = draw.FirstOrDefault(c => !players.Contains(c.player) && !titles.Contains(c.title))
                    ?? draw.First(c => !titles.Contains(c.title));
                if (i == Hand.Length - 1 && card.cost > 1 && Hand.Take(i).All(c => c.cost > 1))
                    card = draw.First(c => c.cost == 1);
                Hand[i] = card;
                players.Add(card.player);
                titles.Add(card.title);
                card.spent = false;
                card.critical = rules.Chance(card.player.equipped.tune / 4);
            }
        }

        private void StartRound()
        {
            Round++;
            Energy = 3;
            sounds.Clear();
            Shielded = Doubled = false;
            foreach (var group in Groups) group.gained = group.request = 0;
            Target = requests[Round - 1];
            var lead = Groups[Target];
            lead.request = 12 + Round * 2 + Difficulty * 3;
            Twist = "";
            spotlight = Round == 2 ? rules.Pick(Band) : null;
            if (spotlight != null) Twist = $"Spotlight • {spotlight.name} +6 hype";
            if (Round == 3) Twist = "Chorus • three sounds +10 to all";
            if (Round == 4)
            {
                if (effect == "Sprained knee") { Energy--; Twist = "Sprained knee • 2 energy"; }
                else if (effect == "Heckler") { lead.request += 6; Twist = "Heckler • extra demand"; }
                else { Twist = "Crowd surge • two requests"; Groups[(Target + 1) % 3].request = 9; }
            }
            if (Difficulty >= 3 && Round == 3)
            {
                Groups[(Target + 2) % 3].request = 10;
                Twist = "Split room • two requests";
            }
            if (Round == Rounds && venue != "")
            {
                switch (venue)
                {
                    case "Los Angeles": case "Toronto":
                        Twist = "Live TV • impress the press";
                        Groups[2].request = Target == 2 ? 43 : 12;
                        break;
                    case "Miami": case "Vancouver":
                        Twist = "Rain delay • 2 energy"; Energy--; lead.request -= 8; break;
                    default:
                        Twist = "Hometown rivalry • reach all three";
                        foreach (var group in Groups) group.request = group == lead ? 20 : 7;
                        break;
                }
            }
            Deal();
        }

        public bool Select(int index)
        {
            if (Finished || index < 0 || index >= Groups.Length) return false;
            Target = index;
            return true;
        }

        public bool Redraw()
        {
            if (Finished || Redraws == 0 || sounds.Count != 0) return false;
            Redraws--;
            Deal();
            Status = "New hand. Your energy is unchanged.";
            return true;
        }

        public int Gain(Move card)
        {
            var m = card.player;
            int gain = card.power - 2 + (spotlight == m ? 6 : 0) + (m.talent + (strings ? 1 : 0)) / 2 + (m.stamina >= 3 ? 1 : 0)
                + (m.styles.Contains(Track.genre) ? 2 : 0) + (card.sound == Target ? 5 : 0)
                + (m.equipped.condition <= 25 ? -3 : 0) + bonus;
            gain += (int)rules.Trait(m, g => g.hit + (card.critical ? g.perfect : g.ordinary));
            if (card.critical) gain += 7;
            if (card.trick == Trick.Comeback && Groups[Target].hype < 50) gain += 10;
            return Math.Max(1, gain) * (Doubled ? 2 : 1);
        }

        private void Boost(int index, int amount)
        {
            // Requests count the performance even when approval has reached its cap.
            Groups[index].gained += amount;
            Groups[index].hype = Math.Min(100, Groups[index].hype + amount);
        }
        private void Spread(int amount)
        {
            for (int i = 0; i < Groups.Length; i++) Boost(i, amount);
        }

        public bool Play(int index)
        {
            if (Finished || index < 0 || index >= Hand.Length) return false;
            var card = Hand[index];
            if (card.spent || card.cost > Energy) return false;
            int gain = Gain(card);
            bool multiplied = Doubled;
            card.spent = true;
            Energy -= card.cost;
            Boost(Target, gain);
            Doubled = card.trick == Trick.Double || card.trick == Trick.Encore;
            if (card.trick == Trick.Spread || card.trick == Trick.Encore) Spread(4);
            if (card.trick == Trick.Refund) Energy++;
            if (card.trick == Trick.Rally) Boost(Array.IndexOf(Groups, Groups.OrderBy(g => g.hype).First()), 10);
            bool trio = sounds.Add(card.sound) && sounds.Count == 3;
            if (trio) Spread(TrioBonus);
            Status = (card.critical ? "CRITICAL   /   " : "") + (multiplied ? "×2   /   " : "") +
                card.title + "   +" + gain + " " + Groups[Target].name +
                (trio ? $"   /   THREE SOUNDS!  +{TrioBonus} to all" : Doubled ? "   /   Next card ×2" : "");
            return true;
        }

        public bool Use(string id)
        {
            if (Finished || (id == "chant" && Doubled) || !Specials.Contains(id) || !Used.Add(id)) return false;
            switch (id)
            {
                case "ballad": Boost(Target, 14); Status = "Power Ballad   /   +14 " + Groups[Target].name; break;
                case "shield": Shielded = true; Status = "Crowd Shield   /   No losses this round"; break;
                case "chant": Doubled = true; Status = "Call & Response   /   Next card ×2"; break;
                case "dive": Spread(6); Status = "Stage Dive   /   +6 to all"; break;
                default: Used.Remove(id); return false;
            }
            return true;
        }

        public bool EndRound()
        {
            if (Finished) return false;
            bool success = Ready;
            if (success) Met++;
            foreach (var group in Groups)
                group.hype = Math.Max(0, group.hype - Decay - (group.Satisfied ? 0 : Penalty));
            Status = (success ? "Request met!" : "Missed request") + "   /   " + Met + " rounds won";
            if (Round == Rounds) Finished = true;
            else StartRound();
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    public sealed class BeatNote { public double time; public int lane; public bool done; }
    public sealed class RhythmHit { public string text; public int lane; public bool perfect, hit; }
    public sealed class RhythmSession
    {
        public const double PerfectWindow = .075, TravelTime = 1.5;
        public const float HitPosition = .76f;
        public readonly Musician[] Band;
        public readonly TrackData Track;
        public readonly List<BeatNote> Notes = new List<BeatNote>();
        public readonly string[] Cards;
        public readonly bool Practice;
        public readonly HashSet<string> Used = new HashSet<string>();
        public int Hits { get; private set; }
        public int Combo { get; private set; }
        public float Crowd { get; private set; }
        public readonly string Effect;
        private readonly TourRules rules;
        private readonly float window, gain;
        private double shieldUntil;
        private int boosted;

        public RhythmSession(TourRules rules, Tour run, TrackData track, bool practice)
        {
            this.rules = rules; Track = track; Practice = practice;
            var drummer = run.Performers.FirstOrDefault(m => m.role == "Drums");
            Band = run.Performers.Where(m => m != drummer).Concat(drummer == null ? Array.Empty<Musician>() : new[] { drummer }).ToArray();
            Effect = practice ? "House crowd" : rules.Current(run).effect;
            var bonus = rules.Chemistry(run);
            Crowd = (Effect == "House crowd" ? 52 : 42) + bonus.opening + (practice ? 0 : rules.Venue(run, track).opening);
            float talent = (float)Band.Average(m => m.talent) + (run.cargo.Contains("strings") ? 1 : 0);
            window = .121f + talent * .01f - (Effect == "Sprained knee" ? .035f : 0);
            gain = 1.3f + (float)Band.Average(m => m.stamina) * .18f + bonus.hit;
            Cards = practice ? new[] { "ballad", "shield", "chant" } : run.cards.ToArray();
            var upcoming = new Stack<int>();
            for (int beat = 0; beat < track.beats.Length; beat++)
            {
                double time = track.beats[beat];
                if (time < 1.5 || time > track.duration - .7 || beat % 8 == 7) continue;
                if (upcoming.Count == 0) upcoming = new Stack<int>(rules.Shuffle(Enumerable.Range(0, Band.Length)));
                Notes.Add(new BeatNote { time = time, lane = upcoming.Pop() });
            }
        }
        public string KeyLabel(int lane) => Band[lane].role == "Drums" && lane == Band.Length - 1 ? "SPACE" : "ASDFGH"[lane].ToString();
        public double Window(int lane, double now) => window + rules.Trait(Band[lane], g => g.window) + (now < shieldUntil ? .08 : 0);
        public double Perfect(int lane, double now) => Math.Min(PerfectWindow, Window(lane, now));
        private void AddCrowd(float amount) => Crowd = Mathf.Clamp(Crowd + amount, 0, 100);
        public IEnumerable<int> Missed(double now)
        {
            foreach (var note in Notes)
            {
                if (note.done || now - note.time <= Window(note.lane, now)) continue;
                note.done = true; Combo = 0;
                AddCrowd(-(Effect == "Heckler" ? 4 : 2.6f) - rules.Trait(Band[note.lane], g => g.miss));
                yield return note.lane;
            }
        }
        public RhythmHit Hit(int lane, double now)
        {
            if (lane < 0 || lane >= Band.Length) return new RhythmHit { text = "Off beat" };
            var note = Notes.Where(n => !n.done && n.lane == lane && Math.Abs(n.time - now) <= Window(lane, now))
                .OrderBy(n => Math.Abs(n.time - now)).FirstOrDefault();
            if (note == null)
            {
                Combo = 0; AddCrowd(-1.8f - rules.Trait(Band[lane], g => g.miss));
                return new RhythmHit { lane = lane, text = "Off beat" };
            }
            note.done = true; Hits++; Combo++;
            bool perfect = Math.Abs(note.time - now) < Perfect(lane, now);
            float amount = gain + rules.Trait(Band[lane], g => g.hit) +
                (perfect ? .6f + rules.Trait(Band[lane], g => g.perfect) : rules.Trait(Band[lane], g => g.ordinary));
            AddCrowd(amount * (boosted > 0 ? 2 : 1)); boosted = Math.Max(0, boosted - 1);
            return new RhythmHit { lane = lane, hit = true, perfect = perfect,
                text = perfect ? "Perfect!" : now < note.time ? "Early · on beat" : "Late · on beat" };
        }
        public bool PlayCard(string id, double now)
        {
            if (!Cards.Contains(id) || !Used.Add(id)) return false;
            if (id == "ballad") AddCrowd(22);
            if (id == "shield") shieldUntil = now + 8;
            if (id == "chant") boosted = 5;
            return true;
        }
    }
}

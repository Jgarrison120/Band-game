using System;
using System.Linq;
using UnityEngine;

namespace LastExit
{
    [Serializable]
    public sealed class ShowRecap
    {
        public string track, review, kind, member, decision, damage;
        public int hits, notes, crowd, pay, fans, bonus;
        public bool warmup, performance;
        public int tipBoost;
        public string crowdRewards;
        public bool Pending => !string.IsNullOrEmpty(kind) && string.IsNullOrEmpty(decision);
    }

    public sealed partial class TourRules
    {
        private void WriteReview(Tour r, ShowRecap recap, bool passed)
        {
            int accuracy = 100 * recap.hits / recap.notes;
            if (!passed)
            {
                r.resultTitle = "Rough set";
                recap.review = Pick(new[] {
                    "The count-in went fine. By the second verse the room could hear two different tempos. The promoter docked your pay.",
                    "The last chorus fell apart. Someone at the back started stacking chairs before the amps went quiet.",
                    "The house lights came up early. The sound tech handed back your setlist with the last song crossed out."
                });
            }
            else if (accuracy >= 90 && recap.crowd >= 85)
            {
                r.resultTitle = "One more song!";
                recap.review = Pick(new[] {
                    "The front row sang the last chorus for you. The chant followed the band all the way out to the loading dock.",
                    "Every break landed together. The room went silent for one beat, then the whole floor jumped.",
                    "The sound tech held a mic over the rail for the last refrain. You could hear the crowd over the amps."
                });
            }
            else if (accuracy >= 65 && recap.crowd >= 60)
            {
                r.resultTitle = "Packed floor";
                recap.review = Pick(new[] {
                    "A few heads started nodding by the bar. By the last verse the bartender had to stand on a crate to see the stage.",
                    "The crowd caught the rhythm halfway through. Even the people guarding their coats joined in on the chorus.",
                    "Someone taped the set on a pocket recorder and asked for the track name before you finished packing."
                });
            }
            else
            {
                r.resultTitle = "Scraped through";
                recap.review = Pick(new[] {
                    "A shaky start cost you the back of the room. A handful of fans up front stuck with you all the way to the last chord.",
                    "The band found the groove just in time. You made the cut and left with a short list of things to rehearse.",
                    "The crowd needed a little coaxing. One table clapped along through the finish and kept the room on your side."
                });
            }
        }

        // Roll once, at settlement. The open decision and its subject live in the same save as the door pay.
        private void Backstage(Tour r, ShowRecap recap, Musician[] played, bool passed)
        {
            if (r.phase != "result" || recap.warmup) return;
            var eligible = played.Where(m => !m.isPlayer && played.Any(other => other != m && other.home < 0)).ToList();
            if (!passed)
            {
                if (eligible.Count == 0) return;
                recap.kind = "leave";
                recap.member = eligible.OrderBy(m => m.stamina).First().name;
                return;
            }
            int roll = random.Next(100);
            if (roll < 30 && Candidate(r) != null) recap.kind = "recruit";
            else if (roll < 60) recap.kind = "press";
            else if (roll < 75 && eligible.Count > 0)
            {
                recap.kind = "fight";
                recap.member = Pick(eligible).name;
            }
        }

        public bool RespondToShow(Tour r, string choice)
        {
            var recap = r.recap;
            if (r.phase != "result" || recap == null || !recap.Pending) return false;
            var member = r.crew.FirstOrDefault(m => m.name == recap.member && !m.isPlayer);
            switch (recap.kind)
            {
                case "recruit":
                    if (choice == "pass") recap.decision = "You traded numbers and left a spot on the guest list.";
                    else
                    {
                        var guest = Candidate(r);
                        if (choice != "invite" || guest == null || r.crew.Count >= 6) return false;
                        if (r.crew.Count >= r.capacity)
                        {
                            if (r.cash <= 45) return false;
                            r.capacity++;
                            r.cash -= 45;
                        }
                        guest.home = -1;
                        r.crew.Add(guest);
                        recap.decision = guest.name + " joined the band. You can play “" + GrantSong(r, guest) + "” at your next show.";
                    }
                    break;
                case "press":
                    if (choice == "interview")
                    {
                        foreach (var m in r.crew) m.stamina = Math.Max(0, m.stamina - 1);
                        r.fans += 25;
                        recap.decision = "The interview made the cover. You gained 25 fans. Each bandmate lost 1 stamina.";
                    }
                    else if (choice == "quote")
                    {
                        r.fans += 5;
                        recap.decision = "One good quote got you into the gig roundup. You gained 5 fans.";
                    }
                    else return false;
                    break;
                case "fight":
                    if (member == null || (choice != "clinic" && choice != "rest")) return false;
                    if (choice == "clinic")
                    {
                        if (r.cash <= 35) return false;
                        r.cash -= 35;
                        member.injuredShows = 1;
                    }
                    else member.injuredShows = 2;
                    recap.decision = member.name + " will miss " + (member.injuredShows == 1 ? "the next show." : "the next two shows.") +
                        " Warm-up sets count toward recovery.";
                    break;
                case "leave":
                    if (member == null) return false;
                    if (choice == "stay")
                    {
                        if (r.cash <= 40) return false;
                        r.cash -= 40;
                        recap.decision = member.name + " took the $40 advance and agreed to stay.";
                    }
                    else if (choice == "goodbye")
                    {
                        r.crew.Remove(member);
                        recap.decision = member.name + " left the band. Their songs stay on your setlist.";
                    }
                    else return false;
                    break;
                default: return false;
            }
            return true;
        }

        public bool CloseRecap(Tour r)
        {
            if (r.recap == null || r.recap.Pending) return false;
            r.recap = null;
            if (r.phase == "result") r.phase = "map";
            return true;
        }
    }
}

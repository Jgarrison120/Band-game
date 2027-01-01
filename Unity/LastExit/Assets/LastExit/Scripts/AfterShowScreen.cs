using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private void AfterShow()
        {
            Display("after-show", "");
            var recap = Run.recap;
            var stop = Rules.Current(Run);
            var track = Data.Track(recap.track);
            var page = Element("shop-page after-show");
            page.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/setup-wall"));
            screen.Add(page);
            page.Add(StopHeader());
            var spread = Element("shop-body");
            page.Add(spread);

            var ticket = Element("set-review");
            Paper(ticket);
            spread.Add(ticket);
            string night = recap.warmup ? "WARM-UP" : stop.type == "final" ? "HEADLINER" : "LIVE";
            ticket.Add(Text($"{night}  /  {stop.city.ToUpperInvariant()}, {stop.abbr}   •   SHOW {Run.shows:00}", "set-issue"));
            ticket.Add(Text(Run.resultTitle.ToUpperInvariant(), "set-title"));
            ticket.Add(Text(track.title + "   /   " + Rules.Venue(Run, track).name, "set-song"));
            ticket.Add(Text(recap.review, "set-copy"));
            var score = Element("set-stats");
            ticket.Add(score);
            void Stat(string caption, string value)
            {
                var box = Element("set-stat");
                box.Add(Text(value, "set-number"));
                box.Add(Text(caption, "set-key"));
                score.Add(box);
            }
            Stat("CROWD", recap.crowd + "%");
            if (recap.performance) Stat("ROUNDS WON", recap.hits + "/" + recap.notes);
            else Stat($"HITS  {recap.hits}/{recap.notes}", Mathf.RoundToInt(100f * recap.hits / recap.notes) + "%");
            Stat("DOOR PAY", recap.pay < 0 ? "-$" + -recap.pay : "$" + recap.pay);
            Stat("FANS", "+" + recap.fans);
            if (!string.IsNullOrEmpty(recap.crowdRewards)) ticket.Add(Text(recap.crowdRewards, "set-key"));
            if (recap.bonus > 0) ticket.Add(Text("HEADLINER BONUS   +$" + recap.bonus, "set-bonus"));

            if (!string.IsNullOrEmpty(recap.damage))
                ticket.Add(Button("Gear damage · View report", () => ShowPopup("Instrument report", p =>
                {
                    p.Add(Text(recap.damage));
                    p.Add(Button("Instruments", () => { ClosePopup(); Inventory("instruments"); }));
                })));
            if (Merch.CanOpen(Run, stop)) ticket.Add(Button("Work the table", OpenMerch, true));
            else if (stop.merchDone) ticket.Add(Text("MERCH TABLE CLOSED", "set-key"));
            var story = Element("backstage");
            spread.Add(story);
            var actions = Element("shop-footer");
            page.Add(actions);
            actions.Add(Text(footer.text, "shop-checkpoint"));
            actions.Add(Element("choice-space"));
            void Choice(string id, string caption, bool primary = false, bool enabled = true)
            {
                if (!recap.Pending) return;
                var button = Button(caption, () => Mutate(() => Rules.RespondToShow(Run, id)), primary, enabled);
                button.name = "backstage-" + id;
                actions.Add(button);
            }
            void Feature(int index, string headline, string storyText)
            {
                string artwork = index switch { -1 => "show-crowd", 1 => "encore-journalist", _ => "encore-print" };
                var photo = Art(artwork, "backstage-print");
                if (artwork == "encore-print")
                    photo.uv = new Rect(index % 2 * .5f + .003f, index < 2 ? .503f : .003f, .494f, .494f);
                photo.scaleMode = ScaleMode.ScaleAndCrop;
                story.Add(photo);
                story.Add(Text(headline, "backstage-title"));
                story.Add(Text(string.IsNullOrEmpty(recap.decision) ? storyText : recap.decision, "backstage-body"));
            }

            switch (recap.kind)
            {
                case "recruit":
                    var guest = stop.candidate;
                    bool full = Run.crew.Count >= Run.capacity;
                    string info = recap.Pending ? $"{guest.Ability} {guest.name} wants in. {guest.role}  /  {Data.Genre(guest.genre).name}. " +
                        (full ? "You can make room in Band & gear." : "They bring “" + Rules.MemberSong(Run, guest).title + "”.") : "";
                    Feature(0, "ONE MORE IN THE VAN?", info);
                    if (recap.Pending)
                        actions.Add(Button("Meet " + guest.name, () => MemberProfile(guest, false)));
                    Choice("pass", "Pass");
                    Choice("invite", full ? "Fit seat & invite · $45" : "Invite to band", true,
                        Run.crew.Count < 6 && (!full || Run.cash > 45));
                    break;
                case "press":
                    Feature(1, "ON THE RECORD", "A journalist in the crowd wants a story for the local zine. Keep the whole band late for an interview or give them a quick quote?");
                    Choice("quote", "Quick quote · +5 fans");
                    Choice("interview", "Interview · +25 fans / -1 stamina", true);
                    break;
                case "fight":
                    Feature(2, "TROUBLE AT THE RAIL", "A fight broke out during load-out. " + recap.member +
                        " hurt their wrist breaking it up. A clinic visit cuts the time off to one show.");
                    Choice("rest", "Rest · Miss 2 shows");
                    Choice("clinic", "Clinic · $35 / Miss 1 show", true, Run.cash > 35);
                    break;
                case "leave":
                    Feature(3, "BAGS PACKED", recap.member + " is tired of playing for an empty tip jar. They want an advance tonight or a ride to the bus station.");
                    Choice("goodbye", "Let them go");
                    Choice("stay", "Pay $40 to stay", true, Run.cash > 40);
                    break;
                default:
                    if (Run.phase == "lost") Feature(-1, "END OF THE ROAD", Run.cash <= 0 ?
                        "The last bill emptied the tour fund." : "You missed the headliner contract. The promoter has booked another band.");
                    else if (Run.phase == "encore") Feature(-1, "CONTRACT COMPLETE", "The headliner bonus has cleared. The next call is yours. Take a bow or book another country.");
                    else if (recap.warmup) Feature(-1, "SOUNDCHECK OVER", "The opening slot is done. Check the booking desk and see who’s ready for the finale.");
                    else Feature(-1, "LAST CALL", "The crew coils the cables and rolls the amps out back. One last sweep for lost picks, then it’s back on the road.");
                    break;
            }
            if (!recap.Pending)
            {
                var next = Button(Run.phase == "result" ? "Back to map" : "Tour report",
                    () => Mutate(() => Rules.CloseRecap(Run)), true);
                next.name = "close-recap";
                actions.Add(next);
            }
        }
    }
}

using System.Linq;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private void Roster(VisualElement parent, bool recruiting, bool hiringDrummer = false)
        {
            var roster = Element("roster-grid"); parent.Add(roster);
            for (int i = 0; i < Run.crew.Count; i++)
            {
                var m = Run.crew[i];
                var card = Button("", () => MemberProfile(m, recruiting, "items", hiringDrummer));
                card.name = "band-member-" + i; card.tooltip = m.name + " · " + m.role + " · view member card";
                card.AddToClassList("roster-card"); card.EnableInClassList("main-character", m.isPlayer);
                card.Add(Portrait(m)); var summary = Element("roster-summary"); card.Add(summary);
                summary.Add(Text((string.IsNullOrEmpty(m.legend) ? "" : "★ ") + m.name + (m.isPlayer ? " · YOU" : ""), "roster-name"));
                summary.Add(Text(m.role + " · " + Data.Genre(m.genre).name, "muted"));
                summary.Add(Text(m.Status, m.Ready ? "muted" : "chip"));
                if (!recruiting && !hiringDrummer)
                    summary.Add(Text($"Tune {m.equipped.tune}   /   Wear {100 - m.equipped.condition}%", "roster-gear"));
                roster.Add(card);
            }
        }

        private void Recruitment(VisualElement panel)
        {
            var encounter = Rules.Event(Run); var guest = Rules.Candidate(Run);
            if (guest == null)
            {
                panel.Add(Text(encounter.body));
                panel.Add(Button("Trade numbers", () => Mutate(() => Rules.Choose(Run, "pass")))); return;
            }
            bool full = Run.crew.Count >= Run.capacity;
            panel.Add(Text(full ? "The band is full. Inspect a member below to make room, or fit another seat when available." : "Meet the musician and inspect your current band before inviting them."));
            var layout = Element("recruitment-layout"); panel.Add(layout);
            var newcomer = Element("recruit-candidate"); layout.Add(newcomer);
            newcomer.Add(Portrait(guest)); newcomer.Add(Text(guest.name, "card-title"));
            if (guest.Ability != "") newcomer.Add(Text(guest.Ability, "chip"));
            newcomer.Add(Text(guest.role + " · " + Data.Genre(guest.genre).name));
            newcomer.Add(Text("Brings " + Rules.MemberSong(Run, guest).title, "muted"));
            newcomer.Add(Button("View candidate", () => MemberProfile(guest, true)));
            var lineup = Element("recruit-lineup"); layout.Add(lineup);
            lineup.Add(Text("Current band · " + Run.crew.Count + "/" + Run.capacity, "card-title"));
            Roster(lineup, true);
            var invite = encounter.choices.First(c => c.id == "recruit");
            var buttons = Actions(panel);
            if (Run.crew.Count < 6) buttons.Add(Button(invite.label, () => Mutate(() => Rules.Choose(Run, "recruit")), true, invite.enabled));
            buttons.Add(Button("Trade numbers", () => Mutate(() => Rules.Choose(Run, "pass"))));
        }

        private void MemberProfile(Musician member, bool recruiting, string tab = "items", bool hiringDrummer = false)
        {
            bool inBand = Run.crew.Contains(member);
            ShowPopup(member.name, p =>
            {
                p.AddToClassList("member-profile");
                var identity = Element("member-card profile-identity"); p.Add(identity);
                var portrait = Portrait(member); portrait.AddToClassList("profile-portrait"); identity.Add(portrait);
                var stats = Element("member-details"); identity.Add(stats);
                stats.Add(Text(member.injuredShows > 0 ? "INJURED · " + member.Recovery :
                    member.isPlayer ? "MAIN CHARACTER" : inBand ? "BAND MEMBER" : "RECRUIT", "eyebrow"));
                stats.Add(Text(member.role + " · " + Data.Genre(member.genre).name, "card-title"));
                stats.Add(Text($"Talent {member.talent} · Stamina {member.stamina}/{member.maxStamina} · Charisma {member.charisma}"));
                if (member.Ability != "") stats.Add(Text(member.Ability, "chip"));
                if (member.home >= 0) stats.Add(Text("Hometown · " + Run.nodes[member.home].city, "muted"));
                else stats.Add(Text(member.isPlayer ? "Your character stays for the full tour." : "No hometown departure scheduled.", "muted"));
                var tabs = Actions(p);
                tabs.Add(Button("Items", () => MemberProfile(member, recruiting, "items", hiringDrummer), tab == "items"));
                tabs.Add(Button("Styles & perks", () => MemberProfile(member, recruiting, "styles", hiringDrummer), tab == "styles"));
                var content = Element("profile-content"); p.Add(content);
                if (tab == "items")
                {
                    var items = member.items ?? new System.Collections.Generic.List<string>();
                    if (items.Count == 0) content.Add(Text("No personal items."));
                    else Paged(content, items, 3, (host, item) =>
                    {
                        var product = Data.products.FirstOrDefault(v => v.id == item);
                        host.Add(Text(product == null ? item : product.name, "body"));
                    });
                    content.Add(Text(member.equipped.Stats, "chip"));
                    content.Add(Text("Can play " + string.Join(" / ", member.learned) + " · Manage gear in Instruments.", "muted"));
                }
                else Paged(content, member.styles.Distinct().ToList(), 1, (host, id) =>
                {
                    var genre = Data.Genre(id); host.Add(Text(genre.name, "card-title"));
                    host.Add(Text(genre.perk)); host.Add(Text(genre.drawback));
                });
                if (inBand)
                {
                    if (member.isPlayer) p.Add(Text("You are the main character and cannot part ways with your own band.", "muted"));
                    else if (Rules.CanPartWays(Run, member))
                    {
                        var actions = Actions(p);
                        if (hiringDrummer)
                            actions.Add(Button("Part ways & hire drummer · $65", () =>
                            {
                                if (!Rules.Hire(Run, Run.crew.IndexOf(member))) return;
                                ClosePopup(); Save(); RenderTour(); BookingDesk();
                            }, true, Run.cash > 65));
                        if (recruiting && Run.crew.Count >= Run.capacity && Rules.CanRecruit(Run))
                        {
                            var guest = Rules.Candidate(Run);
                            actions.Add(Button("Part ways & recruit " + guest.name, () =>
                            {
                                if (!Rules.ReplaceWithCandidate(Run, member)) return;
                                ClosePopup(); Save(); RenderTour();
                            }, true));
                        }
                        actions.Add(Button("Part ways", () => ConfirmParting(member, recruiting, hiringDrummer)));
                    }
                }
            });
        }

        private void ConfirmParting(Musician member, bool recruiting, bool hiringDrummer)
        {
            ShowPopup("Part ways with " + member.name + "?", p =>
            {
                p.Add(Text("They will leave with their personal gear. Songs already learned stay in your setlist."));
                var actions = Actions(p);
                actions.Add(Button("Confirm parting", () =>
                {
                    if (!Rules.PartWays(Run, member)) return;
                    ClosePopup(); Save();
                    if (hiringDrummer) { RenderTour(); BookingDesk(); }
                    else if (recruiting) RenderTour(); else Inventory("band");
                }, true));
                actions.Add(Button("Keep in band", () => MemberProfile(member, recruiting, "items", hiringDrummer)));
            });
        }
        private void DrummerReplacement()
        {
            ShowPopup("Choose a drummer replacement", p =>
            {
                p.AddToClassList("roster-modal");
                p.Add(Text("Inspect a member’s stats and gear before hiring the drummer. Your main character stays."));
                Roster(p, false, true);
                p.Add(Button("Back to booking desk", BookingDesk));
            });
        }
    }
}

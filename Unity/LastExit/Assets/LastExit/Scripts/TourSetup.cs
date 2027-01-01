using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private static readonly string[] NormalSteps = { "Band", "Character", "Bandmate", "Country", "Route", "Booking" };
        private static readonly string[] StarterSteps = { "Band", "Country", "Route", "Booking" };
        private const string SetupArt = "LastExit/Art/setup-";
        private Musician DraftPlayer() => Rules.CreateMainCharacter(draftPlayerName, draftPortrait, draftPlayerGenre, draftRole);
        private bool ValidPartner() => !string.IsNullOrWhiteSpace(draftPlayerName) && draftCandidates != null && draftPartner >= 0 &&
            draftPartner < draftCandidates.Count && !string.Equals(draftCandidates[draftPartner].name, draftPlayerName.Trim(), StringComparison.OrdinalIgnoreCase);

        private bool CanOpenStep(int step)
        {
            int country = draftMode == "normal" ? 3 : 1;
            if (draftMode == "normal" && step >= 2 && (!characterConfirmed || string.IsNullOrWhiteSpace(draftPlayerName) ||
                (step > 2 && !ValidPartner()))) return false;
            return step <= country || (countryConfirmed && draftRoutes != null && (step == country + 1 || ValidRoute()));
        }

        private VisualElement SetupSheet(string[] steps, string heading, string detail)
        {
            bool international = steps == null;
            Display(international ? "routes" : "setup", "");
            var sheet = Element("booking-sheet");
            sheet.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(SetupArt + "wall"));
            screen.Add(sheet);
            var top = Element("booking-top"); sheet.Add(top);
            top.Add(Art("wordmark", "booking-logo"));
            if (international)
            {
                top.Add(Text($"{Run.name}   /   ${Run.cash}   /   {Run.fans} fans", "leg-summary"));
                top.Add(Button("Band & gear", () => Inventory("band")));
            }
            else
            {
                var tabs = Element("booking-steps"); top.Add(tabs);
                for (int i = 0; i < steps.Length; i++)
                {
                    int index = i;
                    tabs.Add(Button(steps[i], () => { setupStep = index; Setup(); }, i == setupStep, CanOpenStep(i)));
                }
            }
            top.Add(Button("Settings", Settings));
            var lead = Element("booking-lead"); sheet.Add(lead);
            lead.Add(Text(international ? $"LEG {Run.legNumber:00}" : $"{setupStep + 1:00} / {steps.Length:00}", "step-number"));
            lead.Add(Text(heading.ToUpperInvariant(), "booking-heading"));
            lead.Add(Text(detail, "booking-detail"));
            return sheet;
        }

        private void Setup()
        {
            bool normal = draftMode == "normal";
            var steps = normal ? NormalSteps : StarterSteps;
            while (setupStep > 0 && !CanOpenStep(setupStep)) setupStep--;
            string step = steps[setupStep];
            var (title, detail) = step switch
            {
                "Band" => ("Start a tour", "Name your band and choose how to start."),
                "Character" => ("Create your character", "Choose your portrait, sound and place in the band."),
                "Bandmate" => ("Pick a bandmate", "Each musician brings a song in their genre."),
                "Country" => ("Pick your ride", "Choose a country and vehicle. Your starting city is random."),
                "Route" => ("Choose a route", Data.Country(draftCountry).name + "   /   " + Data.Vehicle(draftVehicle).name),
                _ => ("Book the finale", "Meet the entry requirements before the last stop. Hit both show targets to earn the bonus.")
            };
            var sheet = SetupSheet(steps, title, detail);
            var body = Element("booking-body"); sheet.Add(body);
            switch (step)
            {
                case "Band": BandOptions(body, normal); break;
                case "Character": CharacterCreator(body); break;
                case "Bandmate": StartingBandmate(body); break;
                case "Country": CountryOptions(body); break;
                case "Route": DraftRoutePicker(body); break;
                case "Booking": ContractOptions(body); break;
            }
            var nav = Element("booking-nav"); sheet.Add(nav);
            nav.Add(Button(setupStep == 0 ? "Main menu" : "Previous", () =>
            {
                if (setupStep == 0) Menu();
                else { setupStep--; Setup(); }
            }));
            string summary = normal ? "Normal   /   2 musicians   /   1 show card" : "Starter   /   3 musicians   /   3 show cards";
            if (step == "Booking")
            {
                var route = draftRoutes[draftRoute];
                summary = $"{route.nodes[0].city} → {route.finish}   /   {route.stops} stops   /   {Data.Vehicle(draftVehicle).name}";
            }
            nav.Add(Text(summary + "   /   $350 tour fund", "booking-summary"));
            setupNext = Button(step == "Booking" ? "Book the tour" : "Next", () =>
            {
                if (step == "Character")
                {
                    characterConfirmed = true;
                    if (draftCandidates == null) draftCandidates = Rules.StartingCandidates(DraftPlayer());
                }
                if (step == "Country")
                {
                    countryConfirmed = true;
                    if (draftRoutes == null) draftRoutes = Rules.RouteOptions(draftCountry);
                }
                if (step != "Booking") { setupStep++; Setup(); return; }
                if (Run != null && Run.phase != "won" && Run.phase != "lost")
                    ShowPopup("Replace checkpoint?", p =>
                    {
                        p.Add(Text("This replaces the saved tour for " + Run.name + "."));
                        p.Add(Button("Replace and start", () => { ClosePopup(); BeginTour(); }, true));
                    });
                else BeginTour();
            }, true, step != "Route" || ValidRoute());
            nav.Add(setupNext);
            if (step == "Character") setupNext.SetEnabled(!string.IsNullOrWhiteSpace(draftPlayerName));
            if (step == "Bandmate") setupNext.SetEnabled(ValidPartner());
        }

        private static void Paper(VisualElement el)
        {
            el.AddToClassList("booking-paper");
            el.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(SetupArt + "paper"));
        }

        private Button Choice(VisualElement row, string id, string tip, bool selected, Action choose, string classes)
        {
            var card = Button("", choose);
            card.name = id; card.tooltip = tip;
            card.AddToClassList("booking-option"); card.AddToClassList(classes);
            card.EnableInClassList("selected", selected); row.Add(card);
            return card;
        }

        private void MarkChoice(VisualElement card, bool selected, string prompt)
        {
            card.Add(Text(selected ? "★   SELECTED" : prompt, "booking-mark"));
        }

        private void BandOptions(VisualElement body, bool normal)
        {
            body.AddToClassList("band-options");
            var flyer = Element("band-flyer"); Paper(flyer); body.Add(flyer);
            flyer.Add(Text("★    LIVE ON TOUR    ★", "flyer-kicker"));
            var headline = Text("", "flyer-headline"); headline.enableRichText = false; flyer.Add(headline);
            flyer.Add(Art("setup-mic", "flyer-mic"));
            flyer.Add(Text(normal ? "TWO-PIECE   /   DEBUT TOUR" : Data.Genre(draftGenre).name.ToUpperInvariant() + " TRIO   /   DEBUT TOUR", "flyer-bill"));
            void PrintName(string value)
            {
                headline.text = (string.IsNullOrWhiteSpace(value) ? "Dead Air Club" : value.Trim()).ToUpperInvariant();
                headline.style.fontSize = headline.text.Length <= 14 ? 32 : headline.text.Length <= 22 ? 24 : 18;
            }
            PrintName(draftName);
            var fields = Element("band-fields"); body.Add(fields);
            fields.Add(Text("BAND NAME", "booking-label"));
            var name = new TextField { name = "band-name", value = draftName, maxLength = 32, tooltip = "Band name" };
            name.RegisterValueChangedCallback(e => { draftName = e.newValue; PrintName(draftName); });
            fields.Add(name);
            fields.Add(Text("STARTING LINEUP", "booking-label"));
            void Mode(string id, string title, string description)
            {
                bool selected = draftMode == id;
                var card = Choice(fields, "mode-" + id, title, selected, () => { draftMode = id; Setup(); }, "mode-choice");
                card.Add(Text(selected ? "★" : "○", "mode-star"));
                var copy = Element("mode-copy"); card.Add(copy);
                copy.Add(Text(title, "mode-heading")); copy.Add(Text(description, "mode-detail"));
            }
            Mode("normal", "NORMAL", "Create your character and pick a bandmate. Start with Power Ballad and an open seat.");
            Mode("starter", "STARTER", "Pick a genre for a trio. Get Power Ballad, Crowd Shield and Call & Response.");
            if (normal) return;
            var genres = Element("starter-genres"); fields.Add(genres);
            foreach (var g in Data.genres) genres.Add(Button(g.name, () => { draftGenre = g.id; Setup(); }, draftGenre == g.id));
            GenreNotes(fields, draftGenre);
        }

        private void GenreNotes(VisualElement parent, string genre)
        {
            var g = Data.Genre(genre);
            parent.Add(Text(g.perk + "    /    " + g.drawback, "genre-notes"));
        }

        private void Figures(VisualElement parent, params (string label, int value)[] stats)
        {
            var line = Element("booking-figures"); parent.Add(line);
            foreach (var (label, value) in stats)
            {
                var cell = Element("booking-figure"); line.Add(cell);
                cell.Add(Text(value.ToString(), "figure-number")); cell.Add(Text(label, "figure-label"));
            }
        }

        private void CharacterCreator(VisualElement body)
        {
            body.AddToClassList("character-editor");
            var gallery = Element("portrait-gallery"); body.Add(gallery);
            for (int i = 0; i < Data.members.Length; i++)
            {
                int index = i;
                var tile = Choice(gallery, "portrait-" + i, "Choose portrait " + (i + 1), i == draftPortrait,
                    () => { draftPortrait = index; Setup(); }, "portrait-choice");
                tile.Add(Portrait(new Musician { portrait = i, genre = draftPlayerGenre }));
                if (i == draftPortrait) tile.Add(Text("★", "portrait-star"));
            }
            var fields = Element("character-fields"); Paper(fields); body.Add(fields);
            fields.Add(Text("ARTIST PASS", "pass-heading"));
            var name = new TextField("Name") { name = "player-name", value = draftPlayerName, maxLength = 24 };
            name.RegisterValueChangedCallback(e =>
            {
                draftPlayerName = e.newValue;
                setupNext.SetEnabled(!string.IsNullOrWhiteSpace(draftPlayerName));
                int i = 0;
                foreach (var tab in screen.Q(className: "booking-steps").Query<Button>().ToList()) tab.SetEnabled(CanOpenStep(i++));
            });
            fields.Add(name);
            var genres = Data.genres.ToList();
            var genre = new DropdownField("Genre", genres.Select(g => g.name).ToList(), genres.FindIndex(g => g.id == draftPlayerGenre)) { name = "player-genre" };
            genre.RegisterValueChangedCallback(e => { draftPlayerGenre = genres[genre.index].id; Setup(); }); fields.Add(genre);
            var roles = Data.members.Select(m => m.role).Distinct().ToList();
            var role = new DropdownField("Band position", roles, roles.IndexOf(draftRole)) { name = "player-role" };
            role.RegisterValueChangedCallback(e => draftRole = e.newValue); fields.Add(role);
            Figures(fields, ("TALENT", 4), ("STAMINA", 5), ("CHARISMA", 3));
            GenreNotes(fields, draftPlayerGenre);
            fields.Add(Text("Your character stays with the band for the whole tour.", "pass-note"));
        }

        private void StartingBandmate(VisualElement body)
        {
            body.AddToClassList("pass-row");
            var songs = new Tour();
            Rules.GrantSong(songs, DraftPlayer());
            for (int i = 0; i < draftCandidates.Count; i++)
            {
                int index = i; var m = draftCandidates[i];
                bool available = !string.Equals(m.name, draftPlayerName.Trim(), StringComparison.OrdinalIgnoreCase);
                bool selected = available && i == draftPartner;
                var card = Choice(body, "choose-bandmate-" + i, "Choose " + m.name, selected,
                    () => { draftPartner = index; Setup(); }, "founder-card");
                Paper(card); card.SetEnabled(available);
                card.Add(Portrait(m));
                card.Add(Text(m.name, "card-title"));
                card.Add(Text(m.role + "   /   " + Data.Genre(m.genre).name, "pass-role"));
                Figures(card, ("TALENT", m.talent), ("STAMINA", m.stamina), ("CHARISMA", m.charisma));
                card.Add(Text("♪   " + Rules.MemberSong(songs, m).title, "pass-track"));
                MarkChoice(card, selected, available ? "CHOOSE " + m.name.ToUpperInvariant() : "NAME ALREADY TAKEN");
            }
        }

        private void CountryOptions(VisualElement body)
        {
            var countries = Element("country-row"); body.Add(countries);
            foreach (var c in Data.countries)
            {
                var option = Choice(countries, "country-" + c.id, c.name, c.id == draftCountry,
                    () => ChangeDraftCountry(c.id), "country-choice");
                option.Add(Text(c.name.ToUpperInvariant(), "mode-heading"));
                option.Add(Text(c.id == "US" ? "Finale in California, New York or Florida" : "Finale in Vancouver, Toronto or Montreal", "mode-detail"));
            }
            var vehicles = Element("fleet-grid"); body.Add(vehicles);
            foreach (var v in Data.vehicles)
            {
                bool unlocked = Garage.Unlocked(v.id);
                var card = Choice(vehicles, "vehicle-" + v.id, v.perk, v.id == draftVehicle,
                    () => { if (unlocked) { draftVehicle = v.id; Setup(); } }, "vehicle-card");
                Paper(card);
                card.SetEnabled(unlocked);
                var art = new VehicleView(v.id, null);
                art.AddToClassList("vehicle-preview"); card.Add(art);
                var info = Element("vehicle-info"); card.Add(info);
                info.Add(Text(v.name.ToUpperInvariant(), "vehicle-title"));
                info.Add(Text($"{v.mpg} MPG  /  {v.seats} seats  /  {v.trunk} cargo", "vehicle-stats"));
                info.Add(Text(unlocked ? (v.id == "van" ? v.perk : $"{v.speed} mph") : v.perk, "vehicle-stats"));
                MarkChoice(info, v.id == draftVehicle, unlocked ? "CHOOSE" : "LOCKED");
            }
        }

        private void ContractOptions(VisualElement body)
        {
            body.AddToClassList("pass-row");
            foreach (var t in Data.contracts)
            {
                var card = Choice(body, "contract-" + t.id, t.name, t.id == draftContract,
                    () => { draftContract = t.id; Setup(); }, "contract-card");
                Paper(card);
                card.Add(Text(t.name, "card-title"));
                card.Add(Text("$" + t.reward + " BONUS", "contract-reward"));
                card.Add(Text("AT THE DOOR", "terms-heading"));
                Term("Cash after fuel", "$" + t.cash);
                Term("Local fans", t.fans.ToString());
                Term("Lineup", t.drummer ? "Drummer" : "Any");
                Term("Gear", t.strings ? "Fresh strings" : "Any");
                card.Add(Text("FINAL SHOW", "terms-heading"));
                Term("Crowd", t.crowd + "%");
                Term("Notes hit", t.accuracy + "%");
                MarkChoice(card, t.id == draftContract, "CHOOSE CONTRACT");

                void Term(string caption, string value)
                {
                    var line = Element("contract-term"); card.Add(line);
                    line.Add(Text(caption, "term-label")); line.Add(Text(value, "term-value"));
                }
            }
        }
    }
}

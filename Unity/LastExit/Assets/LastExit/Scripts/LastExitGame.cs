using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    [RequireComponent(typeof(AudioSource))]
    public sealed partial class LastExitGame : MonoBehaviour
    {
        public Tour Run { get; private set; }
        public Catalog Data { get; private set; }
        public TourRules Rules { get; private set; }
        public string ScreenName { get; private set; }
        public RhythmSession Session { get; private set; }
        private VisualElement root, screen, popup, stage;
        private Label footer, crowdLabel, comboLabel, clockLabel, judgment;
        private ProgressBar meter;
        private AudioSource audioSource;
        private PanelSettings runtimePanel;
        private readonly List<VisualElement> lanes = new List<VisualElement>(), outerZones = new List<VisualElement>(), goldZones = new List<VisualElement>(), crowdGroups = new List<VisualElement>();
        private readonly Dictionary<BeatNote, VisualElement> noteElements = new Dictionary<BeatNote, VisualElement>();
        private readonly HashSet<KeyCode> held = new HashSet<KeyCode>();
        private readonly Dictionary<string, Button> cardButtons = new Dictionary<string, Button>();
        private string draftName = "Dead Air Club", draftCountry = "US", draftVehicle = "van", draftMode = "normal", draftGenre = "punk", draftContract = "club", inventoryTab = "band";
        private string draftPlayerName = "Alex", draftPlayerGenre = "punk", draftRole = "Vocals";
        private int draftPortrait, draftPartner = -1;
        private bool characterConfirmed;
        private List<Musician> draftCandidates;
        private Button setupNext;
        private int setupStep;
        private bool paused, transition, motion, openedMenu;
        private float startedAt;
        private AudioClip preview;

        private void Awake()
        {
            DisplaySettings.ApplySavedMode();
            Data = Catalog.Load(); Rules = new TourRules(Data); Run = Checkpoint.Load(Data);
            motion = PlayerPrefs.GetInt("LastExit.Motion", 1) == 1;
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.volume = PlayerPrefs.GetFloat("LastExit.Volume", .75f);
            audioSource.mute = PlayerPrefs.GetInt("LastExit.Mute", 0) == 1;
            var document = gameObject.AddComponent<UIDocument>();
            // An authored panel asset brings Unity's default text and ICU resources into player builds.
            var template = Resources.Load<PanelSettings>("LastExit/UI/RuntimePanel");
            if (template == null) throw new InvalidOperationException("RuntimePanel is missing. Run MigrationSetup.Prepare in the Editor.");
            runtimePanel = Instantiate(template);
            document.panelSettings = runtimePanel;
            root = document.rootVisualElement;
            root.AddToClassList("app");
            root.styleSheets.Add(Resources.Load<StyleSheet>("LastExit/UI/Game"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("LastExit/UI/TourSetup"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("LastExit/UI/Shop"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("LastExit/UI/Road"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("LastExit/UI/AfterShow"));
            root.focusable = true;
            root.RegisterCallback<GeometryChangedEvent>(_ => root.EnableInClassList("compact", root.resolvedStyle.width < 1000 || root.resolvedStyle.height < 650));
            root.RegisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyUpEvent>(e => held.Remove(e.keyCode));
            var header = Element("header");
            header.Add(Art("wordmark", "wordmark")); header.Add(Text("BAND TOUR ROGUELIKE", "eyebrow"));
            var utilities = Element("row utilities");
            utilities.Add(Button("Settings", Settings));
            header.Add(utilities); root.Add(header);
            screen = Element("screen"); root.Add(screen);
            footer = Text("CHECKPOINTS AT TOUR STOPS", "footer"); root.Add(footer);
            StartRadio(); Menu();
        }
        private VisualElement Element(string classes)
        { var el = new VisualElement(); foreach (string c in classes.Split(' ')) el.AddToClassList(c); return el; }
        private Label Text(string text, string classes = "body")
        { var label = new Label(text); foreach (string c in classes.Split(' ')) label.AddToClassList(c); return label; }
        private Button Button(string text, Action action, bool primary = false, bool enabled = true)
        {
            var button = new Button(action) { text = text, tooltip = text };
            button.AddToClassList(primary ? "primary" : "secondary"); button.SetEnabled(enabled); return button;
        }
        private Image Art(string name, string classes)
        {
            var image = new Image { image = Resources.Load<Texture2D>("LastExit/Art/" + name), scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            foreach (string c in classes.Split(' ')) image.AddToClassList(c); return image;
        }
        private Image Portrait(Musician m)
        {
            var image = Art("portraits/crew-" + m.genre, "portrait");
            image.uv = new Rect((m.portrait % 4) * .25f + .003f, (m.portrait < 4 ? .5f : 0) + .006f, .244f, .488f);
            image.scaleMode = ScaleMode.ScaleAndCrop; return image;
        }
        private void Display(string name, string title, string subtitle = "")
        {
            StopPreview(); HideStopCard(); ScreenName = name; root.EnableInClassList("map-mode", name == "map" || name == "routes"); screen.Clear();
            root.EnableInClassList("opening-mode", name == "menu");
            bool booking = name == "setup";
            root.EnableInClassList("setup-mode", booking);
            bool roadside = name == "inventory" || name == "soundcheck" || name == "shop" || name == "event" || name == "merch" || name == "travel" || name == "after-show";
            root.EnableInClassList("shop-mode", roadside);
            if (booking || name == "routes" || name == "map" || name == "menu" || roadside) return;
            var heading = Element("heading");
            var copy = Element("heading-copy"); copy.Add(Text(subtitle.ToUpperInvariant(), "eyebrow")); copy.Add(Text(title, "title")); heading.Add(copy);
            if (Run != null && name != "menu" && name != "setup")
            {
                var hud = Element("row hud");
                hud.Add(Text("$" + Math.Max(0, Run.cash) + "  ·  " + Run.fans + " fans  ·  " + Run.crew.Count + "/" + Run.capacity, "chip"));
                if (name != "show") hud.Add(Button("Band & gear", () => Inventory("band")));
                heading.Add(hud);
            }
            screen.Add(heading);
        }
        private VisualElement Panel() { var panel = Element("panel"); screen.Add(panel); return panel; }
        private VisualElement Actions(VisualElement parent) { var row = Element("row actions"); parent.Add(row); return row; }
        private void Save()
        {
            try { Checkpoint.Save(Run); Garage.Record(Run); footer.text = "CHECKPOINT SAVED"; }
            catch (Exception e) { footer.text = "SAVE UNAVAILABLE"; Debug.LogError(e); ShowPopup("Save unavailable", p => p.Add(Text(e.Message))); }
        }
        private void Mutate(Func<bool> action)
        { if (action()) { Save(); RenderTour(); } }
        private void ShowPopup(string title, Action<VisualElement> content)
        {
            if (popup != null) popup.RemoveFromHierarchy();
            if (Session != null) PauseAudio();
            popup = Element("modal-shade"); var box = Element("modal");
            var heading = Element("row"); heading.Add(Text(title, "section-title")); heading.Add(Button("Close", ClosePopup)); box.Add(heading);
            content(box); popup.Add(box); root.Add(popup);
        }
        private void ClosePopup()
        {
            popup?.RemoveFromHierarchy(); popup = null; StopPreview();
            if (Session != null) ResumeAudio();
        }
        private void Paged<T>(VisualElement parent, IList<T> source, int count, Action<VisualElement, T> render)
        {
            var holder = Element("page-content"); parent.Add(holder);
            var navigation = Element("row pagination"); parent.Add(navigation);
            int localPage = 0;
            Action update = null;
            update = () =>
            {
                holder.Clear(); navigation.Clear();
                foreach (var item in source.Skip(localPage * count).Take(count)) render(holder, item);
                if (source.Count <= count) return;
                navigation.Add(Button("Previous", () => { localPage--; update(); }, false, localPage > 0));
                navigation.Add(Text((localPage + 1) + " / " + Mathf.CeilToInt((float)source.Count / count), "chip"));
                navigation.Add(Button("Next", () => { localPage++; update(); }, false, (localPage + 1) * count < source.Count));
            };
            update();
        }
        public void Menu()
        {
            EndAudio(); Display("menu", "");
            var opening = new OpeningMenu(motion && !openedMenu) { Sound = Cue };
            openedMenu = true;
            var actions = opening.Actions;
            actions.Add(Button("NEW TOUR", () =>
            {
                draftVehicle = "van"; setupStep = 0; characterConfirmed = false; draftPartner = -1; draftCandidates = null;
                countryConfirmed = false; Setup();
            }, true));
            actions.Add(Button("CONTINUE", RenderTour, false, Run != null && Run.phase != "won" && Run.phase != "lost"));
            actions.Add(Button("PRACTICE", Practice));
            actions.Add(Button("HOW TO PLAY", Handbook));
            actions.Add(Button("SETTINGS", Settings));
            actions.Add(Button("QUIT", Quit));
            screen.Add(opening);
            opening.Begin();
        }
        public void BeginTour()
        {
            if (!Garage.Unlocked(draftVehicle)) draftVehicle = "van";
            if (draftMode == "normal" && (!characterConfirmed || !ValidPartner()))
            { setupStep = characterConfirmed ? 2 : 1; Setup(); return; }
            if (!countryConfirmed) { setupStep = draftMode == "normal" ? 3 : 1; Setup(); return; }
            Run = Rules.BookTour(draftName, draftCountry, draftVehicle, draftMode, draftGenre, draftContract,
                draftMode == "normal" ? DraftPlayer() : null, draftMode == "normal" ? draftCandidates[draftPartner] : null);
            RenderTour();
        }
        public void RenderTour()
        {
            if (Run == null) { Menu(); return; }
            if (Run.recap != null && (Run.phase == "result" || Run.phase == "lost" || Run.phase == "encore"))
            { AfterShow(); return; }
            if (Run.phase == "route") { RoutePicker(); return; }
            if (Run.phase == "map") { Map(); return; }
            if (Run.phase == "won" || Run.phase == "lost" || Run.phase == "encore") { Report(); return; }
            var n = Rules.Current(Run);
            if (Run.phase == "stop" && n.type == "shop") { Shop(n); return; }
            if (Run.phase == "homecoming" || (n.type == "event" && (Run.phase == "stop" || Run.phase == "result")))
            { RoadEvent(n); return; }
            if (Run.phase != "result") { Soundcheck(); return; }
            Display("stop", n.city + ", " + n.abbr, Run.name + " · " + n.region); var panel = Panel();
            if (Run.phase == "result")
            {
                panel.Add(Text(Run.resultTitle, "section-title")); panel.Add(Text(Run.resultBody));
                panel.Add(Button("Back to map", () => { Run.phase = "map"; Save(); RenderTour(); }, true)); return;
            }

        }
        private void Map()
        { TourMapScreen(); }
        private void Travel(int id)
        {
            if (transition || (activeMap != null && activeMap.IsUnrolling) || !Rules.CanTravel(Run, id)) return;
            StartCoroutine(Drive(id));
        }
        private IEnumerator Drive(int id)
        {
            transition = true; var dest = Run.nodes[id]; var trip = Rules.TravelCost(Run, dest);
            Display("travel", "");
            // Shops already play their own entrance cue, even with travel animation disabled.
            if (dest.type != "shop") Cue("scratch", .12f);
            var highway = new Highway(Run.vehicle, Rules.Current(Run), dest, trip, Run.mods);
            screen.Add(highway);
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < (motion ? 1.5f : .1f))
            {
                if (motion) highway.Frame((Time.unscaledTime - start) / 1.5f);
                yield return null;
            }
            Rules.Arrive(Run, id); transition = false; Save(); RenderTour();
        }
        private void ContractPopup()
        {
            ShowPopup("Headliner contract", p =>
            {
                int fuel = Rules.AtDesk(Run) ? Rules.TravelCost(Run, Run.nodes[Rules.Current(Run).links[0]]).cost : 0;
                foreach (var g in Rules.Goals(Run, fuel)) p.Add(Text((g.Met ? "✓ " : "○ ") + g.name + "  " + g.value + "/" + g.target));
                var t = Rules.Terms(Run); p.Add(Text($"Finale: {t.crowd}% crowd · {t.accuracy}% notes · $"+t.reward+" bonus."));
            });
        }
        private void BookingDesk()
        {
            ShowPopup("Final booking desk", p =>
            {
                p.Add(Text("Warm-up shows can earn the remaining cash and fans. Failed sets still carry their usual penalties."));
                if (Run.crew.Any(m => m.role == "Drums" && m.injuredShows > 0))
                    p.Add(Text("Play warm-up shows to get an injured drummer back on stage.", "chip"));
                p.Add(Button("Play a warm-up show", () => { ClosePopup(); Run.phase = "warmup"; Save(); RenderTour(); }, true));
                var choices = new List<EventOption>(); var t = Rules.Terms(Run);
                if (t.drummer && Run.crew.All(m => m.role != "Drums"))
                {
                    if (Run.crew.Count < 6) choices.Add(new EventOption("hire--1", "Hire a drummer · $65", Run.cash > 65));
                    else p.Add(Button("Inspect band & choose drummer replacement", DrummerReplacement));
                }
                if (t.strings && !Run.cargo.Contains("strings"))
                {
                    if (Run.cargo.Count < Rules.Cargo(Run)) choices.Add(new EventOption("strings--1", "Buy fresh strings · $36", Run.cash > 36));
                    else for (int i = 0; i < Run.cargo.Count; i++) choices.Add(new EventOption("strings-" + i, "Swap " + Data.Product(Run.cargo[i]).name + " for strings · $36", Run.cash > 36));
                }
                Paged(p, choices, 2, (host, c) => host.Add(Button(c.label, () =>
                {
                    bool hire = c.id.StartsWith("hire"); int index = int.Parse(c.id.Substring(hire ? 5 : 8));
                    bool changed = hire ? Rules.Hire(Run, index) : Rules.SupplyStrings(Run, index);
                    if (changed) { Save(); RenderTour(); BookingDesk(); }
                }, false, c.enabled)));
            });
        }
        private VisualElement BackstagePage(string screenId, string title)
        {
            Display(screenId, "");
            var page = Element("shop-page green-room");
            page.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(SetupArt + "wall"));
            screen.Add(page);
            page.Add(StopHeader());
            var spread = Element("shop-body");
            page.Add(spread);
            var flyer = Element("pass-stub");
            Paper(flyer);
            spread.Add(flyer);
            flyer.Add(Text("LAST EXIT   /   TOUR CREW", "stub-code"));
            flyer.Add(Text(title, "stub-title"));
            if (screenId == "inventory")
            {
                var ride = new VehicleView(Run.vehicle, Run.mods);
                ride.AddToClassList("stub-ride"); flyer.Add(ride);
                flyer.Add(Text(Data.Vehicle(Run.vehicle).name.ToUpperInvariant(), "stub-city"));
                flyer.Add(Text($"{Rules.Mpg(Run)} MPG   /   {Rules.Speed(Run)} MPH   /   {Run.capacity} seats", "stub-data"));
                flyer.Add(Button("Back to stop", RenderTour, true));
            }
            else
            {
                flyer.Add(Art("setup-mic", "stub-ride"));
                flyer.Add(Text(Rules.Current(Run).city.ToUpperInvariant(), "stub-city"));
                flyer.Add(Text(Run.name, "stub-data"));
            }
            var panel = Element("road-case"); spread.Add(panel);
            return panel;
        }

        private void Soundcheck()
        {
            var panel = BackstagePage("soundcheck", Run.phase == "warmup" ? "WARM-UP" : "SOUNDCHECK");
            var title = Text(Rules.Selected(Run).title, "case-title"); panel.Add(title);
            var tracks = Run.tracks.Select(id => Data.Track(id)).ToList();
            var dropdown = new DropdownField("Setlist", tracks.Select(t => t.title + "  /  " + Data.Genre(t.genre).name).ToList(),
                tracks.FindIndex(t => t.id == Rules.Selected(Run).id)) { name = "show-setlist" };
            var venue = Text(VenueDescription()); panel.Add(dropdown); panel.Add(venue);
            bool ready = Run.Performers.Any();
            string Level() => ready ? $"Difficulty {RhythmSession.Level(Run, Rules.Selected(Run)) + 1}/5   /   {Rules.Chemistry(Run).name}" : "No playable lineup";
            var level = Text(Level(), "card-title"); panel.Add(level);
            dropdown.RegisterValueChangedCallback(e =>
            {
                StopPreview(); Run.showTrack = tracks[dropdown.index].id; Save();
                title.text = Rules.Selected(Run).title; venue.text = VenueDescription(); level.text = Level();
            });
            var lineup = Element("row set-passes"); panel.Add(lineup);
            var playing = RhythmSession.Lineup(Run);
            foreach (var member in playing.Concat(Run.crew.Where(m => !m.Ready)))
            {
                var pass = Element("set-pass"); lineup.Add(pass);
                pass.Add(Portrait(member));
                pass.Add(Text(member.Ready ? RhythmSession.Key(playing, Array.IndexOf(playing, member)) : "OUT", "pass-key"));
                pass.Add(Text(member.role, "chip"));
                pass.tooltip = member.name + " · " + member.Status;
            }
            var resting = Run.crew.Where(m => !m.Ready).Select(m => m.name + " · " + m.Status);
            if (resting.Any()) panel.Add(Text(string.Join("    /    ", resting), "chip"));
            var t = Rules.Terms(Run); bool final = Run.phase != "warmup" && Rules.Current(Run).type == "final";
            panel.Add(Text($"Target  /  {(final ? t.crowd : 35)}% crowd and {(final ? t.accuracy : 30)}% notes. Gold hits earn extra crowd."));
            var actions = Actions(panel);
            actions.Add(Button("Preview", () => Preview(Rules.Selected(Run))));
            actions.Add(Button("Controls & lineup", () => ShowPopup("Stage controls", p =>
            {
                for (int i = 0; i < playing.Length; i++) p.Add(Text(RhythmSession.Key(playing, i) + " · " + playing[i].name + " · " + playing[i].role));
                p.Add(Text("Later stops, clashing band styles and songs the venue dislikes make the beat chart harder."));
            }), false, ready));
            actions.Add(Button("Start set", () => StartShow(false), true, ready));
            if (!ready)
            {
                actions.Add(Button("Repair gear", () => Inventory("instruments")));
                actions.Add(Button("Cancel show", () => {
                    Run.resultBody = "The show was canceled. No musician could take the stage.";
                    Run.phase = "lost"; Save(); RenderTour();
                }));
            }
            if (Run.phase == "warmup") actions.Add(Button("Back to booking desk", () => { Run.phase = "map"; Save(); RenderTour(); }));
        }
        private string VenueDescription() => "Likes " + string.Join(" / ", Rules.Current(Run).likes.Select(g => Data.Genre(g).name)) +
            " · avoids " + string.Join(" / ", Rules.Current(Run).dislikes.Select(g => Data.Genre(g).name)) + "\n" + Rules.Venue(Run, Rules.Selected(Run)).Description;
        private void Inventory(string tab)
        {
            if (transition) return;
            inventoryTab = tab; var panel = BackstagePage("inventory", "ALL ACCESS"); var tabs = Actions(panel);
            foreach (string id in new[] { "band", "gear", "instruments", "garage", "merch", "cards", "setlist" }) tabs.Add(Button(id.ToUpperInvariant(), () => Inventory(id), id == tab));
            if (tab == "garage") GaragePanel(panel);
            if (tab == "instruments") Instruments(panel);
            if (tab == "merch") MerchInventory(panel);
            if (tab == "band")
            {
                panel.Add(Text(Run.crew.Count + "/" + Run.capacity + " seats · " + Rules.Chemistry(Run).name));
                panel.Add(Text("Select a member for stats, styles and gear. Switch instruments in the Instruments tab.", "muted"));
                Roster(panel, false);
            }
            if (tab == "gear")
            {
                panel.Add(Text($"ROAD SUPPLIES   /   {Run.cargo.Count} of {Rules.Cargo(Run)} cargo slots", "case-title"));
                if (Run.cargo.Count == 0) panel.Add(Text("The trunk is empty. Pick up supplies at gas stations, shops and Detours."));
                Paged(panel, Run.cargo.Distinct().ToList(), 2, (p, id) =>
                {
                    var product = Data.Product(id);
                    var stock = Element("supply-row"); p.Add(stock);
                    stock.Add(Text(product.name.ToUpperInvariant() + "   ×" + Run.cargo.Count(v => v == id), "card-title"));
                    stock.Add(Text(product.detail));
                    if (id == "coffee" || id == "snacks") stock.Add(Button("Use", () => { if (Rules.Use(Run, id)) { Save(); Inventory(tab); } }));
                });
            }
            if (tab == "cards") foreach (string id in Run.cards) { panel.Add(Text(CardName(id), "card-title")); panel.Add(Text(CardDescription(id))); }
            if (tab == "setlist") Paged(panel, Run.tracks, 3, (p, id) => p.Add(Text(Data.Track(id).title + " · " + Data.Genre(Data.Track(id).genre).name)));

        }
        private void Report()
        {
            Display("report", Run.phase == "encore" ? "Headliner contract complete" : Run.phase == "won" ? "Tour complete" : "End of the road", Run.name);
            var panel = Panel(); panel.Add(Text(Run.resultBody ?? ""));
            panel.Add(Text($"{Run.shows} shows · {Run.miles} miles · {Run.fans} fans · $"+Math.Max(0, Run.cash)+" left"));
            if (Run.phase == "encore")
            {
                panel.Add(Button("Go international · Forever mode", () => ShowPopup("Book the next country", p =>
                {
                    p.Add(Text("Take your band, vehicle, cash, gear and songs abroad. Choose a longer itinerary of 13–15 stops."));
                    foreach (var contract in Data.contracts) p.Add(Button(contract.name, () => { ClosePopup(); Mutate(() => Rules.International(Run, contract.id)); }));
                }), true));
                panel.Add(Button("End tour", () => { Run.phase = "won"; Save(); Report(); }));
            }
            panel.Add(Button("Main menu", Menu));
        }

        private static string CardName(string id) => id == "ballad" ? "Power Ballad" : id == "shield" ? "Crowd Shield" : "Call & Response";
        private static string CardDescription(string id) => id == "ballad" ? "+22 crowd once per show." :
            id == "shield" ? "Widen the timing window for eight seconds." : "Double crowd gains on the next five hits.";

        private void Practice()
        {
            var available = Run != null && Run.phase != "lost" && Run.phase != "won"
                ? Run.tracks.Select(id => Data.Track(id)).ToList() : Data.tracks.ToList();
            TrackData selected = available[0];
            ShowPopup("Rehearsal room", p =>
            {
                p.Add(Text("Practice has no effect on your tour, money, members or checkpoint."));
                var choice = new DropdownField("Song", available.Select(t => t.title).ToList(), 0);
                choice.RegisterValueChangedCallback(e => { StopPreview(); selected = available.First(t => t.title == e.newValue); });
                p.Add(choice); var actions = Actions(p);
                actions.Add(Button("Preview", () => Preview(selected)));
                actions.Add(Button("Start practice", () => { ClosePopup(); StartShow(true, selected); }, true));
            });
        }
        private void Preview(TrackData track)
        {
            StopPreview(); preview = Resources.Load<AudioClip>(track.resource);
            if (preview == null) { footer.text = "SONG FILE UNAVAILABLE"; return; }
            audioSource.clip = preview; Mix(); audioSource.Play();
        }
        private void StopPreview()
        {
            if (preview == null) return;
            audioSource.Stop(); audioSource.clip = null; preview = null; Mix();
        }
        public void StartShow(bool practice, TrackData selected = null)
        {
            if (Session != null || transition) return;
            if (!practice && (Run == null || !(Run.phase == "warmup" || (Run.phase == "stop" &&
                (Rules.Current(Run).type == "show" || Rules.Current(Run).type == "final"))))) return;
            Tour band = Run;
            if (!practice && !Run.Performers.Any()) return;
            if (band == null || !band.Performers.Any() || band.phase == "lost" || band.phase == "won")
                band = Rules.NewTour("Rehearsal band", "US", "van", "starter", "punk", "club");
            var track = selected ?? Rules.Selected(band);
            var clip = Resources.Load<AudioClip>(track.resource);
            if (clip == null) { ShowPopup("Song unavailable", p => p.Add(Text("The audio file for " + track.title + " could not be loaded."))); return; }
            Display("show", track.title, (practice ? "Rehearsal" : band.name) + " · " + Data.Genre(track.genre).name);
            Session = new RhythmSession(Rules, band, track, practice);
            lanes.Clear(); outerZones.Clear(); goldZones.Clear(); crowdGroups.Clear(); noteElements.Clear(); cardButtons.Clear(); held.Clear();
            paused = false;
            var stats = Element("row show-stats"); screen.Add(stats);
            meter = new ProgressBar { title = "Crowd", lowValue = 0, highValue = 100, value = Session.Crowd };
            meter.AddToClassList("crowd-meter"); stats.Add(meter);
            crowdLabel = Text("", "chip"); comboLabel = Text("0 COMBO", "chip"); clockLabel = Text("0:00", "chip");
            stats.Add(crowdLabel); stats.Add(comboLabel); stats.Add(clockLabel); stats.Add(Button("Pause", PauseMenu));
            stage = Element("stage");
            stage.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/show-crowd"));
            screen.Add(stage);
            var silhouettes = Element("crowd-foreground"); silhouettes.pickingMode = PickingMode.Ignore; stage.Add(silhouettes);
            for (int i = 0; i < 6; i++)
            {
                var group = Art("show-crowd-front", "crowd-group"); group.uv = new Rect(i / 6f, 0, 1 / 6f, 1);
                group.scaleMode = ScaleMode.StretchToFill; silhouettes.Add(group); crowdGroups.Add(group);
            }
            var laneRow = Element("lane-row"); stage.Add(laneRow);
            for (int i = 0; i < Session.Band.Length; i++)
            {
                int index = i;
                var column = Element("lane-column"); laneRow.Add(column);
                var identity = Element("lane-identity");
                identity.Add(Portrait(Session.Band[i])); identity.Add(Text(Session.Band[i].name, "lane-name"));
                identity.Add(Text(Session.Band[i].role, "muted")); column.Add(identity);
                var lane = Element("lane"); lanes.Add(lane); column.Add(lane);
                var green = Element("timing-window"); var gold = Element("perfect-window");
                green.pickingMode = gold.pickingMode = PickingMode.Ignore;
                lane.Add(green); lane.Add(gold); outerZones.Add(green); goldZones.Add(gold);
                var center = Element("hit-line"); center.style.top = Length.Percent(RhythmSession.HitPosition * 100); lane.Add(center);
                lane.RegisterCallback<PointerDownEvent>(e => { HitLane(index); e.StopPropagation(); });
                var key = Button(Session.KeyLabel(i), () => HitLane(index)); key.AddToClassList("lane-key"); column.Add(key);
            }
            var below = Element("row show-controls"); screen.Add(below);
            judgment = Text("Gold = perfect · green = hit", "judgment"); below.Add(judgment);
            for (int i = 0; i < Session.Cards.Length; i++)
            {
                string id = Session.Cards[i];
                var card = Button((i + 1) + " · " + CardName(id), () => PlayCard(id)); card.tooltip = CardDescription(id);
                cardButtons[id] = card; below.Add(card);
            }
            footer.text = Session.Effect.ToUpperInvariant() + " · ONE LANE PER MEMBER · SPACE IS DRUMS · ESC TO PAUSE";
            effects.Stop(); Mix(); audioSource.clip = clip; audioSource.Play(); startedAt = Time.unscaledTime;
            root.Focus();
        }
        public double SongTime => Session == null || audioSource.clip == null ? 0 :
            (double)audioSource.timeSamples / audioSource.clip.frequency;
        private void Update()
        {
            if (preview != null && !audioSource.isPlaying) StopPreview();
            if (shift != null) { if (popup == null) UpdateMerch(Time.unscaledDeltaTime); return; }
            if (Session == null || paused) return;
            double now = SongTime;
            foreach (int lane in Session.Missed(now)) { judgment.text = "Miss"; lanes[lane].RemoveFromClassList("hit"); }
            for (int i = 0; i < lanes.Count; i++)
            {
                float height = lanes[i].resolvedStyle.height;
                if (float.IsNaN(height) || height <= 0) continue;
                float target = height * RhythmSession.HitPosition;
                float window = (float)(Session.Window(i, now) / RhythmSession.TravelTime) * target;
                float perfect = (float)(Session.Perfect(i, now) / RhythmSession.TravelTime) * target;
                outerZones[i].style.top = target - window; outerZones[i].style.height = window * 2;
                goldZones[i].style.top = target - perfect; goldZones[i].style.height = perfect * 2;
            }
            foreach (var note in Session.Notes)
            {
                if (note.done)
                {
                    if (noteElements.TryGetValue(note, out var old)) { old.RemoveFromHierarchy(); noteElements.Remove(note); }
                    continue;
                }
                double remaining = note.time - now;
                if (remaining > RhythmSession.TravelTime) continue;
                if (!noteElements.TryGetValue(note, out var visual))
                {
                    visual = Element("note"); visual.pickingMode = PickingMode.Ignore;
                    lanes[note.lane].Add(visual); noteElements[note] = visual;
                }
                float height = lanes[note.lane].resolvedStyle.height;
                visual.style.top = (float)(RhythmSession.HitPosition * height * (1 - remaining / RhythmSession.TravelTime)) - 5;
            }
            meter.value = Session.Crowd; crowdLabel.text = Mathf.RoundToInt(Session.Crowd) + "% CROWD";
            comboLabel.text = Session.Combo + " COMBO";
            clockLabel.text = "0:" + Math.Min(59, (int)now).ToString("00") + " / 0:" + ((int)Session.Track.duration).ToString("00");
            for (int i = 0; i < crowdGroups.Count; i++)
            {
                float wave = motion ? Mathf.Sin((float)now * Session.Track.bpm / 60 * Mathf.PI * 2 + i * 1.7f) * (2 + Session.Crowd * .05f) : 0;
                crowdGroups[i].style.translate = new Translate(0, wave);
            }
            if (!audioSource.isPlaying && Time.unscaledTime - startedAt > .5f) FinishShow();
        }
        private void HitLane(int lane)
        {
            if (Session == null || paused) return;
            var hit = Session.Hit(lane, SongTime); judgment.text = hit.text;
            judgment.EnableInClassList("perfect", hit.perfect);
            var surface = lanes[lane]; surface.EnableInClassList("hit", hit.hit);
            surface.schedule.Execute(() => surface.RemoveFromClassList("hit")).StartingIn(120);
            root.Focus();
        }
        private void PlayCard(string id)
        {
            if (Session == null || paused || !Session.PlayCard(id, SongTime)) return;
            cardButtons[id].SetEnabled(false); judgment.text = CardName(id); root.Focus();
        }
        private void KeyDown(KeyDownEvent e)
        {
            if (shift != null && e.keyCode == KeyCode.Escape)
            {
                if (popup == null) MerchHelp(); else ClosePopup();
                e.StopImmediatePropagation(); return;
            }
            if (Session == null) return;
            if (!held.Add(e.keyCode)) { e.StopImmediatePropagation(); return; }
            if (e.keyCode == KeyCode.Escape) { if (popup != null) ClosePopup(); else PauseMenu(); }
            else if (!paused)
            {
                var letters = new[] { KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.F, KeyCode.G, KeyCode.H };
                for (int i = 0; i < Session.Band.Length; i++)
                    if (e.keyCode == (Session.KeyLabel(i) == "SPACE" ? KeyCode.Space : letters[i])) HitLane(i);
                int card = e.keyCode == KeyCode.Alpha1 ? 0 : e.keyCode == KeyCode.Alpha2 ? 1 : e.keyCode == KeyCode.Alpha3 ? 2 : -1;
                if (card >= 0 && card < Session.Cards.Length) PlayCard(Session.Cards[card]);
            }
            e.StopImmediatePropagation();
        }
        private void FinishShow()
        {
            var result = Session;
            result.Missed(result.Track.duration + 1).ToList();
            EndAudio();
            if (result.Practice)
            {
                Menu(); ShowPopup("Rehearsal complete", p => p.Add(Text(result.Hits + "/" + result.Notes.Count + " notes · " + Mathf.RoundToInt(result.Crowd) + "% crowd. Tour unchanged.")));
            }
            else { Rules.Settle(Run, result.Crowd, result.Hits, result.Notes.Count, result.Track.id); Save(); RenderTour(); }
        }
        private void PauseAudio()
        { if (paused) return; paused = true; audioSource.Pause(); held.Clear(); }
        private void ResumeAudio()
        { if (!paused || Session == null) return; paused = false; audioSource.UnPause(); held.Clear(); root.Focus(); }
        private void EndAudio()
        {
            audioSource.Stop(); audioSource.clip = null; preview = null; Session = null; paused = false; held.Clear(); if (radio != null) Mix();
        }
        private void PauseMenu()
        {
            if (Session == null) return;
            ShowPopup("Set paused", p =>
            {
                p.Add(Text("The song and timing clock are paused together. Checkpoints stay at the last tour stop."));
                p.Add(Button("Resume set", ClosePopup, true)); p.Add(Button("Settings", Settings));
                p.Add(Button(Session.Practice ? "Leave rehearsal" : "Return to checkpoint", () =>
                { EndAudio(); ClosePopup(); Run = Checkpoint.Load(Data); if (Run == null) Menu(); else RenderTour(); }));
            });
        }
        private void Settings()
        {
            ShowPopup("Settings", p =>
            {
                var modes = new[] { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };
                var window = new DropdownField("Window mode", new List<string> { "Windowed", "Borderless", "Fullscreen" },
                    Array.IndexOf(modes, DisplaySettings.SavedMode)) { name = "window-mode" };
                window.RegisterValueChangedCallback(e => DisplaySettings.SetMode(modes[window.index])); p.Add(window);
#if UNITY_EDITOR
                p.Add(Text("Window modes take effect in the standalone game.", "muted"));
#endif
                var volume = new Slider("Volume", 0, 1) { value = audioSource.volume };
                volume.RegisterValueChangedCallback(e => { audioSource.volume = e.newValue; Mix(); PlayerPrefs.SetFloat("LastExit.Volume", e.newValue); }); p.Add(volume);
                var mute = new Toggle("Mute") { value = audioSource.mute };
                mute.RegisterValueChangedCallback(e => { audioSource.mute = e.newValue; Mix(); PlayerPrefs.SetInt("LastExit.Mute", e.newValue ? 1 : 0); }); p.Add(mute);
                var detail = new DropdownField("Placemat drawings", new List<string> { "Light", "Medium", "Packed" }, RouteMap.SavedDetail) { name = "map-detail" };
                detail.RegisterValueChangedCallback(_ =>
                {
                    PlayerPrefs.SetInt(RouteMap.DetailKey, detail.index);
                    screen.Q<RouteMap>()?.SetDetail(detail.index);
                });
                p.Add(detail);
                var movement = new Toggle("Animate intro, crowd, travel & map") { value = motion };
                movement.RegisterValueChangedCallback(e => { motion = e.newValue; PlayerPrefs.SetInt("LastExit.Motion", motion ? 1 : 0); }); p.Add(movement);
                p.Add(Button("Exit game", () => ShowPopup("Exit Last Exit?", box =>
                {
                    box.Add(Text("Your last checkpoint will be kept. Unfinished sets and merch shifts restart from that checkpoint."));
                    box.Add(Button("Quit to desktop", Quit, true));
                    box.Add(Button("Cancel", Settings));
                })));
                p.Add(Text("A / S / D / F / G / H · Space for the last drummer. Cards: 1 / 2 / 3. Escape: pause."));
            });
        }
        private void Handbook()
        {
            ShowPopup("How to tour", p => Paged(p, new[]
            {
                "Choose a country and book your contract. Pick a route on the placemat and follow connected stops. Drives cost fuel and stamina. Running out of cash ends the tour.",
                "Shows earn cash and fans. Every musician gets one lane. Space belongs to drums. Hit notes on the gold line; green also counts. Use cards once per set.",
                "Members bring one song. Learn more from Detours and music stores. Match the venue’s preferred genres for better door pay and fans.",
                "Get merch at The Press or Detours. Work the table after a show or on a merch Detour. Open boxes, drag items to the bag, then drag the bag to the fan.",
                "Styles stack their perks and drawbacks. A shared style gives In Sync. An equal split between two primary genres gives Genre Bender.",
                "Complete your booking goals before the final stop. The booking desk offers warm-up shows and missing essentials. Beat the finale to retire or tour internationally forever.",
                "The game checkpoints at tour stops, before and after Detours. A show or drive restarts from its last stop if you leave. Unity checkpoints are separate from the browser game."
            }, 1, (host, text) => host.Add(Text(text))));
        }
        private void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        private void OnApplicationFocus(bool focused)
        { if (!focused && Session != null && !paused) PauseMenu(); }
        private void OnDisable() { if (audioSource != null) EndAudio(); PlayerPrefs.Save(); }
        private void OnDestroy() { if (runtimePanel != null) Destroy(runtimePanel); }
    }
}

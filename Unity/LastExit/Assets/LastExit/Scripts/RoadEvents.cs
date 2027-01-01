using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        // Each column corresponds to a different print of the nine scenes in the art sheets.
        private static readonly string[] StoryKeys = { "flat", "hitch", "merch", "seat", "lost", "session", "scene", "demo", "home" };
        private static readonly string[,] Stories = {
            { "A strip of rubber whips past the mirror. The van shudders to a stop on the shoulder.",
              "The jack sinks into the gravel. By the time the wheel comes off, the last daylight is gone.",
              "A bang echoes off the bridge. You limp to the far end on a shredded tire." },
            { "A thumb goes up on the shoulder. The kid with the guitar case knows the words to your single.",
              "The last bus left an hour ago. Someone at the stop is tapping out your opening beat on a flight case.",
              "Under the overpass, a stranded musician offers to split the driving and learn the set on the way." },
            { "The record shop is spilling out onto the sidewalk. The owner saves you a spot just inside the gig.",
              "The headliner missed load-in. Their fans are still browsing, and the merch crew has a spare table.",
              "A street vendor hears your soundcheck and waves you into the hall. There’s room for one more seller." },
            { "Between two rows of wrecks sits a bench with the right bolt pattern. The yard has a few spare prints, too.",
              "A mechanic owes the promoter a favor. There’s a seat in the workshop and a box of merch by the door.",
              "A crane lifts the roof off a wreck. The bench underneath is intact, along with somebody’s unsold merch." },
            { "The shortcut on the placemat ends in a barricade. The sun is already behind the hills.",
              "The freeway signs disappear in the dark. The next exit drops you at a toll plaza.",
              "A chain across the access road catches the headlights. The only open lane takes cash." },
            { "The last act gets an encore in a room of twelve people. You catch up with them by the stage door.",
              "Someone next door has learned your whole set through the practice room wall. You knock.",
              "The rehearsal runs past midnight. One player sticks around to help you load out." },
            { "The promoter spots your van from the door. A stack of spare prints sits under the guest list.",
              "Someone in the crowd shouts your band’s name. The booker offers a slot or a box of merch.",
              "As the line winds around the block, a volunteer waves you over. There’s space on the bill and merch to spare." },
            { "A crate of tapes turns up under the merch table. Tucked beneath it are some unsold prints.",
              "A songwriter slides a box of home-burned demos and leftover merch across the counter.",
              "The cassette deck eats a tape. The songwriter laughs and hands over the charts and a box of extras." },
            { "A porch light flicks on. Someone has been waiting for the van to pull in.",
              "A familiar face waits under the motel sign. Tonight, home is just across the street.",
              "The hometown train is pulling in. One of the bags is already on the platform." }
        };

        private void RoadEvent(Stop stop)
        {
            bool home = Run.phase == "homecoming", result = Run.phase == "result";
            bool recruit = !home && !result && (stop.encounter == "hitch" || stop.encounter == "session");
            int tile = Array.IndexOf(StoryKeys, home ? "home" : stop.encounter);
            if (tile < 0) tile = 4;
            int print = Mathf.Clamp(stop.story, 0, 2);
            Display("event", "");
            var page = Element("shop-page road-page");
            page.EnableInClassList("road-recruit", recruit);
            page.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>(SetupArt + "wall"));
            screen.Add(page);
            var picture = Art("road-stories-" + print, "road-picture");
            picture.scaleMode = ScaleMode.ScaleToFit;
            picture.uv = new Rect((tile % 3 + .035f) / 3f, (2 - tile / 3 + .045f) / 3f, .93f / 3f, .91f / 3f);
            page.Add(picture);
            page.Add(StopHeader());
            var work = Element("road-work");
            page.Add(work);
            var note = Element("road-note");
            if (!recruit) Paper(note);
            work.Add(note);
            note.Add(Text("DETOUR    /    " + (stop.city + ", " + stop.abbr).ToUpperInvariant() + "    /    STOP " + stop.depth, "road-town"));
            var e = home || result ? null : Rules.Event(Run);
            string title = result ? Run.resultTitle : home ? "Back home" : e.title;
            note.Add(Text(title.ToUpperInvariant(), "road-title"));
            if (!result) note.Add(Text(Stories[tile, print], "road-copy"));
            if (recruit) { Recruitment(note); return; }

            var choices = Element("road-choices");
            if (result)
            {
                note.Add(Text(Run.resultBody, "road-detail"));
                choices.Add(Button("Back to map", () => { Run.phase = "map"; Save(); RenderTour(); }, true));
            }
            else if (home)
            {
                var member = Run.crew.First(v => v.home == Run.pos);
                note.Add(Text(member.name + " wants to stay in their hometown.", "road-detail"));
                choices.Add(Button("Offer $40", () => Mutate(() => Rules.Homecoming(Run, true)), true, Run.cash >= 40));
                choices.Add(Button("Say goodbye", () => Mutate(() => Rules.Homecoming(Run, false))));
            }
            else
            {
                note.Add(Text(stop.damage + e.body, "road-detail"));
                Paged(choices, e.choices, 4, (panel, option) =>
                {
                    var button = Button(option.label, () =>
                    {
                        if (option.id == "sell") OpenMerch();
                        else Mutate(() => Rules.Choose(Run, option.id));
                    }, option == e.choices[0], option.enabled);
                    button.name = "event-" + option.id;
                    panel.Add(button);
                });
            }
            note.Add(choices);
        }
    }
}

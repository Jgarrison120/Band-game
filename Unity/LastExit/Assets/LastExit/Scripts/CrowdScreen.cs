using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private readonly List<VisualElement> crowdGroups = new List<VisualElement>();
        private readonly Image[] cardFaces = new Image[CrowdSession.HandSize];
        private VisualElement audiences, hand, specials, lights;
        private Label section, score, energy, showFeedback, threat, chain;
        private Button advance, redraw;
        private float lastPlay;
        private int performer;

        private void ShowInstructions()
        {
            ShowPopup("Win the Crowd", p =>
            {
                p.Add(Text("1   Choose The Pit, Locals or Press. Aim with Q, W or E, or click their ticket. The orange requests show how much hype they want this round."));
                p.Add(Text("2   Click a card or press 1–5. The number in the corner is its energy cost. The hype shown includes +5 for matching a group's sound, criticals and multipliers."));
                p.Add(Text("3   Spend up to 3 energy. Play Noise, Groove and Heart in one round for +6 to all (+10 in the Chorus). Use R to redraw before playing. Specials are free once a set."));
                p.Add(Text("4   Meet every request to win a round. End with Space. Even a full group counts new hype. Reach both goals at the end of round five."));
                p.Add(Text("A winning set earns extra rewards for every group at 70% or more. Later stops, clashing styles and unpopular songs raise the demands."));
                p.Add(Button("Got it", ClosePopup, true));
            });
        }

        private void BuildStage()
        {
            var show = Session;
            var page = Element("live-set");
            page.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/setup-wall"));
            screen.Add(page);
            var header = Element("row live-header"); page.Add(header);
            var title = Element("live-title"); header.Add(title);
            title.Add(Text(show.Practice ? "REHEARSAL   /   WIN THE CROWD" : "WIN THE CROWD", "live-logo"));
            title.Add(Text(show.Track.title + "   /   " + Data.Genre(show.Track.genre).name, "live-track"));
            section = Text("", "round-name"); header.Add(section);
            score = Text("", "live-score"); header.Add(score);
            header.Add(Button("How to play", ShowInstructions));
            header.Add(Button("Pause", PauseMenu));

            var stage = Element("stage live-stage"); page.Add(stage);
            stage.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LastExit/Art/show-crowd"));
            lights = Element("live-lights"); stage.Add(lights);
            var row = Element("crowd-foreground"); stage.Add(row);
            crowdGroups.Clear();
            for (int i = 0; i < 6; i++)
            {
                var group = Art("show-crowd-front", "crowd-group");
                group.uv = new Rect(i / 6f, 0, 1 / 6f, 1);
                group.scaleMode = ScaleMode.StretchToFill;
                row.Add(group); crowdGroups.Add(group);
            }
            threat = Text("", "round-risk"); stage.Add(threat);
            audiences = Element("row live-audiences"); stage.Add(audiences);
            for (int i = 0; i < show.Groups.Length; i++)
            {
                var group = show.Groups[i]; int index = i;
                var ticket = Button("", () => Aim(index));
                ticket.AddToClassList("live-ticket"); ticket.name = "group-" + i; audiences.Add(ticket);
                var fan = Customer(group.face); fan.RemoveFromClassList("customer");
                fan.AddToClassList("live-fan"); ticket.Add(fan);
                var info = Element("live-info"); ticket.Add(info);
                info.Add(Text("QWE"[i] + "    " + group.name.ToUpperInvariant(), "group-name"));
                info.Add(Text("", "group-hype"));
                var bar = Element("live-meter"); info.Add(bar); bar.Add(Element("live-fill"));
                info.Add(Text("", "group-order"));
                info.Add(Text("70%   /   " + group.reward, "group-prize"));
            }

            var desk = Element("row live-desk"); page.Add(desk);
            energy = Text("", "live-energy"); desk.Add(energy);
            showFeedback = Text("", "live-feedback"); desk.Add(showFeedback);
            redraw = Button("", RedrawHand); redraw.name = "redraw"; desk.Add(redraw);
            advance = Button("", AdvanceShow, true); advance.name = "end-round"; desk.Add(advance);
            hand = Element("row live-hand"); page.Add(hand);
            for (int i = 0; i < CrowdSession.HandSize; i++)
            {
                int index = i;
                var card = Button("", () => PlayMove(index));
                hand.Add(card); card.name = "play-" + i;
                Paper(card); card.AddToClassList("move-card");
                var illustration = Element("move-art"); card.Add(illustration);
                illustration.Add(Text("", "move-cost"));
                illustration.Add(Text("", "move-sound"));
                illustration.Add(Text("", "move-owner"));
                card.Add(Text("", "move-title"));
                card.Add(Text("", "move-gain"));
                card.Add(Text("", "move-trick"));
            }
            var bottom = Element("row live-bottom"); page.Add(bottom);
            chain = Text("", "live-chain"); bottom.Add(chain);
            specials = Element("row live-specials"); bottom.Add(specials);
            foreach (string id in show.Specials)
            {
                var special = Button(CardName(id) + "\n" + CardDescription(id), () =>
                {
                    if (!paused && Session.Use(id)) RefreshStage();
                });
                special.name = "special-" + id;
                specials.Add(special);
            }
            lastPlay = -10;
            RefreshStage(true);
        }

        private void Aim(int index)
        {
            if (!paused && Session.Select(index)) RefreshStage();
        }
        private void PlayMove(int index)
        {
            if (paused || !Session.Play(index)) return;
            performer = index;
            lastPlay = Time.unscaledTime;
            RefreshStage();
        }
        private void RedrawHand()
        {
            if (!paused && Session.Redraw()) RefreshStage(true);
        }
        private void AdvanceShow()
        {
            if (paused || !Session.EndRound()) return;
            if (Session.Finished) FinishShow();
            else RefreshStage(true);
        }

        private static string MoveDetail(CrowdSession.Trick trick) => trick switch
        {
            CrowdSession.Trick.Double => "Next card ×2",
            CrowdSession.Trick.Spread => "+4 to every group",
            CrowdSession.Trick.Refund => "Refund 1 energy",
            CrowdSession.Trick.Rally => "+10 to lowest group",
            CrowdSession.Trick.Comeback => "+10 below 50% included",
            CrowdSession.Trick.Encore => "+4 to all · next ×2",
            _ => "Direct hit"
        };

        private void RefreshStage(bool deal = false)
        {
            var show = Session;
            section.text = $"{show.Round:00} / 05   {show.Section.ToUpperInvariant()}";
            score.text = $"CROWD    {show.Crowd}% / {show.CrowdGoal}%\nWINS   {show.Met + (show.Ready ? 1 : 0)}/5   ·   Need {show.RequestGoal}";
            threat.text = (show.Twist.Length > 0 ? show.Twist.ToUpperInvariant() + "    /    " : "") +
                (show.Ready ? "ROUND WON" : $"Meet all requests   ·   Miss costs {show.Penalty} hype") +
                (show.Decay > 0 ? $"    /    All groups lose {show.Decay} at round end" : "");
            for (int i = 0; i < show.Groups.Length; i++)
            {
                var ticket = audiences[i]; var group = show.Groups[i];
                ticket.EnableInClassList("targeted", i == show.Target);
                ticket.EnableInClassList("asking", !group.Satisfied);
                ticket.Q<Label>(className: "group-hype").text = group.hype + "%   /   " + CrowdSession.Sounds[i];
                ticket.Q(className: "live-fill").style.width = Length.Percent(group.hype);
                ticket.Q<Label>(className: "group-order").text = group.request == 0 ? "No request" :
                    group.Satisfied ? "Request met!" : $"Request   +{group.request - group.gained} more";
                ticket.EnableInClassList("won-over", group.Won);
            }
            energy.text = show.Energy + " ENERGY";
            showFeedback.text = show.Status;
            redraw.text = $"Redraw ({show.Redraws})";
            redraw.SetEnabled(show.Redraws > 0 && show.Variety == 0);
            advance.text = show.Round == 5 ? "Finish set" : "End round";
            advance.EnableInClassList("won-round", show.Ready);
            for (int i = 0; i < show.Hand.Length; i++)
            {
                var move = show.Hand[i];
                var card = (Button)hand[i];
                if (deal)
                {
                    var art = card.Q(className: "move-art");
                    if (cardFaces[i]?.parent == art) cardFaces[i].RemoveFromHierarchy();
                    var face = cardFaces[i] = Portrait(move.player);
                    face.scaleMode = ScaleMode.ScaleToFit;
                    art.Insert(0, face);
                    Color color = move.sound == 0 ? new Color32(254, 103, 49, 255) :
                        move.sound == 1 ? new Color32(66, 200, 193, 255) : new Color32(247, 170, 187, 255);
                    art.style.backgroundColor = color;
                    card.Q<Label>(className: "move-cost").text = move.cost.ToString();
                    card.Q<Label>(className: "move-sound").text = CrowdSession.Sounds[move.sound].ToUpperInvariant();
                    card.Q<Label>(className: "move-owner").text = move.player.name + "  /  " + move.player.role;
                    card.Q<Label>(className: "move-title").text = (i + 1) + "  " + move.title;
                    card.Q<Label>(className: "move-trick").text = MoveDetail(move.trick);
                    card.tooltip = $"{move.player.name} • {move.player.role} • {move.cost} energy";
                }
                card.Q<Label>(className: "move-gain").text = move.spent ? "PLAYED" :
                    (move.critical ? "CRIT  " : "") + "+" + show.Gain(move) + " hype";
                card.EnableInClassList("move-match", move.sound == show.Target);
                card.EnableInClassList("played", move.spent);
                card.SetEnabled(!move.spent && show.Energy >= move.cost);
            }
            chain.text = "TARGET   " + show.Groups[show.Target].name.ToUpperInvariant() +
                (show.Doubled ? "   /   NEXT ×2" : "") + "\n" +
                (show.Variety == 3 ? $"Three sounds!  +{show.TrioBonus} to all" :
                    $"{show.MissingSounds}  →  +{show.TrioBonus} to all");
            for (int i = 0; i < show.Specials.Length; i++)
            {
                string id = show.Specials[i];
                specials[i].SetEnabled(!show.Used.Contains(id) && !(id == "chant" && show.Doubled));
            }
            root.Focus();
        }

        private void AnimateStage()
        {
            float beat = (float)SongTime * Session.Track.bpm / 60 * Mathf.PI * 2;
            float flash = motion ? Mathf.Clamp01(1 - (Time.unscaledTime - lastPlay) * 2.6f) : 0;
            lights.style.opacity = .1f + flash * .6f;
            for (int i = 0; i < crowdGroups.Count; i++)
            {
                float wave = motion ? Mathf.Sin(beat + i * 1.7f) * (3 + Session.Groups[i / 2].hype * .06f + flash * 8) : 0;
                crowdGroups[i].style.translate = new Translate(0, wave);
            }
            for (int i = 0; i < hand.childCount; i++)
            {
                float lift = motion ? Mathf.Sin(beat + i) * 1.4f + (performer == i ? flash * 10 : 0) : 0;
                cardFaces[i].style.translate = new Translate(0, -lift);
            }
        }
    }
}

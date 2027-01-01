using System.Linq;
using UnityEngine.UIElements;

namespace LastExit
{
    public sealed partial class LastExitGame
    {
        private void GaragePanel(VisualElement panel)
        {
            panel.Add(Text("CUSTOM SHOP", "case-title"));
            var hint = Text("", "muted");
            panel.Add(hint);
            var display = Element("garage-preview");
            panel.Add(display);
            void Preview(string id = null)
            {
                hint.text = id == null ? "Hover to preview. Parts stay fitted for the tour. Stickers stack." :
                    "Preview   /   " + Garage.Parts.First(p => p.id == id).label;
                display.Clear();
                var ride = new VehicleView(Run.vehicle, id == null ? Run.mods : Run.mods.Append(id).ToList());
                ride.StretchToParentSize();
                display.Add(ride);
            }
            Preview();
            var list = Element("work-list garage-list"); panel.Add(list);
            foreach (var part in Garage.Parts)
            {
                bool fitted = Run.mods.Contains(part.id);
                var button = Button(part.label + (fitted ? "   /   FITTED" : "   /   $" + part.price), () =>
                {
                    if (Garage.Install(Run, part.id)) { Save(); Inventory("garage"); }
                }, false, !fitted && Run.cash > part.price);
                button.name = "install-" + part.id;
                if (!fitted)
                {
                    button.RegisterCallback<PointerEnterEvent>(_ => Preview(part.id));
                    button.RegisterCallback<PointerLeaveEvent>(_ => Preview());
                }
                list.Add(button);
            }
        }

        private void Instruments(VisualElement panel)
        {
            panel.Add(Text("INSTRUMENT TECH", "case-title"));
            panel.Add(Text("Tune raises critical odds. Look boosts opening hype. Condition at 25 or less costs 3 hype per card.", "muted"));
            void Refresh() { Save(); Inventory("instruments"); }
            var all = Run.crew.Select(m => m.equipped).Concat(Run.spares).ToList();
            Paged(panel, all, 2, (host, item) =>
            {
                var owner = Run.crew.FirstOrDefault(m => m.equipped == item);
                var row = Element("item-card"); host.Add(row);
                row.Add(Text((owner == null ? "SPARE" : owner.name) + "   /   " + item.Name + (item.condition == 0 ? "   ·   BROKEN" : ""), "card-title"));
                row.Add(Text(item.Stats));
                var actions = Actions(row);
                bool kit = Run.cargo.Contains("repair");
                actions.Add(Button(kit ? "Use repair kit" : "Repair · $25", () =>
                {
                    if (Rules.Service(Run, item, false)) Refresh();
                }, false, item.condition < 100 && (kit || Run.cash > 25)));
                actions.Add(Button("Tune · $8", () => { if (Rules.Service(Run, item, true)) Refresh(); },
                    false, item.tune < 100 && Run.cash > 8));
                if (owner != null)
                {
                    var options = Run.spares.Where(i => i.condition > 0 && owner.learned.Contains(i.role)).ToList();
                    actions.Add(Button("Equip spare", () => ShowPopup("Equip " + owner.name, box =>
                    {
                        Paged(box, options, 4, (slot, spare) =>
                        {
                            slot.Add(Button(spare.Name + "   /   " + spare.Stats, () =>
                            {
                                if (Rules.Equip(Run, owner, spare)) { ClosePopup(); Refresh(); }
                            }));
                        });
                    }), true, options.Count > 0));
                }
                else actions.Add(Button("Sell · $10", () => { if (Run.spares.Remove(item)) { Run.cash += 10; Refresh(); } }));
            });
            var shop = Actions(panel);
            shop.Add(Button("Buy spare · $55", () => ShowPopup("Choose a spare", box =>
            {
                foreach (string role in TourRules.Roles)
                    box.Add(Button(Musician.Instrument(role) + "   /   " + role, () =>
                    {
                        if (Rules.BuySpare(Run, role)) { ClosePopup(); Refresh(); }
                    }));
            }), true, Run.cash > 55 && Run.spares.Count < 6));
            shop.Add(Button("Repair kit · $18", () =>
            {
                if (Run.cash <= 18 || Run.cargo.Count >= Rules.Cargo(Run)) return;
                Run.cash -= 18; Run.cargo.Add("repair"); Refresh();
            }, false, Run.cash > 18 && Run.cargo.Count < Rules.Cargo(Run)));
            shop.Add(Text($"{Run.spares.Count}/6 spares  ·  {Run.cargo.Count(id => id == "repair")} kits", "chip"));
        }
    }
}

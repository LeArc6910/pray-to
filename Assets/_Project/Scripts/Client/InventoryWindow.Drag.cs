using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // Dragging things between the bag's slots, the worn slots, the quick slots, the discard strip and a chest
    // (Docs/UiRework.md 가방 칸과 끌어 놓기). A press that moves less than DragStart points is still a press (it picks the
    // thing and shows its card); past that the thing follows the pointer, the places that take it light up and the
    // rest go dark, and letting go there sends the same command the card's button would. On a touch screen a finger
    // moved up or down at once scrolls the list as before: it drags only after resting HoldSeconds, or moved sideways.
    //
    // In the shop window (Docs/UiRework.md 상점 끌어 놓기) a row of her goods let go on the bag's pane is bought, one, as
    // [사기] buys it, and a thing of the bag let go on her list is sold, one, as [팔기] sells it; the price goes by the
    // pointer while it is dragged, and a refusal says why in the words of the host's own rule (World.WhyNotBuy,
    // World.WhyNotSell).
    //
    // The places are written down as they are drawn, in points on the whole screen (Ui.ToPoints), each with the list
    // it shows in (Clip), so a press, move or release is matched against what the last repaint showed.
    sealed partial class InventoryWindow
    {
        // Goods: a row of the shop's list (a ShopEntry), and the list as a place to sell to; Wares: a thing of the bag
        // beside the shop, and the bag's pane as a place to buy into.
        internal enum DragKind { Bag, Worn, Spare, Quick, Discard, Chest, Stash, Goods, Wares }

        internal struct DragSpot
        {
            public DragKind Kind;
            // The bag slot, the worn ItemSlot or the quick slot.
            public int Index;
            // What is there (an Item, a rune, a consumable or a material), or null.
            public object Thing;
            public Rect Rect;
            public Rect Clip;
            public bool Source;
            public bool Target;

            public bool Contains(Vector2 point) => Rect.Contains(point) && (Clip.width <= 0 || Clip.Contains(point));
            public bool Shown => Clip.width <= 0 || Clip.Overlaps(Rect);
        }

        const float DragStart = 6;
        const float HoldSeconds = 0.25f;
        const int HoldFrames = 3;
        const float JumpLimit = 48;
        // How far over the finger the dragged thing is drawn, so the finger does not hide it.
        const float FingerLift = 36;

        List<DragSpot> _spots = new List<DragSpot>();
        bool _drawingSpots;
        Rect _spotClip;

        bool _dragArmed;
        DragSpot _dragFrom;
        Vector2 _dragDown;
        Vector2 _dragAt;
        float _dragDownTime, _dragStill;
        // Frames drawn with the press resting since it went down: a hold is a few frames, not one slow frame (below).
        int _dragStillFrames, _dragStillFrame, _dragDownFrame;

        // The thing being dragged and where from; null while nothing is.
        internal object Dragging { get; private set; }
        internal DragKind DraggedFrom => _dragFrom.Kind;
        internal string DraggingName => Dragging switch
        {
            Item item => ItemText.Name(item),
            RuneDefinition rune => rune.Name,
            ConsumableDefinition consumable => consumable.Name,
            MaterialDefinition material => material.Name,
            ShopEntry entry => entry.Name,
            _ => null,
        };

        string _dragNote;
        float _dragNoteUntil;

        // Why the last drop was refused ("반지 칸에 맞지 않는다"), for a few seconds over the bag.
        // How the last drag began, for the web check (moved points, rested seconds, fingers, touch): a swipe that drags
        // shows which rule let it.
        internal string DragWhy { get; private set; } = "";

        internal string DragNote => Time.unscaledTime < _dragNoteUntil ? _dragNote : null;

        static Vector2 PointerPoints => Ui.ToPoints(new Rect(Event.current.mousePosition, Vector2.zero)).position;

        // Before the window's lists: takes the press, move and release of a drag, and at a repaint starts writing down
        // the places afresh.
        void DragBegin()
        {
            var e = Event.current;
            _drawingSpots = true;
            _spotClip = Rect.zero;
            if (e.type == EventType.Repaint)
            {
                _spots.Clear();
                // The press is seen resting while the pointer stays put between frames (see the hold below).
                // On a touch screen the finger is read as it is this frame (Controls), not from the last mouse event IMGUI
                // was given, which a slow frame leaves behind where the swipe began.
                var now = Controls.UsingTouch && Controls.FingerCount > 0 ? Controls.FingerAt(0) : PointerPoints;
                if (_dragArmed && (now - _dragDown).magnitude <= DragStart)
                {
                    _dragStill = Time.unscaledTime;
                    // Frames, not repaints (the window can repaint more than once a frame).
                    if (_dragStillFrame != Time.frameCount) _dragStillFrames++;
                    _dragStillFrame = Time.frameCount;
                }
                // A release the window did not see (it closed, or the pointer left the game) ends the drag.
                if ((Dragging != null || _dragArmed) && !Ui.Held) DragCancel();
                return;
            }
            switch (e.type)
            {
                case EventType.MouseDown:
                    DragCancel();
                    if (e.button != 0) break;
                    var point = PointerPoints;
                    if (SpotAt(point, source: true) is DragSpot from)
                    {
                        _dragArmed = true;
                        _dragFrom = from;
                        _dragDown = _dragAt = point;
                        _dragDownTime = _dragStill = Time.unscaledTime;
                        _dragStillFrames = 0;
                        _dragDownFrame = _dragStillFrame = Time.frameCount;
                    }
                    break;
                case EventType.MouseDrag:
                    if (Dragging != null)
                    {
                        _dragAt = PointerPoints;
                        e.Use();
                        break;
                    }
                    if (!_dragArmed) break;
                    var at = PointerPoints;
                    var moved = at - _dragDown;
                    // A jump at once is the pointer catching up with a tap elsewhere (a phone's touch, as Ui.TouchScroll
                    // has it): the press starts from there.
                    if (moved.magnitude > JumpLimit)
                    {
                        if (SpotAt(at, source: true) is DragSpot again)
                        {
                            _dragFrom = again;
                            _dragDown = _dragAt = at;
                            _dragDownTime = _dragStill = Time.unscaledTime;
                            _dragStillFrames = 0;
                            _dragDownFrame = _dragStillFrame = Time.frameCount;
                        }
                        else _dragArmed = false;
                        break;
                    }
                    if (moved.magnitude <= DragStart)
                    {
                        _dragStill = Time.unscaledTime;
                        break;
                    }
                    // Held: the pointer was last seen still a hold after the press, not merely a slow frame later (a slow
                    // phone or the headless web check can take longer than the hold between two frames of a quick swipe).
                    // 2026-12-04: one slow frame (0.37 s in the headless web check) with the finger seen still let a
                    // quick flick drag, so the rest must also be seen over a few frames.
                    bool rested = _dragStill - _dragDownTime >= HoldSeconds && _dragStillFrames >= HoldFrames;
                    bool sideways = Mathf.Abs(moved.x) > Mathf.Abs(moved.y);
                    if (Controls.UsingTouch && !rested && !sideways)
                    {
                        // Up or down at once: the list scrolls (Ui.TouchScroll), as before.
                        _dragArmed = false;
                        break;
                    }
                    _dragArmed = false;
                    DragWhy = $"moved {moved.x:0},{moved.y:0} rested {_dragStill - _dragDownTime:0.00} over {_dragStillFrames} frames ({Time.frameCount - _dragDownFrame} since down), fingers {Controls.FingerCount} touch {Controls.UsingTouch}";
                    Dragging = _dragFrom.Thing;
                    _dragAt = at;
                    // The square pressed is let go, so it does not count the release as a press.
                    GUIUtility.hotControl = 0;
                    Sounds.Play(Sound.Click);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (Dragging != null)
                    {
                        _dragAt = PointerPoints;
                        Drop(SpotAt(_dragAt, source: false));
                        DragCancel();
                        e.Use();
                    }
                    _dragArmed = false;
                    break;
            }
        }

        // After the window's lists: the places lit or darkened and the thing at the pointer, over everything else.
        void DragEnd()
        {
            _drawingSpots = false;
            if (Dragging == null || Event.current.type != EventType.Repaint) return;
            var target = SpotAt(_dragAt, source: false);
            var previous = GUI.color;
            foreach (var spot in _spots)
            {
                if (!spot.Target || !spot.Shown) continue;
                bool here = target is DragSpot t && t.Kind == spot.Kind && t.Index == spot.Index && t.Rect == spot.Rect;
                var (ok, _) = Accepts(_dragFrom, spot);
                var rect = Local(VisiblePart(spot));
                if (ok)
                {
                    GUI.color = new Color(1f, 0.9f, 0.45f, (here ? 0.35f : 0.14f) * previous.a);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 0.9f, 0.45f, (here ? 1f : 0.7f) * previous.a);
                    Frame(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), here ? 3 : 2);
                }
                else if (spot.Kind != DragKind.Bag || !ReferenceEquals(spot.Thing, Dragging))
                {
                    GUI.color = new Color(0, 0, 0, 0.5f * previous.a);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                }
            }
            GUI.color = previous;
            // The thing itself at the pointer, over the finger on a touch screen.
            var icon = IconOf(Dragging);
            if (icon != null)
            {
                float size = Controls.UsingTouch ? 48 : 40;
                var center = Ui.FromPoints(_dragAt) - new Vector2(0, Controls.UsingTouch ? FingerLift : 0);
                GUI.color = new Color(1, 1, 1, 0.9f * previous.a);
                Sprites.DrawInGui(new Rect(center.x - size / 2, center.y - size / 2, size, size), icon);
                GUI.color = previous;
                DrawDragPrice(new Rect(center.x - size / 2, center.y - size / 2, size, size));
            }
        }

        void DragCancel()
        {
            _dragArmed = false;
            Dragging = null;
            DragPriceText = "";
        }

        // The list the places drawn next are in (its rect in the current group), so a place scrolled out of it is not
        // matched; Rect.zero for none.
        void SpotClip(Rect list) => _spotClip = list.width > 0 ? Ui.ToPoints(list) : Rect.zero;

        void Spot(DragKind kind, int index, object thing, Rect area, bool source = true, bool target = true)
        {
            if (!_drawingSpots || Event.current.type != EventType.Repaint) return;
            _spots.Add(new DragSpot
            {
                Kind = kind, Index = index, Thing = thing, Rect = Ui.ToPoints(area), Clip = _spotClip,
                Source = source && thing != null, Target = target,
            });
        }

        DragSpot? SpotAt(Vector2 point, bool source)
        {
            // The last written first: what is drawn over the rest (the discard strip over the chips).
            // Between repaints these are what the last one drew; at a repaint, DragEnd asks once all are written.
            var spots = _spots;
            for (int i = spots.Count - 1; i >= 0; i--)
            {
                var spot = spots[i];
                if ((source ? spot.Source : spot.Target) && spot.Contains(point)) return spot;
            }
            return null;
        }

        static Rect VisiblePart(DragSpot spot)
        {
            if (spot.Clip.width <= 0) return spot.Rect;
            return Rect.MinMaxRect(Mathf.Max(spot.Rect.xMin, spot.Clip.xMin), Mathf.Max(spot.Rect.yMin, spot.Clip.yMin),
                Mathf.Min(spot.Rect.xMax, spot.Clip.xMax), Mathf.Min(spot.Rect.yMax, spot.Clip.yMax));
        }

        static Rect Local(Rect points) => new Rect(Ui.FromPoints(points.position), points.size);

        static Sprite IconOf(object thing) => thing switch
        {
            Item item => Sprites.Icon(item.Base),
            RuneDefinition rune => Sprites.Icon(rune),
            ConsumableDefinition consumable => Sprites.Icon(consumable),
            MaterialDefinition material => Sprites.Icon(material),
            ShopEntry entry => entry.Material != null ? Sprites.Icon(entry.Material) : Sprites.Icon(entry.Consumable),
            _ => null,
        };

        void Drop(DragSpot? target)
        {
            if (target is not DragSpot to) return;
            var (ok, why) = Accepts(_dragFrom, to);
            if (!ok)
            {
                if (why != null)
                {
                    _dragNote = why;
                    _dragNoteUntil = Time.unscaledTime + 3;
                    Sounds.Play(Sound.Warning);
                }
                return;
            }
            DoDrop(_dragFrom, to);
        }

        // Whether what is dragged from from can be let go on to, and why not (null for no word: back where it was).
        internal (bool Ok, string Why) Accepts(DragSpot from, DragSpot to)
        {
            var thing = from.Thing;
            var item = thing as Item;
            switch (to.Kind)
            {
                case DragKind.Bag:
                    if (from.Kind == DragKind.Bag) return (from.Index != to.Index, null);
                    if (from.Kind == DragKind.Worn || from.Kind == DragKind.Spare)
                    {
                        if (to.Thing == null) return _client.Bag.IsFull ? (false, "가방이 가득 찼다") : (true, null);
                        if (to.Thing is Item other && Fits(other, from.Kind == DragKind.Spare ? (ItemSlot?)null : (ItemSlot)from.Index, out string why))
                            return why == null ? (true, null) : (false, why);
                        return (false, "빈 칸이나 같은 자리의 장비에 놓는다");
                    }
                    return (false, null);
                case DragKind.Worn:
                    if (from.Kind == DragKind.Spare) return ((ItemSlot)to.Index == ItemSlot.Weapon, (ItemSlot)to.Index == ItemSlot.Weapon ? null : "보조 무기는 무기 칸으로만 바꾼다");
                    if (from.Kind == DragKind.Worn) return (false, null);
                    if (from.Kind != DragKind.Bag) return (false, null);
                    if (item == null) return (false, "장비만 낄 수 있다");
                    {
                        bool fits = Fits(item, (ItemSlot)to.Index, out string why);
                        return (fits && why == null, fits ? why : $"{ItemText.SlotName((ItemSlot)to.Index)} 칸에 맞지 않는다");
                    }
                case DragKind.Spare:
                    if (from.Kind == DragKind.Worn) return ((ItemSlot)from.Index == ItemSlot.Weapon, (ItemSlot)from.Index == ItemSlot.Weapon ? null : "보조 칸에는 무기만 낀다");
                    if (from.Kind != DragKind.Bag) return (false, null);
                    if (item == null || item.Base.Slot != ItemSlot.Weapon) return (false, "보조 칸에는 무기만 낀다");
                    {
                        Fits(item, null, out string why);
                        return (why == null, why);
                    }
                case DragKind.Quick:
                    if (from.Kind != DragKind.Bag || _hotbar == null) return (false, null);
                    return CanQuick(thing) ? (true, null) : (false, "퀵슬롯에 넣을 수 없다");
                case DragKind.Discard:
                    if (from.Kind != DragKind.Bag) return (false, "착용한 것은 벗은 뒤에 버린다");
                    return item != null ? (true, null) : (false, "장비만 버릴 수 있다");
                case DragKind.Chest:
                    return (from.Kind == DragKind.Stash, null);
                case DragKind.Stash:
                    return (from.Kind == DragKind.Chest, null);
                case DragKind.Goods:
                    if (from.Kind != DragKind.Wares) return (false, null);
                    {
                        string why = WhyNotSell(thing);
                        return (why == null, why);
                    }
                case DragKind.Wares:
                    if (from.Kind != DragKind.Goods) return (false, null);
                    {
                        string why = WhyNotBuy(thing as ShopEntry);
                        return (why == null, why);
                    }
            }
            return (false, null);
        }

        // Whether the item goes in the worn slot (null: the spare), and, if it does, why it cannot yet (its level, or a
        // shield with no knight).
        bool Fits(Item item, ItemSlot? slot, out string why)
        {
            why = null;
            if (item.Base.Slot != (slot ?? ItemSlot.Weapon)) return false;
            if (slot == ItemSlot.Shield && !Knight) why = "방패는 기사만 낄 수 있다";
            else if (item.Base.RequiredLevel > _client.Level) why = $"Lv{item.Base.RequiredLevel}부터 낄 수 있다";
            return true;
        }

        // What a quick slot holds: gear, consumables, and the materials that build, are planted or are tools (as the
        // card's quick slots, BagCard.Quick).
        bool CanQuick(object thing) => thing switch
        {
            Item => true,
            ConsumableDefinition => true,
            MaterialDefinition material => material.Places != null || _client.CropFrom(material) != null || IsTool(material),
            _ => false,
        };

        void DoDrop(DragSpot from, DragSpot to)
        {
            var item = from.Thing as Item;
            switch (to.Kind)
            {
                case DragKind.Bag when from.Kind == DragKind.Bag:
                    Send(_client.MoveSlotCommand(from.Index, to.Index), Sound.Click);
                    break;
                case DragKind.Bag when to.Thing is Item other:
                    Send(from.Kind == DragKind.Spare ? _client.EquipSpareCommand(other.Id) : _client.EquipCommand(other.Id), Sound.Click);
                    break;
                case DragKind.Bag:
                    Send(from.Kind == DragKind.Spare ? _client.UnequipSpareCommand(to.Index) : _client.UnequipCommand((ItemSlot)from.Index, to.Index), Sound.Click);
                    break;
                case DragKind.Worn when from.Kind == DragKind.Spare:
                case DragKind.Spare when from.Kind == DragKind.Worn:
                    Send(_client.SwapWeaponsCommand(), Sound.Click);
                    break;
                case DragKind.Worn:
                    Send(_client.EquipCommand(item.Id), Sound.Click);
                    break;
                case DragKind.Spare:
                    Send(_client.EquipSpareCommand(item.Id), Sound.Click);
                    break;
                case DragKind.Quick:
                    // Already in that slot: leave it (Hotbar.Put on its own slot takes it out, the card's toggle).
                    int already = from.Thing switch
                    {
                        Item held => _hotbar.SlotOf(held),
                        ConsumableDefinition held => _hotbar.SlotOf(held),
                        MaterialDefinition held => _hotbar.SlotOf(held),
                        _ => -1,
                    };
                    if (already == to.Index) break;
                    switch (from.Thing)
                    {
                        case Item gear: _hotbar.Put(gear, to.Index); break;
                        case ConsumableDefinition consumable: _hotbar.Put(consumable, to.Index); break;
                        case MaterialDefinition material: _hotbar.Put(material, to.Index); break;
                    }
                    Sounds.Play(Sound.Click);
                    break;
                case DragKind.Discard:
                    Send(_client.DiscardCommand(item.Id), Sound.Click);
                    if (_picked == item.Id) _picked = 0;
                    break;
                case DragKind.Chest:
                    Send(item != null ? _client.StoreItemCommand(item.Id) : _client.StoreStackCommand(StackOf(from.Thing), from.Thing), Sound.Click);
                    break;
                case DragKind.Stash:
                    Send(item != null ? _client.TakeItemCommand(item.Id) : _client.TakeStackCommand(StackOf(from.Thing), from.Thing), Sound.Click);
                    break;
                // One a drag, as the cards' first buttons: [팔기] (or [팔기 N] for gear) and [사기].
                case DragKind.Goods:
                    if (item != null)
                    {
                        Send(_client.SellItemCommand(item), Sound.Pickup);
                        if (_picked == item.Id) _picked = 0;
                    }
                    else Send(_client.SellCommand(from.Thing, 1), Sound.Buy);
                    break;
                case DragKind.Wares:
                    Send(_client.BuyCommand((ShopEntry)from.Thing, 1), Sound.Buy);
                    break;
            }
        }

        // ---- The shop (Docs/UiRework.md 상점 끌어 놓기) ----

        // The stall keeper whose shop is drawn (DrawShop), or null.
        NpcDefinition _shopNpc;

        int ShopDay => Calendar.Day(_client.Clock);

        int CoinsInBag()
        {
            var coin = _client.Bag.Materials.Keys.FirstOrDefault(m => m.Id == World.Coin);
            return coin == null ? 0 : _client.Bag.CountOf(coin);
        }

        // Why one of the row cannot be bought now, by the host's rule; null when it can.
        string WhyNotBuy(ShopEntry entry)
        {
            if (_shopNpc == null) return "곁에 상인이 없다";
            int hearts = _client.HeartsWith(_shopNpc);
            return World.WhyNotBuy(entry, entry != null && _client.ShopTodayOf(_shopNpc).Contains(entry), hearts, CoinsInBag(), 1, ShopDay);
        }

        // Why the bag's thing cannot be sold to her now, by the host's rule; null when it can.
        string WhyNotSell(object thing)
        {
            if (_shopNpc == null) return "곁에 상인이 없다";
            if (thing is Item item) return World.WhyNotSell(_shopNpc, null, item, _client.Bag.Items.Contains(item) ? 1 : 0, 0);
            var entry = World.SellEntryOf(_client.Npcs, _shopNpc, thing);
            int have = thing switch
            {
                ConsumableDefinition consumable => _client.Bag.CountOf(consumable),
                MaterialDefinition material => _client.Bag.CountOf(material),
                _ => 0,
            };
            return World.WhyNotSell(_shopNpc, entry, thing, have, entry == null ? 0 : _client.SellLeft(entry));
        }

        // What one costs (buying) or brings (selling) as the cards show it, or -1 when she does not trade it.
        int TradePrice(object thing, bool buying)
        {
            if (_shopNpc == null || thing == null) return -1;
            int hearts = _client.HeartsWith(_shopNpc);
            if (buying) return thing is ShopEntry entry ? World.BuyPrice(entry, hearts, ShopDay) : -1;
            if (thing is Item item) return _shopNpc.BuysGear ? World.ItemValue(item, hearts) : -1;
            var row = World.SellEntryOf(_client.Npcs, _shopNpc, thing);
            return row == null ? -1 : World.SellPrice(row, hearts, (thing as MaterialDefinition)?.Quality ?? 0, ShopDay);
        }

        // The price beside the dragged thing ("-20" to pay, "+8" to be paid; "" for none), for the playtests too.
        internal string DragPriceText { get; private set; } = "";

        static GUIStyle _priceStyle;

        // The price at the pointer, by the dragged thing's icon (iconRect, in the window's points): gold while the trade
        // goes, red while it would be refused.
        void DrawDragPrice(Rect iconRect)
        {
            DragPriceText = "";
            bool buying = _dragFrom.Kind == DragKind.Goods;
            if (!buying && _dragFrom.Kind != DragKind.Wares) return;
            int price = TradePrice(Dragging, buying);
            if (price < 0) return;
            DragPriceText = (buying ? "-" : "+") + price.ToString("N0");
            bool ok = (buying ? WhyNotBuy(Dragging as ShopEntry) : WhyNotSell(Dragging)) == null;
            _priceStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            Ui.Text(_priceStyle, 12, bold: true);
            var coin = UiSkin.IconSize(UiIcons.Coin);
            float width = _priceStyle.CalcSize(new GUIContent(DragPriceText)).x;
            float total = coin.x + 3 + width + 8;
            // At the right of the icon, or at its left where the screen ends.
            float screenRight = Ui.FromPoints(new Vector2(Ui.Width, 0)).x;
            float x = iconRect.xMax + 2 + total <= screenRight ? iconRect.xMax + 2 : iconRect.x - 2 - total;
            var box = new Rect(x, iconRect.center.y - 11, total, 22);
            var previous = GUI.color;
            GUI.color = new Color(0.08f, 0.06f, 0.05f, 0.85f * previous.a);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            var tint = ok ? new Color(1f, 0.85f, 0.4f) : new Color(0.95f, 0.45f, 0.4f);
            GUI.color = previous;
            UiSkin.Icon(new Rect(box.x + 4, box.center.y - coin.y / 2, coin.x, coin.y), UiIcons.Coin, ok ? new Color(0.95f, 0.75f, 0.25f) : tint);
            _priceStyle.normal.textColor = tint;
            GUI.Label(new Rect(box.x + 4 + coin.x + 3, box.y, width + 2, box.height), DragPriceText, _priceStyle);
        }

        // For the playtests ("shop drop"): the drag's own rule and command, as letting the row go on the bag (buying) or
        // the bag's thing on her list (selling) would. Gives why it was refused, or null.
        internal string ShopDrop(bool buying, object thing)
        {
            var from = new DragSpot { Kind = buying ? DragKind.Goods : DragKind.Wares, Index = -1, Thing = thing, Source = true };
            var to = new DragSpot { Kind = buying ? DragKind.Wares : DragKind.Goods, Target = true };
            var (ok, why) = Accepts(from, to);
            if (!ok) return why ?? "받지 않는다";
            DoDrop(from, to);
            return null;
        }

        // The shop's row or the bag's thing by id, for ShopDrop.
        internal object ShopThing(bool buying, string id)
        {
            if (_client.NpcNear() is var near && near != null) _shopNpc = near.Value.Npc;
            if (_shopNpc == null) return null;
            if (buying) return _client.ShopTodayOf(_shopNpc).FirstOrDefault(e => (e.Material?.Id ?? e.Consumable.Id) == id)
                ?? _client.Npcs.Shop.FirstOrDefault(e => e.Npc == _shopNpc && (e.Material?.Id ?? e.Consumable?.Id) == id);
            return (object)_client.Bag.Items.FirstOrDefault(i => i.Base.Id == id)
                ?? (object)_client.Bag.Consumables.Keys.FirstOrDefault(c => c.Id == id)
                ?? _client.Bag.Materials.Keys.FirstOrDefault(m => m.Id == id);
        }

        static StackKind StackOf(object thing) => thing switch
        {
            RuneDefinition => StackKind.Rune,
            ConsumableDefinition => StackKind.Consumable,
            _ => StackKind.Material,
        };

        // While something is dragged near the top or bottom of the list, the list scrolls that way.
        void DragAutoScroll(Rect list, ref Vector2 scroll)
        {
            if (Dragging == null || Event.current.type != EventType.Repaint) return;
            var points = Ui.ToPoints(list);
            const float edge = 28, speed = 360;
            float step = speed * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_dragAt.x < points.xMin || _dragAt.x > points.xMax) return;
            if (_dragAt.y < points.yMin + edge && _dragAt.y > points.yMin - edge) scroll.y = Mathf.Max(0, scroll.y - step);
            else if (_dragAt.y > points.yMax - edge && _dragAt.y < points.yMax + edge) scroll.y += step;
        }

        // An empty slot of the bag: a well, named "빈 칸 n" (from 1) for the playtests, that takes what is dragged.
        bool EmptySlot(Rect area, int slot)
        {
            Ui.Probe($"빈 칸 {slot + 1}", area);
            if (Event.current.type == EventType.Repaint) UiSkin.SlotFrame(area, null);
            Spot(DragKind.Bag, slot, null, area);
            return false;
        }

        // While something is dragged, the row of chips gives way to the six quick slots and a red strip to throw it away:
        // drop targets in sight on every screen (the hotbar itself is under the window on a phone).
        // The strip's places in the row of chips: the six quick slots square from the left, the discard strip the rest
        // (none when narrower than 40 points). LayoutTests checks it fits each screen.
        internal static (Rect[] Quick, Rect Bin) DragStripLayout(Rect row)
        {
            float size = Mathf.Min(row.height, 48);
            const float gap = 4;
            var quick = new Rect[Hotbar.Slots];
            for (int i = 0; i < quick.Length; i++) quick[i] = new Rect(row.x + i * (size + gap), row.y, size, row.height);
            var bin = Rect.MinMaxRect(row.x + Hotbar.Slots * (size + gap), row.y, row.xMax, row.yMax);
            return (quick, bin.width >= 40 ? bin : Rect.zero);
        }

        void DrawDragStrip(Rect row)
        {
            Ui.Row("끌기");
            var (quick, bin) = DragStripLayout(row);
            var previous = GUI.color;
            for (int i = 0; i < quick.Length; i++)
            {
                var area = quick[i];
                Ui.Probe($"퀵슬롯 칸 {i + 1}", area);
                if (Event.current.type == EventType.Repaint)
                {
                    UiSkin.SlotFrame(area, null);
                    var icon = _hotbar.IconAt(i);
                    if (icon != null) Sprites.DrawInGui(new Rect(area.x + area.width * 0.15f, area.y + area.height * 0.15f, area.width * 0.7f, area.height * 0.7f), icon);
                    GUI.color = new Color(1, 1, 1, (icon != null ? 0.9f : 0.6f) * previous.a);
                    GUI.Label(icon != null ? new Rect(area.x + 3, area.y + 1, area.width, 16) : area, (i + 1).ToString(),
                        icon != null ? GUI.skin.label : CenterStyle);
                    GUI.color = previous;
                }
                Spot(DragKind.Quick, i, null, area, source: false);
            }
            if (bin.width <= 0) return;
            Ui.Probe("버리기 칸", bin);
            if (Event.current.type == EventType.Repaint)
            {
                GUI.color = new Color(0.55f, 0.12f, 0.1f, 0.85f * previous.a);
                GUI.DrawTexture(bin, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.55f, 0.5f, previous.a);
                Frame(bin, 2);
                GUI.color = previous;
                GUI.Label(bin, Ui.Wrap("여기에 놓으면 버린다", CenterStyle, bin.width), CenterStyle);
            }
            Spot(DragKind.Discard, 0, null, bin, source: false);
        }

        static GUIStyle _centerStyle;
        static GUIStyle CenterStyle => _centerStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Clip };

        // For the playtests (Playtest.cs, "bag drag"): what is dragged, and the places as the last repaint drew them.
        internal IReadOnlyList<DragSpot> DragSpots => _spots;
    }
}

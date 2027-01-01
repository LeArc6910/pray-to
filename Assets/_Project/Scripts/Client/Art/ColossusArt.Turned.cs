using System;

namespace Game.Client
{
    // The royal colossus seen other than square on: its head, its trunk and its shoulders each turned by themselves, the
    // whole of it leaning over its collar, the collar lifted off its shaft or biting the floor on one side, the crown
    // knocked askew. The pieces are the same ones (ColossusArt.Plates.cs); what turns is wrapped round a drum, row by row,
    // so its outline stays where it was and only what is on it goes round.
    static partial class ColossusArt
    {
        // The same pose turned, tipped or stood otherwise (what each is: Pose).
        static Pose Set(Pose p, float look = 0, float yaw = 0, float swing = 0, float tip = 0, float bite = 0, float stand = 0, float drag = 0, float cant = 0, float crownX = 0, float spin = 0, float dark = 0)
        {
            (p.Look, p.Yaw, p.Swing, p.Tip, p.Bite, p.Stand, p.Drag, p.Cant, p.CrownX, p.Spin, p.Dark) = (look, yaw, swing, tip, bite, stand, drag, cant, crownX, spin, dark);
            return p;
        }

        // The other way about: what it does to the right of the screen done to the left.
        static Pose Mirrored(Pose p)
        {
            (p.Look, p.Yaw, p.Swing, p.Tip, p.Bite, p.Drag, p.Cant, p.CrownX, p.Lean, p.Tilt) = (-p.Look, -p.Yaw, -p.Swing, -p.Tip, -p.Bite, -p.Drag, -p.Cant, -p.CrownX, -p.Lean, -p.Tilt);
            Reach Over(Reach r)
            {
                if (r.Own > 0 && !r.Aimed) r.Turn = 180 - r.Turn;
                return r;
            }
            (p.Left, p.Right) = (Over(p.Right), Over(p.Left));
            return p;
        }

        // How far a row of it at a height over its collar leans aside (dots).
        static int Tipped(float tip, int y) => (int)Math.Round(tip * Math.Max(0, Base - y) / 80f);

        // Where on the flat picture (-1 to 1 across it) what shows at a place of the turned one is taken from. The two
        // edges stay where they were and nothing is folded, so an outline is never drawn out into a slab.
        static float Round(float n, float turn) => n - turn * (1 - n * n);

        // The crown turned on its head. Its points stand free: each goes round whole and keeps its own width.
        static PixelImage Crowned(PixelImage flat, float by)
        {
            if (Math.Abs(by) < 0.02f) return flat;
            var image = new PixelImage(flat.Width, flat.Height);
            int left = flat.Width, right = -1;
            for (int y = 0; y < flat.Height; y++)
                for (int x = 0; x < flat.Width; x++)
                    if (flat[x, y].A > 0) (left, right) = (Math.Min(left, x), Math.Max(right, x));
            if (right < 0) return flat;
            float mid = (left + right + 1) / 2f, half = (right - left + 1) / 2f, turn = (float)Math.Sin(by);
            // Where a column of the flat crown has gone to (Round, the other way about).
            int Goes(float from)
            {
                int best = left;
                for (int x = left; x <= right; x++)
                    if (Math.Abs(mid + half * Round((x + 0.5f - mid) / half, turn) - from) < Math.Abs(mid + half * Round((best + 0.5f - mid) / half, turn) - from)) best = x;
                return best;
            }
            for (int y = 0; y < flat.Height; y++)
            {
                int filled = 0;
                for (int x = left; x <= right; x++) filled += flat[x, y].A > 0 ? 1 : 0;
                if (filled > (right - left) * 0.7f)
                {
                    for (int x = left; x <= right; x++)
                        image[x, y] = x == left || x == right || flat[x, y].A == 0 ? flat[x, y] : flat[(int)Math.Floor(mid + half * Round((x + 0.5f - mid) / half, turn)), y];
                    continue;
                }
                for (int x = left; x <= right; x++)
                {
                    if (flat[x, y].A == 0) continue;
                    int end = x;
                    while (end < right && flat[end + 1, y].A > 0) end++;
                    int aside = x == left || end == right ? 0 : Goes((x + end + 1) / 2f) - (x + end) / 2;
                    for (int k = x; k <= end; k++)
                        if (image.Inside(k + aside, y)) image[k + aside, y] = flat[k, y];
                    x = end;
                }
            }
            return image;
        }

        // Where a shoulder plate goes as the shoulders turn: toward the neck both, the near one down and the far one up.
        static (int X, int Y) Swung(float swing, bool right)
        {
            float near = right ? -swing : swing, far = Math.Abs(swing);
            return ((int)Math.Round((right ? -1 : 1) * (near > 0 ? 5 : 3) * far), (int)Math.Round(near * 2.6f));
        }

        // A picture wrapped round an upright drum and turned by so much (radians, plus to the right of the screen). Each
        // stretch of a row that hangs together goes round by itself. rim: so many dots at either side only go along as they
        // are (the chains down its flanks).
        static PixelImage Wrapped(PixelImage flat, float by, int rim = 2)
        {
            if (Math.Abs(by) < 0.02f) return flat;
            var image = new PixelImage(flat.Width, flat.Height);
            float turn = Math.Max(-0.46f, Math.Min(0.46f, (float)Math.Sin(by)));
            for (int y = 0; y < flat.Height; y++)
                for (int x0 = 0; x0 < flat.Width; x0++)
                {
                    if (flat[x0, y].A == 0) continue;
                    int x1 = x0;
                    while (x1 + 1 < flat.Width && flat[x1 + 1, y].A > 0) x1++;
                    float mid = (x0 + x1 + 1) / 2f, half = (x1 - x0 + 1) / 2f - rim;
                    for (int x = x0; x <= x1; x++)
                        image[x, y] = half < 10 || x - x0 < rim || x1 - x < rim ? flat[x, y] : flat[(int)Math.Floor(mid + half * Round((x + 0.5f - mid) / half, turn)), y];
                    x0 = x1;
                }
            return image;
        }

        // The chest in front of its own left shoulder: the plain sheet the plate always covered is cut away to the chain.
        static PixelImage Flanked(PixelImage torso)
        {
            const int To = 7, Down = 36;
            var image = new PixelImage(torso.Width, torso.Height);
            for (int y = 0; y < torso.Height; y++)
                for (int x = 0; x < torso.Width; x++)
                {
                    // Round at its top and foot, so that it bulges before the plate.
                    int from = y >= Down ? 0 : To + (y < 14 ? (14 - y) / 3 : 0);
                    if (x >= from) image[x, y] = x == from && y < Down && torso[x, y].A > 0 ? Rim : torso[x, y];
                }
            return image;
        }

        // The stem of the key, seen behind the neck once the head is turned from before it.
        static void KeyStem(PixelImage image, int cx, int cy)
        {
            for (int y = -4; y <= 4; y++)
                for (int x = -13; x <= 13; x++)
                {
                    if (!image.Inside(cx + x, cy + y)) continue;
                    image[cx + x, cy + y] = Math.Abs(y) == 4 ? Rim : Tone(WornBronze, 0.5f - y * 0.09f + (x % 5 == 0 ? -0.14f : 0)).Scale(0.7f);
                }
        }

        // The crown, askew (degrees, plus over to the right) about the middle of its band.
        static void Askew(PixelImage image, PixelImage crown, int cx, int cy, float degrees, int aside)
        {
            double a = degrees * Math.PI / 180, ux = Math.Cos(a), uy = Math.Sin(a);
            var laid = new PixelImage(image.Width, image.Height);
            for (int y = -26; y <= 26; y++)
                for (int x = -26; x <= 26; x++)
                {
                    int fromX = cx + (int)Math.Round(x * ux + y * uy), fromY = cy + (int)Math.Round(-x * uy + y * ux);
                    if (!crown.Inside(fromX, fromY) || crown[fromX, fromY].A == 0 || !image.Inside(cx + x + aside, cy + y)) continue;
                    laid[cx + x + aside, cy + y] = crown[fromX, fromY];
                }
            // A dark line round it: fallen, it lies on metal of its own colour.
            for (int y = 1; y < image.Height - 1; y++)
                for (int x = 1; x < image.Width - 1; x++)
                    if (laid[x, y].A == 0 && image[x, y].A > 0 && (laid[x - 1, y].A > 0 || laid[x + 1, y].A > 0 || laid[x, y - 1].A > 0 || laid[x, y + 1].A > 0)) image[x, y] = Rim;
            image.Draw(laid, 0, 0);
        }

        // The collar as it stands: lifted off its shaft, pressed down on it, one side of it biting into the floor, or dragged.
        static void Stood(PixelImage image, bool near, Pose p)
        {
            if (Math.Abs(p.Stand) < 0.3f && Math.Abs(p.Bite) < 0.3f && Math.Abs(p.Drag) < 0.3f)
            {
                Collar(image, near, p.Gear);
                return;
            }
            var ring = new PixelImage(Width, Height);
            Collar(ring, near, p.Gear);
            int aside = (int)Math.Round(p.Drag);
            int Down(int x) => (int)Math.Round(p.Bite * (x - Width / 2) / 66f - p.Stand);
            // The steel it turns on, and the dark under the lifted ring.
            if (near)
                for (int x = Width / 2 - 62; x < Width / 2 + 62; x++)
                {
                    float dx = (x + 0.5f - Width / 2) / 62f;
                    int lip = Base + (int)(23 * Math.Sqrt(Math.Max(0, 1 - dx * dx))) + 2, lift = -Down(x);
                    if (lift < 1) continue;
                    for (int y = lip - 6; y <= lip + 1 && y < Height; y++)
                    {
                        float across = (x + 0.5f - Width / 2) / 40f;
                        bool shaft = Math.Abs(across) < 1;
                        float shine = 0.62f - Math.Abs(across + 0.4f) * 0.6f + (x % 7 == 0 ? -0.18f : 0);
                        image[x, y] = shaft && y < lip + 1 ? Tone(WornSteel, shine) : Black;
                    }
                }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ring[x, y].A == 0) continue;
                    int toX = x + aside, toY = y + Down(x);
                    if (image.Inside(toX, toY)) image[toX, toY] = ring[x, y];
                }
        }

        // The hoop the clock is sunk in, seen down its side once the chest is turned.
        static void Hoop(PixelImage image, float cx, float cy, float yaw)
        {
            for (int y = (int)(cy - 16); y <= cy + 16; y++)
                for (int x = (int)(cx - 17); x <= cx + 17; x++)
                {
                    float dx = (x + 0.5f - cx) / 14.2f, dy = (y + 0.5f - cy) / 14.8f, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > 1) continue;
                    image[x, y] = r > 0.95f ? Rim : Tone(WornBrass, 0.5f - 0.24f * dx * Math.Sign(yaw) - 0.28f * dy + (r < 0.88f && r > 0.8f ? -0.2f : 0));
                }
        }

        // The small cog that has come off its tooth and runs free over the crown.
        static void Loose(PixelImage image, int cx, int cy, float spin)
        {
            for (int y = -7; y <= 7; y++)
                for (int x = -7; x <= 7; x++)
                {
                    float r = (float)Math.Sqrt(x * x + y * y), a = (float)(Math.Atan2(y, x) / (Math.PI * 2));
                    bool tooth = Part(a * 8 + spin) < 0.5f;
                    if (r > (tooth ? 6.4f : 4.6f) || r < 1.4f || !image.Inside(cx + x, cy + y)) continue;
                    bool spoke = Part(a * 2 + spin / 4) < 0.28f;
                    if (r > 1.9f && r < 3.1f && !spoke) { image[cx + x, cy + y] = Rim; continue; }
                    image[cx + x, cy + y] = r > (tooth ? 5.6f : 4) ? Rim : Tone(WornBrass, 0.66f - (x + y) * 0.045f);
                }
        }

        // The body on a layer of its own: turned piece by piece, then leant over as a whole.
        static PixelImage Body(Pose p, int x, int y, int phase)
        {
            var image = new PixelImage(Width, Height);
            int padL = (int)Math.Round(p.Pads - p.Tilt), padR = (int)Math.Round(p.Pads + p.Tilt), bow = (int)Math.Round(p.Bow);
            var (leftX, leftY) = Swung(p.Swing, false);
            var (rightX, rightY) = Swung(p.Swing, true);
            bool turned = Math.Abs(p.Yaw) > 0.05f;
            void Pad(bool right)
            {
                if (right) Put(image, Piece("PadR"), x + PadRX + rightX, y + PadRY - padR + rightY);
                else Put(image, Piece("PadL"), x + PadLX + leftX, y + PadLY - padL + leftY);
            }
            // The shoulder that has gone back is behind the chest.
            bool behindL = p.Swing < -0.35f, behindR = p.Swing > 0.35f;
            if (behindL) Pad(false);
            if (behindR) Pad(true);
            var torso = Wrapped(Piece("Torso"), 0.34f * p.Yaw, 10);
            if (behindL) torso = Flanked(torso);
            Put(image, torso, x + TorsoX, y + TorsoY);
            if (turned) Hoop(image, x + DialX + 5.5f * p.Yaw, y + DialY, p.Yaw);
            Dial(image, x + DialX + 7.5f * p.Yaw, y + DialY, p, phase, 1 - 0.24f * Math.Abs(p.Yaw));
            if (!behindL) Pad(false);
            if (!behindR) Pad(true);
            // The head and its crown, looking where it will.
            int aside = (int)Math.Round(3 * p.Look), hx = x + aside;
            var head = new PixelImage(Width, Height);
            Put(head, Piece("Head"), x + HeadX, y + HeadY + bow);
            Eyes(head, x, y + bow, p.Eyes, phase);
            image.Draw(Wrapped(head, 0.62f * p.Look), aside, 0);
            var crown = new PixelImage(Width, Height);
            int brow = y + 16 + bow - (int)Math.Round(p.Hat);
            Crown(crown, x + 78, brow);
            crown = Crowned(crown, 0.5f * p.Look);
            int knocked = aside + (int)Math.Round(p.CrownX);
            if (Math.Abs(p.Cant) < 1.5f) image.Draw(crown, knocked, 0);
            else Askew(image, crown, x + 78, brow + 2, p.Cant, knocked);
            if (phase >= 2 && !turned) Seams(image, x, y, padL, padR, phase);
            if (p.Spin > 0) Loose(image, hx + 79, brow - 15, p.Spin);
            return image;
        }

        // The body set over the collar, every row of it as far aside as it leans.
        static void Lay(PixelImage image, PixelImage body, float tip)
        {
            for (int y = 0; y < Height; y++)
            {
                int aside = Tipped(tip, y);
                for (int x = 0; x < Width; x++)
                    if (body[x, y].A > 0 && image.Inside(x + aside, y)) image[x + aside, y] = body[x, y];
            }
        }

        // Only what was hit of it, all white: the plate on that shoulder (-1: the left of the screen).
        public static PixelImage Struck(Pose p, int frame, int side)
        {
            PixelImage plate = new PixelImage(Width, Height), image = new PixelImage(Width, Height);
            int x = OffX + (int)Math.Round(p.Lean) + Jolt(p, frame), y = OffY - (int)Math.Round(p.Rise);
            var (aside, down) = Swung(p.Swing, side > 0);
            if (side > 0) Put(plate, Piece("PadR"), x + PadRX + aside, y + PadRY - (int)Math.Round(p.Pads + p.Tilt) + down);
            else Put(plate, Piece("PadL"), x + PadLX + aside, y + PadLY - (int)Math.Round(p.Pads - p.Tilt) + down);
            Lay(image, plate, p.Tip);
            return image.Silhouette();
        }

        // The joints of an arm: where it comes out from under its plate a dark gap and then a turned brass hoop, and at its
        // elbow two cheeks of a hinge with the dark between them. lip: how far along the arm the plate covers it.
        static void JointArm(PixelImage image, int hand, double ux, double uy, float reach, float length, float lip, bool hot)
        {
            const int c = ArmSize / 2;
            float elbow = reach * 0.36f;
            for (int y = c - 40; y <= c + 40; y++)
                for (int x = c - 40; x <= c + 40; x++)
                {
                    double dx = x + 0.5 - c, dy = y + 0.5 - c;
                    float along = (float)(dx * ux + dy * uy), side = (float)(-dx * uy + dy * ux), off = Math.Abs(side);
                    float half = Half(hand, Math.Max(0, along / reach), length);
                    float round = (float)(-uy * side * -0.55 - ux * side * 0.83) / Math.Max(1, half);
                    // The hoop is round: it bows a little down the arm in the middle.
                    float bowed = along - lip - 2.2f * (1 - side * side / (half * half));
                    if (lip > 0 && lip < elbow - 5 && off < half + 1.6f && bowed > -2.5f && bowed < 4)
                        image[x, y] = bowed < 0 || bowed > 3 || off > half + 0.6f ? Rim : Tone(WornBrass, 0.52f + 0.34f * round + (bowed < 1 ? 0.12f : bowed > 2 ? -0.14f : 0));
                    float hinge = along - elbow;
                    if (elbow < 9 || Math.Abs(hinge) > 7 || off > half + 2.4f) continue;
                    float cheek = Math.Abs(hinge) - 3.6f, lobe = (float)Math.Sqrt(cheek * cheek + (off - half + 0.4f) * (off - half + 0.4f));
                    if (lobe < 2.9f) image[x, y] = lobe > 2 ? Rim : Tone(hot ? WornBrass : WornBronze, 0.55f + 0.34f * round);
                    else if (Math.Abs(hinge) < 0.9f && off < half + 0.5f) image[x, y] = Rim;
                }
        }
    }
}

using UnityEngine;

namespace VacuumSurvivor
{
    // Mỗi giá trị tương ứng với một nhánh trong Build.
    // Dữ liệu prefab có thể lưu các giá trị này theo số thứ tự.
    public enum SpriteKind { Robot, DustBunny, Breadcrumb, HairClump, Cat, DustMote, Dock, Led, Ring, Broom, Droplet, Vacuum, Sock, Lego, Puddle, Cord, MopTrail, Battery, Magnet, Bomb }

    /// <summary>
    /// Tạo sprite từ các hình cơ bản cho những nơi còn gọi Build.
    /// Sprite PNG gắn trực tiếp trong prefab được Unity nạp riêng.
    /// </summary>
    public static class SpriteFactory
    {
        const int PixelsPerUnit = 64;  // Với mật độ này, một hình 64 pixel chiếm một đơn vị thế giới.

        /// <summary>
        /// Chuyển mức phủ mask của ảnh vuông cạnh px thành mảng màu. body là màu gốc, 40% phía trên sáng hơn,
        /// 12% phía dưới tối hơn và biên dùng màu mực. Kết quả dùng được với SetPixels.
        /// </summary>
        public static Color[] Shade(float[] mask, int px, Color body)
        {
            var outp = new Color[px * px];
            var clear = new Color(0f, 0f, 0f, 0f);
            float topStart = 0.60f * px;
            float botEnd = 0.12f * px;

            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                // Chuyển tọa độ hai chiều sang chỉ số của mảng theo từng hàng.
                // Điểm có độ phủ bằng 0 để trong suốt.
                int i = y * px + x;
                float cov = mask[i];
                if (cov <= 0f) { outp[i] = clear; continue; }

                Color c = body;
                if (y >= topStart) c = Color.Lerp(body, Moonlight, 0.25f);
                else if (y < botEnd) c = new Color(body.r * 0.65f, body.g * 0.65f, body.b * 0.65f);
                if (IsEdge(mask, px, x, y)) c = Ink;

                c.a = body.a * cov;
                outp[i] = c;
            }
            return outp;
        }

        static readonly Color Moonlight = Palette.Moonlight;  // Màu trộn vào phần được chiếu sáng.
        static readonly Color Ink = Palette.Ink;  // Màu viền ở rìa vùng phủ.

        // Kiểm tra mép ảnh và các điểm lân cận để xác định chỗ cần viền.
        static bool IsEdge(float[] mask, int px, int x, int y)
        {
            if (x == 0 || y == 0 || x == px - 1 || y == px - 1) return true;
            return mask[y * px + x - 1] <= 0f || mask[y * px + x + 1] <= 0f
                || mask[(y - 1) * px + x] <= 0f || mask[(y + 1) * px + x] <= 0f;
        }

        /// <summary>
        /// Chọn cách vẽ theo kind. Các hàm con dùng tỉ lệ trên cạnh px để hình giữ bố cục khi đổi độ phân giải.
        /// Chúng tạo vùng phủ, tô màu body rồi mới thêm chi tiết.
        /// </summary>
        public static Sprite Build(SpriteKind kind, Color body, int px)
        {
            switch (kind)
            {
                case SpriteKind.Robot: return Robot(body, px);
                case SpriteKind.DustBunny: return DustBunny(body, px);
                case SpriteKind.Breadcrumb: return Breadcrumb(body, px);
                case SpriteKind.HairClump: return HairClump(body, px);
                case SpriteKind.Cat: return Cat(body, px);
                case SpriteKind.DustMote: return DustMote(body, px);
                case SpriteKind.Dock: return Dock(body, px);
                case SpriteKind.Broom: return Broom(body, px);
                case SpriteKind.Droplet: return Droplet(body, px);
                case SpriteKind.Vacuum: return Vacuum(body, px);
                case SpriteKind.Sock: return Sock(body, px);
                case SpriteKind.Lego: return Lego(body, px);
                case SpriteKind.Puddle: return Puddle(body, px);
                case SpriteKind.Cord: return Cord(body, px);
                case SpriteKind.MopTrail: return MopTrail(body, px);
                case SpriteKind.Battery: return Battery(body, px);
                case SpriteKind.Magnet: return Magnet(body, px);
                case SpriteKind.Bomb: return Bomb(body, px);
                case SpriteKind.Ring: return SoftRing(body, px);
                default: return PlainCircle(body, px);  // LED dùng đĩa tròn.
            }
        }

        /// <summary>
        /// Tạo ô sàn gỗ lặp với các hàng ván so le.
        /// Để xem sàn đang dùng trong từng phòng hãy mở prefab RoomLayout.
        /// </summary>
        public static Sprite FloorTile(int px = 256)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            // Chia ảnh thành hai hàng gỗ.
            // Khe nối rộng ít nhất một pixel và hàng thứ hai có màu tối hơn một chút.
            int plankH = px / 2;
            int seam = Mathf.Max(1, px / 128);
            var board = Palette.FloorBoard;
            var row1 = new Color(board.r * 0.94f, board.g * 0.94f, board.b * 0.94f);
            var seamC = Palette.FloorSeam;

            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                bool bottomRow = y < plankH;
                int vSeamX = bottomRow ? 0 : px / 2;  // Hàng trên lệch nửa tấm ván.
                bool vSeam = (x - vSeamX + px) % px < seam;
                bool hSeam = y % plankH < seam;
                Color c = hSeam || vSeam ? seamC : (bottomRow ? board : row1);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            // Mật độ px/4 pixel trên một đơn vị làm cho cạnh ô sàn dài 4 đơn vị dù thay đổi độ phân giải.
            return Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), px / 4f);
        }

        static readonly Color EyeGlow = new Color(0.86f, 0.95f, 1f, 1f);  // Màu sáng của chi tiết mắt.

        // Ví dụ ghép thân tròn với các chi tiết nhỏ. Các tọa độ tỉ lệ theo kích thước ảnh px.
        static Sprite Robot(Color body, int px)
        {
            var m = NewMask(px);
            RoundedRect(m, px, px * 0.5f, px * 0.47f, px * 0.34f, px * 0.33f, px * 0.12f);
            return Finish(Shade(m, px, body), px, tex =>
            {
                FillRectTex(tex, px, 0.30f, 0.70f, 0.13f, 0.21f, Palette.Ink);  // Khe hút phía trước.
                DrawDot(tex, px * 0.5f, px * 0.62f, px * 0.09f, new Color(0.70f, 0.92f, 1f, 1f));  // Mắt cảm biến.
            });
        }

        // Dùng biên tròn lượn sóng cho bụi bông rồi bổ sung hai mắt sau khi đã tô sáng tối.
        static Sprite DustBunny(Color body, int px)
        {
            var m = NewMask(px);
            Fuzzy(m, px, px * 0.5f, px * 0.48f, px * 0.39f);
            return Finish(Shade(m, px, body), px, tex => SmallEyes(tex, px));
        }

        // Ba tam giác lệch nhau tạo đường bao góc cạnh của vụn bánh.
        static Sprite Breadcrumb(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            TriMask(m, px, new Vector2(c * 0.16f, c * 0.42f), new Vector2(c * 0.52f, c * 0.30f), new Vector2(c * 0.40f, c * 0.72f));
            TriMask(m, px, new Vector2(c * 0.44f, c * 0.34f), new Vector2(c * 0.84f, c * 0.46f), new Vector2(c * 0.60f, c * 0.76f));
            TriMask(m, px, new Vector2(c * 0.30f, c * 0.54f), new Vector2(c * 0.64f, c * 0.58f), new Vector2(c * 0.46f, c * 0.88f));
            return Finish(Shade(m, px, body), px, tex => SmallEyes(tex, px));
        }

        // Thân là một elip, các tam giác chồng lên tạo những lọn tóc chìa ra quanh thân.
        static Sprite HairClump(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Ellipse(m, px, c * 0.5f, c * 0.47f, c * 0.33f, c * 0.27f);
            TriMask(m, px, new Vector2(c * 0.5f, c * 0.47f), new Vector2(c * 0.08f, c * 0.62f), new Vector2(c * 0.20f, c * 0.38f));
            TriMask(m, px, new Vector2(c * 0.5f, c * 0.47f), new Vector2(c * 0.92f, c * 0.60f), new Vector2(c * 0.80f, c * 0.40f));
            TriMask(m, px, new Vector2(c * 0.5f, c * 0.52f), new Vector2(c * 0.40f, c * 0.94f), new Vector2(c * 0.58f, c * 0.90f));
            TriMask(m, px, new Vector2(c * 0.44f, c * 0.44f), new Vector2(c * 0.18f, c * 0.14f), new Vector2(c * 0.34f, c * 0.22f));
            return Finish(Shade(m, px, body), px, tex => SmallEyes(tex, px));
        }

        // Dùng elip cho thân và tam giác cho tai.
        // Mỗi đoạn đuôi thu nhỏ dần theo t, mắt được thêm ở bước Finish.
        static Sprite Cat(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Ellipse(m, px, c * 0.48f, c * 0.44f, c * 0.34f, c * 0.30f);
            TriMask(m, px, new Vector2(c * 0.22f, c * 0.62f), new Vector2(c * 0.42f, c * 0.66f), new Vector2(c * 0.28f, c * 0.92f));
            TriMask(m, px, new Vector2(c * 0.74f, c * 0.62f), new Vector2(c * 0.54f, c * 0.66f), new Vector2(c * 0.68f, c * 0.92f));
            for (int i = 0; i <= 6; i++)  // Đuôi cong lên từ góc dưới phải.
            {
                float t = i / 6f, ang = Mathf.Lerp(-0.4f, 1.4f, t);
                Disc(m, px, c * 0.80f + Mathf.Cos(ang) * c * 0.17f, c * 0.30f + Mathf.Sin(ang) * c * 0.22f, c * (0.075f - 0.035f * t));
            }
            return Finish(Shade(m, px, body), px, tex => BigEyes(tex, px));
        }

        // Lõi tròn và bốn tam giác theo bốn trục tạo hình tia sáng của hạt bụi có thể nhặt.
        static Sprite DustMote(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Disc(m, px, c * 0.5f, c * 0.5f, c * 0.16f);
            TriMask(m, px, new Vector2(c * 0.44f, c * 0.5f), new Vector2(c * 0.56f, c * 0.5f), new Vector2(c * 0.5f, c * 0.96f));
            TriMask(m, px, new Vector2(c * 0.44f, c * 0.5f), new Vector2(c * 0.56f, c * 0.5f), new Vector2(c * 0.5f, c * 0.04f));
            TriMask(m, px, new Vector2(c * 0.5f, c * 0.44f), new Vector2(c * 0.5f, c * 0.56f), new Vector2(c * 0.96f, c * 0.5f));
            TriMask(m, px, new Vector2(c * 0.5f, c * 0.44f), new Vector2(c * 0.5f, c * 0.56f), new Vector2(c * 0.04f, c * 0.5f));
            return Finish(Shade(m, px, body), px, tex => DrawDot(tex, c * 0.5f, c * 0.5f, c * 0.11f, new Color(1f, 0.85f, 0.94f, 1f)));
        }

        // Dựng mặt đế bằng hình chữ nhật bo góc rồi vẽ vòng sáng elip bằng màu Accent.
        static Sprite Dock(Color body, int px)
        {
            var m = NewMask(px);
            RoundedRect(m, px, px * 0.5f, px * 0.5f, px * 0.42f, px * 0.22f, px * 0.10f);
            return Finish(Shade(m, px, body), px, tex => DrawRing(tex, px, px * 0.5f, px * 0.5f, px * 0.34f, px * 0.16f, Palette.Accent));
        }

        // Ghép cán và phần lông bằng hai vùng phủ chung để không có viền đen ở chỗ chúng gặp nhau.
        static Sprite Broom(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.5f, c * 0.40f, c * 0.055f, c * 0.34f, c * 0.05f);  // Cán chổi.
            // Phần lông xòe.
            TriMask(m, px, new Vector2(c * 0.27f, c * 0.98f), new Vector2(c * 0.73f, c * 0.98f), new Vector2(c * 0.5f, c * 0.58f));
            return Finish(Shade(m, px, body), px, null);  // Dụng cụ không cần vẽ mắt.
        }

        // Tạo giọt nước bằng đáy tròn, đầu nhọn và một chấm màu sáng ở giữa.
        static Sprite Droplet(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Disc(m, px, c * 0.5f, c * 0.40f, c * 0.30f);
            // Đầu nhọn hướng lên.
            TriMask(m, px, new Vector2(c * 0.24f, c * 0.44f), new Vector2(c * 0.76f, c * 0.44f), new Vector2(c * 0.5f, c * 0.96f));
            return Finish(Shade(m, px, body), px, tex => DrawDot(tex, c * 0.5f, c * 0.40f, c * 0.11f, new Color(0.72f, 0.9f, 1f, 1f)));
        }

        // Hai khối bo góc tạo thân và đầu hút. Màu mắt được vẽ sau bước đổ bóng để không bị đổi màu.
        static Sprite Vacuum(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.52f, c * 0.46f, c * 0.22f, c * 0.40f, c * 0.10f);  // Thân máy.
            RoundedRect(m, px, c * 0.26f, c * 0.70f, c * 0.14f, c * 0.07f, c * 0.05f);  // Đầu hút nhô sang trái.
            return Finish(Shade(m, px, body), px, tex =>
            {
                DrawDot(tex, c * 0.56f, c * 0.62f, c * 0.09f, new Color(1f, 0.4f, 0.35f, 1f));  // Mắt nhìn giận dữ.
            });
        }

        // Tạo dáng tất cao bằng một khối bo tròn và gắn mắt nhỏ trên thân.
        static Sprite Sock(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.5f, c * 0.46f, c * 0.24f, c * 0.36f, c * 0.14f);  // Thân tất.
            return Finish(Shade(m, px, body), px, tex => SmallEyes(tex, px));
        }

        // Vẽ thân khối rồi thêm các nút nổi với màu stud để phân biệt với chướng ngại trơn.
        static Sprite Lego(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.5f, c * 0.46f, c * 0.34f, c * 0.30f, c * 0.06f);
            var stud = new Color(0.82f, 0.82f, 0.9f, 1f);
            return Finish(Shade(m, px, body), px, tex =>
            {
                DrawDot(tex, c * 0.36f, c * 0.66f, c * 0.07f, stud);
                DrawDot(tex, c * 0.64f, c * 0.66f, c * 0.07f, stud);
                DrawDot(tex, c * 0.36f, c * 0.46f, c * 0.07f, stud);
                DrawDot(tex, c * 0.64f, c * 0.46f, c * 0.07f, stud);
            });
        }

        // Dùng elip có bán kính ngang lớn hơn bán kính dọc để diễn tả vũng nước trải trên sàn.
        static Sprite Puddle(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Ellipse(m, px, c * 0.5f, c * 0.45f, c * 0.44f, c * 0.28f);  // Vũng nước nông.
            return Finish(Shade(m, px, body), px, null);
        }

        // Đi từ trái qua phải, thay đổi Y bằng sóng sin theo t để các điểm trên thân dây tạo thành đường lượn.
        static Sprite Cord(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            float headX = 0f, headY = 0f;
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                float x = Mathf.Lerp(c * 0.12f, c * 0.88f, t);
                float y = c * 0.5f + Mathf.Sin(t * Mathf.PI * 2f) * c * 0.15f;
                Disc(m, px, x, y, c * 0.095f);
                headX = x; headY = y;
            }
            return Finish(Shade(m, px, body), px, tex =>
            {
                DrawDot(tex, headX - c * 0.03f, headY + c * 0.03f, c * 0.045f, EyeGlow);
                DrawDot(tex, headX + c * 0.03f, headY - c * 0.03f, c * 0.045f, EyeGlow);
            });
        }

        // Vệt nước thuôn theo thân hình. Phạm vi gây sát thương trong game do TrailPatch tính riêng.
        static Sprite MopTrail(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Ellipse(m, px, c * 0.5f, c * 0.5f, c * 0.46f, c * 0.24f);  // Vệt nước dài.
            return Finish(Shade(m, px, body), px, null);
        }

        // Ghép thân với cực pin. Vạch bên trong được vẽ lên vùng đã có màu bằng FillRectTex.
        static Sprite Battery(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.5f, c * 0.46f, c * 0.24f, c * 0.34f, c * 0.08f);  // Thân pin.
            RoundedRect(m, px, c * 0.5f, c * 0.84f, c * 0.09f, c * 0.05f, c * 0.03f);  // Cực trên.
            return Finish(Shade(m, px, body), px, tex =>
                FillRectTex(tex, px, 0.30f, 0.70f, 0.40f, 0.52f, Palette.Accent));  // Vạch điện tích.
        }

        // Hai nhánh và thanh nối tạo hình chữ U. Màu ở hai cực được thêm sau khi tô thân.
        static Sprite Magnet(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            RoundedRect(m, px, c * 0.30f, c * 0.42f, c * 0.085f, c * 0.26f, c * 0.04f);  // Nhánh trái.
            RoundedRect(m, px, c * 0.70f, c * 0.42f, c * 0.085f, c * 0.26f, c * 0.04f);  // Nhánh phải.
            RoundedRect(m, px, c * 0.50f, c * 0.66f, c * 0.30f, c * 0.085f, c * 0.06f);  // Thanh nối phía trên.
            return Finish(Shade(m, px, body), px, tex =>
            {
                FillRectTex(tex, px, 0.21f, 0.39f, 0.16f, 0.26f, Palette.Accent);  // Hai cực nam châm.
                FillRectTex(tex, px, 0.61f, 0.79f, 0.16f, 0.26f, Palette.Accent);
            });
        }

        // Dùng đĩa tròn cho thân bom, thêm dây và điểm sáng ở đầu dây sau khi tạo mặt nạ.
        static Sprite Bomb(Color body, int px)
        {
            var m = NewMask(px); float c = px;
            Disc(m, px, c * 0.5f, c * 0.42f, c * 0.32f);  // Thân tròn.
            RoundedRect(m, px, c * 0.62f, c * 0.78f, c * 0.04f, c * 0.10f, c * 0.03f);  // Dây cháy.
            return Finish(Shade(m, px, body), px, tex =>
                DrawDot(tex, c * 0.66f, c * 0.90f, c * 0.07f, Palette.Accent));  // Tia lửa.
        }

        // Vành có tâm trong suốt. Khoảng cách đến đường tròn quyết định độ đục để viền bớt răng cưa.
        static Sprite SoftRing(Color body, int px)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float r = px * 0.5f;
            // Nửa độ dày tối thiểu 2 pixel để vòng vẫn rõ trên texture nhỏ, tăng theo độ phân giải ở ảnh lớn.
            float halfWidth = Mathf.Max(2f, px * 0.016f);
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = x - r + 0.5f, dy = y - r + 0.5f;
                float distance = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - (r - halfWidth - 0.5f));
                float alpha = Mathf.Clamp01(halfWidth + 0.5f - distance);
                tex.SetPixel(x, y, new Color(body.r, body.g, body.b, body.a * alpha));
            }
            tex.Apply();
            // Đường kính gốc bằng 1 đơn vị giúp vũ khí đặt tỉ lệ trực tiếp theo đường kính vùng tác dụng.
            return Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), px);
        }

        // Tô đĩa cùng màu cho đèn LED. Điểm sát biên có alpha giảm dần theo khoảng cách đến tâm.
        static Sprite PlainCircle(Color body, int px)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = px * 0.5f;
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = x - r + 0.5f, dy = y - r + 0.5f;
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, a <= 0f ? clear : new Color(body.r, body.g, body.b, body.a * a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }

        // Ghi mảng màu vào texture, vẽ thêm chi tiết nếu có rồi mới tạo sprite.
        static Sprite Finish(Color[] pixels, int px, System.Action<Texture2D> overlay)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            tex.SetPixels(pixels);
            overlay?.Invoke(tex);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        }

        // Mặt nạ ảnh vuông có px × px ô. Điểm (x, y) tương ứng chỉ số y × px + x trong mảng một chiều.
        static float[] NewMask(int px) => new float[px * px];

        // Ghi đĩa tâm (cx, cy), bán kính r vào mặt nạ m. Khi hai hình chồng lên nhau, lấy độ phủ lớn hơn.
        static void Disc(float[] m, int px, float cx, float cy, float r)
        {
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = x - cx + 0.5f, dy = y - cy + 0.5f;
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                int i = y * px + x; if (a > m[i]) m[i] = a;
            }
        }

        // Chia độ lệch theo từng bán kính rx, ry để đưa elip về bài toán khoảng cách trong đường tròn đơn vị.
        static void Ellipse(float[] m, int px, float cx, float cy, float rx, float ry)
        {
            float soft = Mathf.Min(rx, ry);
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = (x - cx + 0.5f) / rx, dy = (y - cy + 0.5f) / ry;
                float a = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * soft);
                int i = y * px + x; if (a > m[i]) m[i] = a;
            }
        }

        // hw và hh là nửa chiều rộng và cao. rad là bán kính bo.
        // Khoảng cách âm nằm trong hình, gần 0 là sát mép.
        static void RoundedRect(float[] m, int px, float cx, float cy, float hw, float hh, float rad)
        {
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float qx = Mathf.Abs(x - cx + 0.5f) - (hw - rad);
                float qy = Mathf.Abs(y - cy + 0.5f) - (hh - rad);
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float dist = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rad;
                float a = Mathf.Clamp01(-dist);
                int i = y * px + x; if (a > m[i]) m[i] = a;
            }
        }

        // Dựa vào dấu của điểm so với ba cạnh.
        // Nếu không có cả dấu âm và dương thì điểm ở trong hoặc trên biên tam giác.
        static void TriMask(float[] m, int px, Vector2 a, Vector2 b, Vector2 c)
        {
            // Chỉ xét hình chữ nhật nhỏ nhất bao ba đỉnh,
            // giới hạn các chỉ số từ 0 tới px − 1 để không vượt mảng.
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), 0, px - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))), 0, px - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))), 0, px - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))), 0, px - 1);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
                bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
                if (!(neg && pos)) m[y * px + x] = 1f;
            }
        }

        // Biến bán kính theo góc bằng hai sóng sin để mép cục bụi lởm chởm nhưng vẫn liên tục.
        static void Fuzzy(float[] m, int px, float cx, float cy, float baseR)
        {
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = x - cx + 0.5f, dy = y - cy + 0.5f;
                float ang = Mathf.Atan2(dy, dx);
                float r = baseR * (1f + 0.09f * Mathf.Sin(5f * ang + 0.6f) + 0.05f * Mathf.Sin(8f * ang));
                float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                int i = y * px + x; if (a > m[i]) m[i] = a;
            }
        }

        // Chỉ tô vào vùng đã có độ phủ để chi tiết không tràn ra phần nền trong suốt.
        static void FillRectTex(Texture2D tex, int px, float xMin, float xMax, float yMin, float yMax, Color col)
        {
            int x0 = Mathf.RoundToInt(xMin * px), x1 = Mathf.RoundToInt(xMax * px);
            int y0 = Mathf.RoundToInt(yMin * px), y1 = Mathf.RoundToInt(yMax * px);
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                if (x >= 0 && y >= 0 && x < px && y < px && tex.GetPixel(x, y).a > 0f) tex.SetPixel(x, y, col);
        }

        // So khoảng cách chuẩn hóa với 1 để tìm vành elip.
        // Ngưỡng 0,09 điều khiển độ dày theo tỉ lệ của hai bán kính.
        static void DrawRing(Texture2D tex, int px, float cx, float cy, float rx, float ry, Color col)
        {
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float dx = (x - cx + 0.5f) / rx, dy = (y - cy + 0.5f) / ry;
                if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 1f) < 0.09f && tex.GetPixel(x, y).a > 0f)
                    tex.SetPixel(x, y, col);
            }
        }

        // Canh hai mắt nhỏ theo tỉ lệ kích thước ảnh để dùng chung cho các loại quái.
        static void SmallEyes(Texture2D tex, int px)
        {
            DrawDot(tex, px * 0.40f, px * 0.56f, px * 0.055f, EyeGlow);
            DrawDot(tex, px * 0.60f, px * 0.56f, px * 0.055f, EyeGlow);
        }

        // Tăng kích thước mắt cho hình mèo nhưng vẫn tính theo cạnh px.
        static void BigEyes(Texture2D tex, int px)
        {
            DrawDot(tex, px * 0.40f, px * 0.54f, px * 0.08f, EyeGlow);
            DrawDot(tex, px * 0.60f, px * 0.54f, px * 0.08f, EyeGlow);
        }

        // Dấu của tích có hướng cho biết điểm p ở phía nào của đường thẳng qua a và b.
        static float Sign(Vector2 p, Vector2 a, Vector2 b) =>
            (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        // Duyệt hộp bao của chấm tròn, bỏ điểm ngoài ảnh rồi
        // so bình phương khoảng cách với rad² để tô màu col.
        static void DrawDot(Texture2D tex, float cx, float cy, float rad, Color col)
        {
            int x0 = Mathf.FloorToInt(cx - rad), x1 = Mathf.CeilToInt(cx + rad);
            int y0 = Mathf.FloorToInt(cy - rad), y1 = Mathf.CeilToInt(cy + rad);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if (x < 0 || y < 0 || x >= tex.width || y >= tex.height) continue;
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= rad * rad) tex.SetPixel(x, y, col);
            }
        }
    }
}

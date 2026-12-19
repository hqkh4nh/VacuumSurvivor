using UnityEngine;

namespace VacuumSurvivor
{
    /// <summary>
    /// Các màu chung dùng khi sinh sprite.
    /// Color nhận từng kênh từ 0 đến 1, mã hex bên cạnh dùng thang 0 đến 255.
    /// </summary>
    public static class Palette
    {
        public static readonly Color NightBg    = new Color(0.106f, 0.106f, 0.184f);  // #1B1B2F, nền đêm của camera.
        public static readonly Color FloorBoard = new Color(0.227f, 0.180f, 0.157f);  // #3A2E28 gỗ tối màu
        public static readonly Color FloorSeam  = new Color(0.157f, 0.122f, 0.106f);  // #281F1B khe giữa hai ván
        public static readonly Color Moonlight  = new Color(0.682f, 0.745f, 0.839f);  // #AEBED6 ánh sáng lạnh từ phía trên
        public static readonly Color Ink        = new Color(0.078f, 0.063f, 0.094f);  // #141018 nét viền

        public static readonly Color Accent     = new Color(0.957f, 0.447f, 0.714f);  // #F472B6 màu nhấn năng lượng

        public static readonly Color Robot      = new Color(0.839f, 0.855f, 0.894f);  // #D6DAE4 kim loại
        public static readonly Color DustBunny  = new Color(0.549f, 0.541f, 0.627f);  // #8C8AA0 xám tím
        public static readonly Color Breadcrumb = new Color(0.851f, 0.702f, 0.329f);  // #D9B354 vàng nâu
        public static readonly Color HairClump  = new Color(0.282f, 0.282f, 0.333f);  // #484855 xám than
        public static readonly Color Cat        = new Color(0.700f, 0.550f, 0.420f);  // #B38C6B nâu xám
        public static readonly Color DustMote   = new Color(0.976f, 0.659f, 0.831f);  // #F9A8D4 hồng nhạt
    }
}

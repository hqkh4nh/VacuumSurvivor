#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VacuumSurvivor.EditorTools
{
    /// <summary>
    /// Công cụ Editor chỉnh các prefab giao diện ngay tại đường dẫn cũ để scene giữ được tham chiếu.
    /// Khi chơi, các controller như HUD và EndScreen đọc các thành phần đã lưu trong prefab.
    /// </summary>
    public static class UIUpgrader
    {
        // Các màu dưới đây dùng khi chỉnh prefab trong Editor.
        // Color nhận bốn thành phần đỏ, lục, lam và độ đục.
        // Ba màu chữ đầu lần lượt dùng cho nội dung chính, nội dung nhấn mạnh và chú thích phụ.
        static readonly Color TextCream = new Color(0.96f, 0.95f, 0.89f, 1f);
        static readonly Color TextMint = new Color(0.59f, 0.98f, 0.83f, 1f);
        static readonly Color TextMuted = new Color(0.70f, 0.83f, 0.82f, 1f);
        static readonly Color TextDark = new Color(0.05f, 0.14f, 0.16f, 1f);  // Chữ đậm trên nút sáng.
        static readonly Color GoldAccent = new Color(0.98f, 0.80f, 0.28f, 1f);  // Viền phím bấm và số điểm.
        static readonly Color InsetBg = new Color(0.04f, 0.11f, 0.14f, 0.90f);  // Nền ô nhỏ bên trong bảng.
        static readonly Color ScrimBg = new Color(0.03f, 0.06f, 0.09f, 0.82f);  // Lớp tối phủ sau bảng.
        static readonly Color OutlineDark = new Color(0.06f, 0.04f, 0.08f, 0.92f);  // Màu viền chữ và nút kéo.

        // Lệnh này ghi thay đổi lên asset. Cấu hình ảnh trước rồi mới gán vào các prefab sử dụng chúng.
        [MenuItem("VacuumSurvivor/Upgrade UI Prefabs")]
        public static string UpgradeAll()
        {
            // Chạy theo thứ tự phụ thuộc. HUD chứa cả bảng Pause. Ba hàm Upgrade bên dưới chỉnh HUD,
            // EndScreen và MainMenuScreen. Muốn xem bảng chọn thẻ, mở riêng LevelUpPanel.prefab.
            ConfigureSprites();
            WireSkillUpgradeIcons();
            UpgradeHUD();
            UpgradeEndScreen();
            UpgradeMainMenu();
            // Áp dụng lựa chọn scene khi bấm Play,
            // ghi các asset đã đánh dấu thay đổi rồi đồng bộ lại AssetDatabase.
            BootFromMainMenu.Apply();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Upgraded UI sprites, UpgradeData icons, HUD, Pause, EndScreen, and MainMenu.";
        }

        // Border là số pixel giữ ở bốn mép trái, dưới, phải, trên khi dùng Image.Type.Sliced.
        // ModalFrame giữ 56 px mỗi mép để góc bo không bị kéo méo.
        // Vector4.zero dùng cho ảnh không cần chia mép.
        static void ConfigureSprites()
        {
            // Nhập xong file ảnh trước khi tìm TextureImporter và Sprite theo đường dẫn.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureSprite("Assets/Art/Interface/ModalFrame.png", new Vector4(56, 56, 56, 56));
            ConfigureSprite("Assets/Art/Interface/SkillSlotFrame.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/EquipSlotFrame.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/EmblemWin.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/EmblemLose.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/WhiteSquare.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/LeftGradient.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/SlotGlowRing.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/UpgradeIcons/TurbineLuot.png", Vector4.zero);
            ConfigureSprite("Assets/Art/Interface/UpgradeIcons/BuongHutBui.png", Vector4.zero);

            // Chỉ lưu tên gốc trong mảng. Vòng lặp ghép chung thư mục và đuôi .png cho từng biểu tượng.
            string[] icons =
            {
                "IconBattery", "IconDust", "IconClock", "IconPause", "IconVolume",
                "IconTrophy", "IconPlay", "IconRestart", "IconHome", "IconHelp", "IconQuit", "IconKills"
            };
            foreach (var name in icons)
                ConfigureSprite($"Assets/Art/Interface/Icons/{name}.png", Vector4.zero);
        }

        // Chỉ nhập lại ảnh nếu có thay đổi thiết lập, tránh xử lý lại cùng một tài nguyên nhiều lần.
        static void ConfigureSprite(string path, Vector4 border)
        {
            // path là đường dẫn dưới Assets. importer quản lý cách Unity đọc file ảnh trong dự án.
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture: " + path);

            // changed ghi nhận có ít nhất một thiết lập khác giá trị cần dùng.
            // Single coi cả ảnh là một sprite.
            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
            // Quy ước 100 pixel trên mỗi đơn vị.
            // Cho phép sai số 0,01 khi so sánh số thực để tránh nhập lại vô ích.
            if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f) { importer.spritePixelsPerUnit = 100f; changed = true; }
            // Xử lý mép trong suốt và tắt các bản ảnh thu nhỏ (mipmap) cho bộ ảnh giao diện.
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
            if (changed) importer.SaveAndReimport();
        }

        // Nối biểu tượng với dữ liệu thẻ để LevelUpPanel có thể đọc trực tiếp từ UpgradeData.
        static void WireSkillUpgradeIcons()
        {
            AssignUpgradeIcon("Assets/ScriptableObjects/Upgrades/TurbineLuot.asset", "Assets/Art/Interface/UpgradeIcons/TurbineLuot.png");
            AssignUpgradeIcon("Assets/ScriptableObjects/Upgrades/BuongHutBui.asset", "Assets/Art/Interface/UpgradeIcons/BuongHutBui.png");
        }

        // assetPath dẫn đến dữ liệu nâng cấp, spritePath dẫn đến ảnh. Hai file được nối qua trường icon.
        static void AssignUpgradeIcon(string assetPath, string spritePath)
        {
            var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(assetPath);
            var sprite = LoadSprite(spritePath);
            if (upgrade == null || sprite == null) return;
            upgrade.icon = sprite;
            // Đánh dấu ScriptableObject đã thay đổi để lệnh SaveAssets cuối UpgradeAll ghi dữ liệu xuống đĩa.
            EditorUtility.SetDirty(upgrade);
        }

        // Mở nội dung prefab để chỉnh sửa, lưu lại rồi giải phóng bản tạm trong finally.
        static void UpgradeHUD()
        {
            const string path = "Assets/Prefabs/UI/HUD.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // root là bản prefab đang chỉnh. hud nhận các ô thông tin, overlay nhận nút Pause và các
                // thành phần của bảng tạm dừng.
                // Find bên dưới phụ thuộc vào đúng tên và cấp con trong Hierarchy.
                var hud = root.GetComponent<HUD>();
                var overlay = root.GetComponent<GameplayOverlay>();
                var font = LoadDefaultFont();

                // Tải các khung và nền nút một lần để truyền cho các hàm tạo con. WhiteSquare là ảnh trắng
                // có thể nhuộm màu bằng Image.color, dùng cho nhiều thanh và nền nhỏ.
                var modalSprite = LoadSprite("Assets/Art/Interface/ModalFrame.png");
                var skillFrame = LoadSprite("Assets/Art/Interface/SkillSlotFrame.png");
                var equipFrame = LoadSprite("Assets/Art/Interface/EquipSlotFrame.png");
                var playPlate = LoadSprite("Assets/Art/Interface/PlayPlate.png");
                var menuPlate = LoadSprite("Assets/Art/Interface/MenuPlate.png");
                var whiteSprite = LoadSprite("Assets/Art/Interface/WhiteSquare.png");

                // Bố trí biểu tượng pin, bụi và các thanh tiến độ trong bảng trạng thái.
                var statusPlate = root.transform.Find("StatusPlate") as RectTransform;
                if (statusPlate != null)
                {
                    // Trong Canvas, anchoredPosition là độ lệch của pivot so với neo.
                    // X dương sang phải, Y âm đi xuống.
                    // Khi hai neo trùng nhau, sizeDelta là chiều rộng
                    // và chiều cao theo đơn vị bố cục của Canvas.
                    statusPlate.anchoredPosition = new Vector2(20f, -18f);
                    statusPlate.sizeDelta = new Vector2(284f, 118f);
                }

                var batteryBar = root.transform.Find("BatteryBar") as RectTransform;
                if (batteryBar != null)
                {
                    batteryBar.anchoredPosition = new Vector2(68f, -54f);
                    batteryBar.sizeDelta = new Vector2(218f, 16f);
                    var bLabel = batteryBar.Find("BatteryLabel") as RectTransform;
                    if (bLabel != null)
                    {
                        bLabel.anchoredPosition = new Vector2(0f, 14f);
                        StyleText(bLabel.GetComponent<UnityEngine.UI.Text>(), 17, FontStyle.Bold, TextCream, true);
                    }
                }

                var dustBar = root.transform.Find("DustBar") as RectTransform;
                if (dustBar != null)
                {
                    dustBar.anchoredPosition = new Vector2(68f, -110f);
                    dustBar.sizeDelta = new Vector2(218f, 10f);
                }

                var levelLabel = root.transform.Find("LevelLabel") as RectTransform;
                if (levelLabel != null)
                {
                    levelLabel.anchorMin = new Vector2(0f, 1f);
                    levelLabel.anchorMax = new Vector2(0f, 1f);
                    levelLabel.pivot = new Vector2(0f, 1f);
                    levelLabel.anchoredPosition = new Vector2(68f, -77f);
                    levelLabel.sizeDelta = new Vector2(92f, 26f);
                    StyleText(levelLabel.GetComponent<UnityEngine.UI.Text>(), 16, FontStyle.Bold, TextMint, true);
                }

                var dustProgress = root.transform.Find("Dust Progress") as RectTransform;
                if (dustProgress != null)
                {
                    // Neo (0, 1) chỉ góc trên trái của cha. Đặt pivot cùng góc để khi đổi kích thước,
                    // nhãn mở rộng sang phải và xuống dưới từ vị trí cố định.
                    dustProgress.anchorMin = new Vector2(0f, 1f);
                    dustProgress.anchorMax = new Vector2(0f, 1f);
                    dustProgress.pivot = new Vector2(0f, 1f);
                    dustProgress.anchoredPosition = new Vector2(158f, -77f);
                    dustProgress.sizeDelta = new Vector2(128f, 26f);
                    StyleText(dustProgress.GetComponent<UnityEngine.UI.Text>(), 15, FontStyle.Bold, new Color(0.62f, 0.88f, 1f, 1f), true);
                }

                // Xóa đúng biểu tượng cùng tên trước khi thêm.
                // Giữ lại Image của pin để HUD thay màu theo trạng thái.
                RemoveChildIfExists(root.transform, "BatteryHudIcon");
                var batteryIconImg = CreateIcon(root.transform, "BatteryHudIcon", LoadSprite("Assets/Art/Interface/Icons/IconBattery.png"),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -34f), new Vector2(30f, 36f));

                RemoveChildIfExists(root.transform, "DustHudIcon");
                CreateIcon(root.transform, "DustHudIcon", LoadSprite("Assets/Art/Interface/Icons/IconDust.png"),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(33f, -82f), new Vector2(28f, 28f));

                // Căn đồng hồ, tên phòng và thanh máu boss cùng vùng phía trên.
                var roomPlate = root.transform.Find("RoomPlate") as RectTransform;
                if (roomPlate != null)
                {
                    roomPlate.anchoredPosition = new Vector2(0f, -18f);
                    roomPlate.sizeDelta = new Vector2(262f, 82f);
                }

                var roomName = root.transform.Find("Room Name") as RectTransform;
                if (roomName != null)
                {
                    roomName.anchoredPosition = new Vector2(0f, -29f);
                    StyleText(roomName.GetComponent<UnityEngine.UI.Text>(), 15, FontStyle.Bold, TextMint, true);
                }

                var timerLabel = root.transform.Find("TimerLabel") as RectTransform;
                if (timerLabel != null)
                {
                    timerLabel.anchoredPosition = new Vector2(14f, -54f);
                    timerLabel.sizeDelta = new Vector2(160f, 38f);
                    StyleText(timerLabel.GetComponent<UnityEngine.UI.Text>(), 27, FontStyle.Bold, TextCream, true);
                }

                RemoveChildIfExists(root.transform, "ClockHudIcon");
                CreateIcon(root.transform, "ClockHudIcon", LoadSprite("Assets/Art/Interface/Icons/IconClock.png"),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-58f, -59f), new Vector2(26f, 26f));

                var bossBar = root.transform.Find("BossBar") as RectTransform;
                if (bossBar != null)
                    bossBar.anchoredPosition = new Vector2(0f, -110f);

                // Bổ sung khung chỉ hướng đế sạc. GameplayOverlay cập nhật vị trí khi chơi.
                var dockInd = root.transform.Find("Dock indicator");
                if (dockInd != null)
                {
                    var dockBg = dockInd.GetComponent<UnityEngine.UI.Image>();
                    if (dockBg != null)
                    {
                        dockBg.sprite = modalSprite;
                        dockBg.type = UnityEngine.UI.Image.Type.Sliced;
                        // Tăng mật độ pixel của sprite để các mép 9-slice
                        // chiếm ít chỗ hơn trên khung chỉ hướng nhỏ.
                        dockBg.pixelsPerUnitMultiplier = 3.5f;
                        dockBg.color = Color.white;
                    }
                }

                // Dọn bảng vũ khí cũ trước khi thay bằng dãy ô trang bị.
                RemoveChildIfExists(root.transform, "WeaponsPlate");

                // Dựng lại sáu ô trang bị dưới bảng trạng thái để không tạo trùng khi chạy lệnh lần nữa.
                RemoveChildIfExists(root.transform, "EquipmentBar");
                var equipBar = BuildEquipmentBar(root.transform, equipFrame, whiteSprite, font);

                // Ba ô giữa cạnh dưới hiển thị vòi nước, lướt và nam châm.
                RemoveChildIfExists(root.transform, "SkillBar");
                var glowRing = LoadSprite("Assets/Art/Interface/SlotGlowRing.png");
                // Hàm trả về một bộ ba theo thứ tự cố định.
                // Tách ra ngay để nối từng ô vào đúng trường trên HUD.
                var (waterSlot, dashSlot, magnetSlot) = BuildSkillBar(root.transform, skillFrame, glowRing, whiteSprite, font);

                // Đặt nút tạm dừng ở góc trên phải.
                RemoveChildIfExists(root.transform, "PauseHudButton");
                var pauseHudBtn = BuildPauseHudButton(root.transform, equipFrame, LoadSprite("Assets/Art/Interface/Icons/IconPause.png"), font, overlay);

                // Đưa bảng tạm dừng về cuối danh sách con để Canvas vẽ nó đè lên HUD.
                var pauseOverlay = root.transform.Find("Pause overlay");
                if (pauseOverlay != null)
                {
                    pauseOverlay.SetAsLastSibling();
                    UpgradePauseOverlay(pauseOverlay, overlay, modalSprite, playPlate, menuPlate, whiteSprite, font);
                }

                // hudSo và ovSo cho phép sửa các trường Unity lưu trên HUD và GameplayOverlay.
                // Tên trong FindProperty phải trùng tên trường C#, kể cả trường private có [SerializeField].
                var hudSo = new SerializedObject(hud);
                hudSo.FindProperty("batteryIcon").objectReferenceValue = batteryIconImg;
                hudSo.FindProperty("waterSkillSlot").objectReferenceValue = waterSlot;
                hudSo.FindProperty("dashSkillSlot").objectReferenceValue = dashSlot;
                hudSo.FindProperty("magnetSkillSlot").objectReferenceValue = magnetSlot;
                hudSo.FindProperty("equipmentBar").objectReferenceValue = equipBar;
                // Áp dụng thay đổi từ SerializedObject vào component mà không tạo bước Undo.
                // SaveAsPrefabAsset bên dưới mới ghi toàn bộ cây đối tượng về file prefab.
                hudSo.ApplyModifiedPropertiesWithoutUndo();

                var ovSo = new SerializedObject(overlay);
                ovSo.FindProperty("pauseHudButton").objectReferenceValue = pauseHudBtn;
                ovSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            // Luôn giải phóng nội dung đã mở, kể cả khi thiếu ảnh hoặc lỗi lúc gán tham chiếu.
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Mỗi ô có khung, biểu tượng và nhãn cấp riêng. Mảng slots nối từng ô với WeaponKind tương ứng.
        static EquipmentBarView BuildEquipmentBar(Transform parent, Sprite slotFrame, Sprite whiteSprite, Font font)
        {
            var barGo = new GameObject("EquipmentBar", typeof(RectTransform), typeof(EquipmentBarView));
            // SetParent(parent, false) dùng hệ tọa độ cục bộ của cha.
            // Hậu tố Go chỉ GameObject, Rt chỉ RectTransform điều khiển bố cục.
            barGo.transform.SetParent(parent, false);
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(22f, -142f);
            barRt.sizeDelta = new Vector2(326f, 70f);

            var heading = CreateText(barGo.transform, "Heading", "TRANG BỊ", font, 12, FontStyle.Bold, TextMint, TextAnchor.MiddleLeft, true);
            var hRt = heading.rectTransform;
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(2f, 0f);
            hRt.sizeDelta = new Vector2(0f, 18f);

            var rowGo = new GameObject("SlotsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(barGo.transform, false);
            var rowRt = (RectTransform)rowGo.transform;
            rowRt.anchorMin = new Vector2(0f, 0f);
            rowRt.anchorMax = new Vector2(1f, 0f);
            rowRt.pivot = new Vector2(0f, 0f);
            rowRt.anchoredPosition = Vector2.zero;
            rowRt.sizeDelta = new Vector2(0f, 50f);

            // HorizontalLayoutGroup xếp ô từ trái sang phải, cách nhau 6 đơn vị.
            // Giữ kích thước từng ô do code đặt, tránh tự kéo giãn cho đầy hàng.
            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Mỗi phần tử mô tả một ô. kind để tra vũ khí khi chơi, name để đặt tên con trong Hierarchy,
            // iconPath để nạp ảnh. Thứ tự mảng cũng là thứ tự các ô trên HUD.
            (WeaponKind kind, string name, string iconPath)[] defs =
            {
                (WeaponKind.Suction, "Suction", "Assets/Art/Interface/UpgradeIcons/LucHutCap.png"),
                (WeaponKind.Projectile, "Projectile", "Assets/Art/Interface/UpgradeIcons/VoiXit.png"),
                (WeaponKind.Orbit, "Orbit", "Assets/Art/Interface/UpgradeIcons/ChoiQuay.png"),
                (WeaponKind.Trail, "Trail", "Assets/Art/Interface/UpgradeIcons/VetLau.png"),
                (WeaponKind.Laser, "Laser", "Assets/Art/Interface/UpgradeIcons/TiaLidar.png"),
                (WeaponKind.Push, "Push", "Assets/Art/Interface/UpgradeIcons/CoiBaoDong.png"),
            };

            var view = barGo.GetComponent<EquipmentBarView>();
            var so = new SerializedObject(view);
            // Cấp đủ phần tử trong mảng slots của prefab trước khi truy cập từng chỉ số i.
            var slotsProp = so.FindProperty("slots");
            slotsProp.arraySize = defs.Length;

            for (int i = 0; i < defs.Length; i++)
            {
                var def = defs[i];
                var tile = new GameObject($"EquipSlot_{def.name}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tile.transform.SetParent(rowGo.transform, false);
                var tileRt = (RectTransform)tile.transform;
                tileRt.sizeDelta = new Vector2(48f, 48f);

                var frameImg = tile.GetComponent<UnityEngine.UI.Image>();
                frameImg.sprite = slotFrame;
                frameImg.preserveAspect = true;
                // Khung chỉ để hiển thị. Tắt raycastTarget để hình không chặn thao tác chuột trên UI phía sau.
                frameImg.raycastTarget = false;

                var iconImg = CreateIcon(tile.transform, "Icon", LoadSprite(def.iconPath),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 2f), new Vector2(32f, 32f));

                // badgeGo bật hoặc tắt cả nhãn cấp.
                // badgeBg đổi màu nền, lvTxt chứa chữ cấp được cập nhật khi chơi.
                var badgeGo = new GameObject("LevelBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                badgeGo.transform.SetParent(tile.transform, false);
                var badgeRt = (RectTransform)badgeGo.transform;
                badgeRt.anchorMin = new Vector2(1f, 0f);
                badgeRt.anchorMax = new Vector2(1f, 0f);
                badgeRt.pivot = new Vector2(1f, 0f);
                badgeRt.anchoredPosition = new Vector2(-2f, 2f);
                badgeRt.sizeDelta = new Vector2(28f, 15f);
                var badgeBg = badgeGo.GetComponent<UnityEngine.UI.Image>();
                badgeBg.sprite = whiteSprite;
                badgeBg.color = new Color(0.08f, 0.22f, 0.25f, 0.95f);
                badgeBg.raycastTarget = false;

                var lvTxt = CreateText(badgeGo.transform, "Text", "Lv1", font, 10, FontStyle.Bold, TextMint, TextAnchor.MiddleCenter, false);
                Stretch(lvTxt.rectTransform, Vector2.zero, Vector2.zero);

                // el là một phần tử trong slots. FindPropertyRelative truy cập trường bên trong phần tử đó.
                // enumValueIndex dùng chỉ số của WeaponKind nên
                // cách gán này dựa vào thứ tự và giá trị của enum.
                var el = slotsProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("kind").enumValueIndex = (int)def.kind;
                el.FindPropertyRelative("frameImage").objectReferenceValue = frameImg;
                el.FindPropertyRelative("iconImage").objectReferenceValue = iconImg;
                el.FindPropertyRelative("levelBadge").objectReferenceValue = badgeGo;
                el.FindPropertyRelative("badgeBg").objectReferenceValue = badgeBg;
                el.FindPropertyRelative("levelText").objectReferenceValue = lvTxt;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Tạo riêng từng ô rồi trả về ba tham chiếu cho HUD kết nối với kỹ năng tương ứng.
        static (SkillSlotView water, SkillSlotView dash, SkillSlotView magnet) BuildSkillBar(
            Transform parent, Sprite skillFrame, Sprite equipFrame, Sprite whiteSprite, Font font)
        {
            var barGo = new GameObject("SkillBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            barGo.transform.SetParent(parent, false);
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 18f);
            barRt.sizeDelta = new Vector2(290f, 104f);

            // Nhóm tự xếp ba ô quanh giữa cạnh dưới. Mỗi ô giữ kích thước riêng và cách ô kế tiếp 16 đơn vị.
            var hlg = barGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.LowerCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Vòi tự bắn nên ô AUTO chỉ hiển thị. Ô lướt và hút bụi tạo thêm Button để có thể bấm trên HUD.
            var water = CreateSkillSlot(barGo.transform, "SkillSlot_Water", "Vòi xịt", "AUTO",
                LoadSprite("Assets/Art/Interface/UpgradeIcons/VoiXit.png"), skillFrame, equipFrame, whiteSprite, font, clickable: false);
            var dash = CreateSkillSlot(barGo.transform, "SkillSlot_Dash", "Lướt", "SPACE",
                LoadSprite("Assets/Art/Interface/UpgradeIcons/TurbineLuot.png"), skillFrame, equipFrame, whiteSprite, font, clickable: true);
            var magnet = CreateSkillSlot(barGo.transform, "SkillSlot_Magnet", "Hút bụi", "E",
                LoadSprite("Assets/Art/Interface/UpgradeIcons/BuongHutBui.png"), skillFrame, equipFrame, whiteSprite, font, clickable: true);

            return (water, dash, magnet);
        }

        // goName dùng trong Hierarchy, caption là chữ dưới ô, keyLabel là gợi ý phím.
        // clickable quyết định có tạo nút nhận bấm hay chỉ cập nhật hình ảnh.
        static SkillSlotView CreateSkillSlot(
            Transform parent, string goName, string caption, string keyLabel, Sprite iconSprite,
            Sprite skillFrame, Sprite borderSprite, Sprite whiteSprite, Font font, bool clickable)
        {
            // holder giữ cả ô và tên bên dưới.
            // slotGo chỉ chứa phần vuông để hiệu ứng bấm không làm thay đổi bố cục tên.
            var holder = new GameObject(goName, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var holderRt = (RectTransform)holder.transform;
            holderRt.sizeDelta = new Vector2(84f, 102f);

            var slotGo = new GameObject("Slot", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(SkillSlotView));
            slotGo.transform.SetParent(holder.transform, false);
            var slotRt = (RectTransform)slotGo.transform;
            slotRt.anchorMin = new Vector2(0.5f, 1f);
            slotRt.anchorMax = new Vector2(0.5f, 1f);
            slotRt.pivot = new Vector2(0.5f, 1f);
            slotRt.anchoredPosition = Vector2.zero;
            slotRt.sizeDelta = new Vector2(80f, 80f);

            var frameImg = slotGo.GetComponent<UnityEngine.UI.Image>();
            frameImg.sprite = skillFrame;
            frameImg.preserveAspect = true;
            frameImg.raycastTarget = clickable;

            // btn giữ null cho ô tự động.
            // Nút tương tác nhận màu qua frameImg và phản hồi kích thước qua UIButtonFeedback.
            UnityEngine.UI.Button btn = null;
            if (clickable)
            {
                btn = slotGo.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = frameImg;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                slotGo.AddComponent<UIButtonFeedback>();
            }

            // Phần nền bên trong giới hạn lớp phủ hồi chiêu để không lấn lên viền.
            var socketGo = new GameObject("Socket", typeof(RectTransform), typeof(RectMask2D));
            socketGo.transform.SetParent(slotGo.transform, false);
            Stretch((RectTransform)socketGo.transform, new Vector2(11f, 11f), new Vector2(-11f, -11f));

            var iconImg = CreateIcon(socketGo.transform, "Icon", iconSprite,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(iconImg.rectTransform, new Vector2(4f, 4f), new Vector2(-4f, -4f));

            // Lớp phủ nằm trên icon, ban đầu rỗng.
            // SkillSlotView thay đổi fillAmount từ 0 đến 1 để phủ một phần chiều cao của ô tính từ đáy.
            var fillGo = new GameObject("CooldownFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(socketGo.transform, false);
            Stretch((RectTransform)fillGo.transform, Vector2.zero, Vector2.zero);
            var fillImg = fillGo.GetComponent<UnityEngine.UI.Image>();
            fillImg.sprite = whiteSprite;
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
            fillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Bottom;
            fillImg.fillAmount = 0f;
            fillImg.color = new Color(0.03f, 0.08f, 0.11f, 0.78f);
            fillImg.raycastTarget = false;

            var timerTxt = CreateText(socketGo.transform, "TimerText", "", font, 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, true);
            Stretch(timerTxt.rectTransform, Vector2.zero, Vector2.zero);

            // Viền sáng nằm ngoài vùng bị RectMask2D cắt.
            // Để tắt ban đầu cho tới khi SkillSlotView cần báo trạng thái.
            var borderGo = new GameObject("ActiveBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            borderGo.transform.SetParent(slotGo.transform, false);
            Stretch((RectTransform)borderGo.transform, new Vector2(-3f, -3f), new Vector2(3f, 3f));
            var borderImg = borderGo.GetComponent<UnityEngine.UI.Image>();
            borderImg.sprite = borderSprite;
            borderImg.color = new Color(0.45f, 0.94f, 1f, 0.95f);
            borderImg.raycastTarget = false;
            borderImg.enabled = false;

            // Nhãn phím tắt nằm ở góc phải phía dưới của ô.
            var keyBgGo = new GameObject("KeyBadge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            keyBgGo.transform.SetParent(slotGo.transform, false);
            var keyRt = (RectTransform)keyBgGo.transform;
            keyRt.anchorMin = new Vector2(1f, 0f);
            keyRt.anchorMax = new Vector2(1f, 0f);
            keyRt.pivot = new Vector2(1f, 0f);
            keyRt.anchoredPosition = new Vector2(3f, -3f);
            keyRt.sizeDelta = new Vector2(keyLabel.Length > 2 ? 48f : 24f, 19f);
            var keyBg = keyBgGo.GetComponent<UnityEngine.UI.Image>();
            keyBg.sprite = whiteSprite;
            keyBg.color = clickable ? new Color(0.10f, 0.25f, 0.29f, 0.98f) : new Color(0.14f, 0.20f, 0.24f, 0.94f);
            keyBg.raycastTarget = false;
            var keyOutline = keyBgGo.AddComponent<Outline>();
            keyOutline.effectColor = clickable ? GoldAccent : new Color(0.42f, 0.65f, 0.68f, 0.9f);
            keyOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var keyTxt = CreateText(keyBgGo.transform, "Text", keyLabel, font, 10, FontStyle.Bold,
                clickable ? GoldAccent : TextMuted, TextAnchor.MiddleCenter, false);
            Stretch(keyTxt.rectTransform, Vector2.zero, Vector2.zero);

            // Tách chú thích khỏi hình để tên kỹ năng không che số giây hồi.
            var capTxt = CreateText(holder.transform, "Caption", caption, font, 13, FontStyle.Bold, TextCream, TextAnchor.MiddleCenter, true);
            var capRt = capTxt.rectTransform;
            capRt.anchorMin = new Vector2(0f, 0f);
            capRt.anchorMax = new Vector2(1f, 0f);
            capRt.pivot = new Vector2(0.5f, 0f);
            capRt.anchoredPosition = Vector2.zero;
            capRt.sizeDelta = new Vector2(0f, 20f);

            // Gán các thành phần cho SkillSlotView trước, sau đó trả view về để HUD điều khiển ô này khi chơi.
            var view = slotGo.GetComponent<SkillSlotView>();
            var so = new SerializedObject(view);
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("cooldownFill").objectReferenceValue = fillImg;
            so.FindProperty("activeBorder").objectReferenceValue = borderImg;
            so.FindProperty("timerText").objectReferenceValue = timerTxt;
            so.FindProperty("triggerButton").objectReferenceValue = btn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Nút Pause trên HUD mở hoặc đóng bảng qua GameplayOverlay. Dòng chữ ESC bên dưới chỉ gợi ý phím tắt.
        static UnityEngine.UI.Button BuildPauseHudButton(
            Transform parent, Sprite frameSprite, Sprite pauseIcon, Font font, GameplayOverlay overlay)
        {
            var go = new GameObject("PauseHudButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UIButtonFeedback));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-20f, -18f);
            rt.sizeDelta = new Vector2(54f, 54f);

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = frameSprite;
            bg.preserveAspect = true;
            bg.raycastTarget = true;

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            // Ghi hàm xử lý vào Button.onClick của prefab.
            // Khi người chơi nhấn nút, Unity gọi TogglePause trên chính overlay vừa gán.
            UnityEventTools.AddVoidPersistentListener(btn.onClick, overlay.TogglePause);

            CreateIcon(go.transform, "Icon", pauseIcon,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 3f), new Vector2(24f, 24f));

            var esc = CreateText(go.transform, "EscHint", "ESC", font, 10, FontStyle.Bold, TextMint, TextAnchor.MiddleCenter, true);
            var escRt = esc.rectTransform;
            escRt.anchorMin = new Vector2(0.5f, 0f);
            escRt.anchorMax = new Vector2(0.5f, 0f);
            escRt.pivot = new Vector2(0.5f, 0f);
            escRt.anchoredPosition = new Vector2(0f, 4f);
            escRt.sizeDelta = new Vector2(40f, 14f);

            return btn;
        }

        // Tạo các thành phần của bảng tạm dừng và lưu tham chiếu cho GameplayOverlay.
        static void UpgradePauseOverlay(
            Transform pauseOverlay, GameplayOverlay overlay, Sprite modalSprite,
            Sprite playPlate, Sprite menuPlate, Sprite whiteSprite, Font font)
        {
            // scrim là nền mờ sau thẻ. Giữ lại đối tượng phủ màn
            // hình và thay phần nội dung Pause card bên trong.
            var scrim = pauseOverlay.GetComponent<UnityEngine.UI.Image>();
            if (scrim != null) scrim.color = ScrimBg;

            var oldCard = pauseOverlay.Find("Pause card");
            if (oldCard != null) UnityEngine.Object.DestroyImmediate(oldCard.gameObject);

            var cardGo = new GameObject("Pause card", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            cardGo.transform.SetParent(pauseOverlay, false);
            var cardRt = (RectTransform)cardGo.transform;
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(468f, 434f);

            var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
            cardImg.sprite = modalSprite;
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 2.0f;
            cardImg.color = Color.white;

            // Biểu tượng và tiêu đề của bảng tạm dừng.
            CreateIcon(cardGo.transform, "PauseIcon", LoadSprite("Assets/Art/Interface/Icons/IconPause.png"),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-104f, -34f), new Vector2(34f, 34f));

            var title = CreateText(cardGo.transform, "Title", "TẠM DỪNG", font, 30, FontStyle.Bold, TextMint, TextAnchor.MiddleCenter, true);
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(14f, -32f);
            tRt.sizeDelta = new Vector2(220f, 40f);

            CreateDivider(cardGo.transform, "Divider", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(360f, 2f), new Color(0.59f, 0.98f, 0.83f, 0.32f));

            // Dòng tóm tắt được cập nhật khi người chơi mở bảng.
            var sumBg = CreateBox(cardGo.transform, "SummaryPill", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(376f, 36f), InsetBg);
            var sumTxt = CreateText(sumBg.transform, "Text", "Phòng khách  ·  00:00  ·  Cấp 1  ·  Pin 100%", font, 14, FontStyle.Bold, TextCream, TextAnchor.MiddleCenter, false);
            Stretch(sumTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // Nhóm điều chỉnh âm lượng gồm biểu tượng, thanh trượt và phần trăm.
            var volBg = CreateBox(cardGo.transform, "VolumePanel", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(376f, 52f), InsetBg);
            CreateIcon(volBg.transform, "VolIcon", LoadSprite("Assets/Art/Interface/Icons/IconVolume.png"),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(26f, 26f));

            var volLbl = CreateText(volBg.transform, "Label", "Âm lượng", font, 16, FontStyle.Bold, TextCream, TextAnchor.MiddleLeft, false);
            var vlRt = volLbl.rectTransform;
            vlRt.anchorMin = new Vector2(0f, 0.5f); vlRt.anchorMax = new Vector2(0f, 0.5f); vlRt.pivot = new Vector2(0f, 0.5f);
            vlRt.anchoredPosition = new Vector2(48f, 0f); vlRt.sizeDelta = new Vector2(92f, 32f);

            var slider = CreateStyledSlider(volBg.transform, whiteSprite, new Vector2(144f, 0f), new Vector2(162f, 28f));
            // onValueChanged truyền giá trị thực từ 0 đến 1 vào SetVolume.
            // Lưu liên kết ngay trên Slider của prefab.
            UnityEventTools.AddPersistentListener(slider.onValueChanged, overlay.SetVolume);

            var volVal = CreateText(volBg.transform, "Value", "100%", font, 15, FontStyle.Bold, TextMint, TextAnchor.MiddleRight, false);
            var vvRt = volVal.rectTransform;
            vvRt.anchorMin = new Vector2(1f, 0.5f); vvRt.anchorMax = new Vector2(1f, 0.5f); vvRt.pivot = new Vector2(1f, 0.5f);
            vvRt.anchoredPosition = new Vector2(-14f, 0f); vvRt.sizeDelta = new Vector2(54f, 30f);

            // Các nút lần lượt tiếp tục, chơi lại và về menu.
            var resumeBtn = CreateIconButton(cardGo.transform, "ResumeButton", "Tiếp tục", playPlate,
                LoadSprite("Assets/Art/Interface/Icons/IconPlay.png"), font, 21, TextDark, Color.white,
                new Vector2(0f, -14f), new Vector2(356f, 54f), overlay.Resume, 34f);

            CreateIconButton(cardGo.transform, "RestartButton", "Chơi lại", menuPlate,
                LoadSprite("Assets/Art/Interface/Icons/IconRestart.png"), font, 19, TextCream, Color.white,
                new Vector2(0f, -80f), new Vector2(356f, 50f), overlay.RestartRun, 24f);

            CreateIconButton(cardGo.transform, "MenuButton", "Về menu chính", menuPlate,
                LoadSprite("Assets/Art/Interface/Icons/IconHome.png"), font, 19, TextCream, new Color(0.95f, 0.85f, 0.85f, 1f),
                new Vector2(0f, -142f), new Vector2(356f, 50f), overlay.ReturnToMenu, 24f);

            // Giữ riêng tham chiếu thẻ, nút tiếp tục, thanh âm lượng và hai nhãn.
            // GameplayOverlay dùng chúng khi mở bảng và khi người chơi kéo thanh.
            var so = new SerializedObject(overlay);
            so.FindProperty("pauseCard").objectReferenceValue = cardRt;
            so.FindProperty("resume").objectReferenceValue = resumeBtn;
            so.FindProperty("volume").objectReferenceValue = slider;
            so.FindProperty("volumeValue").objectReferenceValue = volVal;
            so.FindProperty("pauseSummaryText").objectReferenceValue = sumTxt;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Màn thắng và thua dùng chung một bộ đối tượng. EndScreen thay nội dung theo kết quả.
        static void UpgradeEndScreen()
        {
            const string path = "Assets/Prefabs/UI/EndScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var endScreen = root.GetComponent<EndScreen>();
                var font = LoadDefaultFont();

                var modalSprite = LoadSprite("Assets/Art/Interface/ModalFrame.png");
                var playPlate = LoadSprite("Assets/Art/Interface/PlayPlate.png");
                var menuPlate = LoadSprite("Assets/Art/Interface/MenuPlate.png");
                var whiteSprite = LoadSprite("Assets/Art/Interface/WhiteSquare.png");
                // Nạp cả hai hình vào cùng prefab.
                // EndScreen.Show chọn đúng hình lúc có sự kiện thắng hoặc thua.
                var winEmblem = LoadSprite("Assets/Art/Interface/EmblemWin.png");
                var loseEmblem = LoadSprite("Assets/Art/Interface/EmblemLose.png");

                var rootPanel = root.transform.Find("Root");
                if (rootPanel == null) throw new InvalidOperationException("Missing EndScreen/Root");

                // Duyệt ngược vì DestroyImmediate làm số con giảm ngay.
                // Xóa từ cuối giữ nguyên chỉ số của những con còn chờ xử lý.
                for (int i = rootPanel.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(rootPanel.GetChild(i).gameObject);

                var scrimImg = rootPanel.GetComponent<UnityEngine.UI.Image>();
                if (scrimImg != null) scrimImg.color = new Color(0.025f, 0.055f, 0.08f, 0.86f);

                var cardGo = new GameObject("EndCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                // Neo và pivot đều ở giữa nên tọa độ (0, 0) của thẻ trùng tâm vùng Root.
                cardGo.transform.SetParent(rootPanel, false);
                var cardRt = (RectTransform)cardGo.transform;
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.anchoredPosition = Vector2.zero;
                cardRt.sizeDelta = new Vector2(670f, 556f);

                var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
                cardImg.sprite = modalSprite;
                cardImg.type = UnityEngine.UI.Image.Type.Sliced;
                cardImg.pixelsPerUnitMultiplier = 2.0f;
                cardImg.color = Color.white;

                // Hình kết quả đặt giữa phía trên.
                var emblemImg = CreateIcon(cardGo.transform, "Emblem", winEmblem,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(126f, 126f));

                // Huy hiệu kỷ lục nằm trong góc phải thẻ và chỉ bật khi có điểm mới cao nhất.
                var recordGo = CreateBox(cardGo.transform, "NewRecordBadge", whiteSprite,
                    new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(158f, 32f), new Color(0.88f, 0.65f, 0.16f, 0.98f));
                var recRt = (RectTransform)recordGo.transform;
                recRt.pivot = new Vector2(1f, 1f);
                CreateIcon(recordGo.transform, "TrophyIcon", LoadSprite("Assets/Art/Interface/Icons/IconTrophy.png"),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(22f, 22f));
                var recTxt = CreateText(recordGo.transform, "Text", "KỶ LỤC MỚI!", font, 14, FontStyle.Bold, TextDark, TextAnchor.MiddleLeft, false);
                var recTxtRt = recTxt.rectTransform;
                recTxtRt.anchorMin = new Vector2(0f, 0f); recTxtRt.anchorMax = new Vector2(1f, 1f);
                recTxtRt.offsetMin = new Vector2(36f, 0f); recTxtRt.offsetMax = new Vector2(-8f, 0f);
                recordGo.SetActive(false);

                // Tách tiêu đề, lời nhắn và vạch màu để thay đổi theo kết quả.
                var msgTxt = CreateText(cardGo.transform, "Message", "NHÀ SẠCH BONG!", font, 36, FontStyle.Bold, TextMint, TextAnchor.MiddleCenter, true);
                var msgRt = msgTxt.rectTransform;
                msgRt.anchorMin = new Vector2(0.5f, 1f); msgRt.anchorMax = new Vector2(0.5f, 1f); msgRt.pivot = new Vector2(0.5f, 1f);
                msgRt.anchoredPosition = new Vector2(0f, -150f); msgRt.sizeDelta = new Vector2(580f, 46f);

                var subTxt = CreateText(cardGo.transform, "Subtitle", "6 giờ sáng. Chủ vừa thức dậy. May mà mình dọn xong kịp.", font, 16, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter, false);
                var subRt = subTxt.rectTransform;
                subRt.anchorMin = new Vector2(0.5f, 1f); subRt.anchorMax = new Vector2(0.5f, 1f); subRt.pivot = new Vector2(0.5f, 1f);
                subRt.anchoredPosition = new Vector2(0f, -196f); subRt.sizeDelta = new Vector2(560f, 26f);

                var accentImg = CreateDivider(cardGo.transform, "HeaderAccent", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(320f, 3f), TextMint);

                // Bốn ô thống kê xếp thành hai hàng, mỗi hàng hai ô.
                var statTime = CreateStatCard(cardGo.transform, "StatTime", "THỜI GIAN", "00:00",
                    LoadSprite("Assets/Art/Interface/Icons/IconClock.png"), whiteSprite, font, new Vector2(-142f, -246f));
                var statKills = CreateStatCard(cardGo.transform, "StatKills", "RÁC ĐÃ DỌN", "0",
                    LoadSprite("Assets/Art/Interface/Icons/IconKills.png"), whiteSprite, font, new Vector2(142f, -246f));
                var statDust = CreateStatCard(cardGo.transform, "StatDust", "BỤI THU THẬP", "0 g",
                    LoadSprite("Assets/Art/Interface/Icons/IconDust.png"), whiteSprite, font, new Vector2(-142f, -318f));
                var statLevel = CreateStatCard(cardGo.transform, "StatLevel", "CẤP ĐỘ", "Cấp 1",
                    LoadSprite("Assets/Art/Interface/Icons/IconBattery.png"), whiteSprite, font, new Vector2(142f, -318f));

                // Tổng điểm có vùng riêng để phân biệt với các số liệu của lượt chơi.
                var scoreBox = CreateBox(cardGo.transform, "ScoreBanner", whiteSprite,
                    new Vector2(0.5f, 1f), new Vector2(0f, -392f), new Vector2(552f, 62f), new Color(0.06f, 0.17f, 0.21f, 0.96f));
                var scoreOutline = scoreBox.AddComponent<Outline>();
                scoreOutline.effectColor = new Color(0.95f, 0.76f, 0.26f, 0.55f);
                scoreOutline.effectDistance = new Vector2(1.5f, -1.5f);

                CreateIcon(scoreBox.transform, "TrophyIcon", LoadSprite("Assets/Art/Interface/Icons/IconTrophy.png"),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(36f, 36f));

                var scoreCap = CreateText(scoreBox.transform, "Label", "TỔNG ĐIỂM", font, 16, FontStyle.Bold, TextMuted, TextAnchor.MiddleLeft, false);
                var scRt = scoreCap.rectTransform;
                scRt.anchorMin = new Vector2(0f, 0.5f); scRt.anchorMax = new Vector2(0f, 0.5f); scRt.pivot = new Vector2(0f, 0.5f);
                scRt.anchoredPosition = new Vector2(66f, 0f); scRt.sizeDelta = new Vector2(180f, 32f);

                var statScore = CreateText(scoreBox.transform, "Value", "0", font, 32, FontStyle.Bold, GoldAccent, TextAnchor.MiddleRight, true);
                var svRt = statScore.rectTransform;
                svRt.anchorMin = new Vector2(1f, 0.5f); svRt.anchorMax = new Vector2(1f, 0.5f); svRt.pivot = new Vector2(1f, 0.5f);
                svRt.anchoredPosition = new Vector2(-20f, 0f); svRt.sizeDelta = new Vector2(260f, 44f);

                // Nhóm nút hành động ở cuối màn kết quả.
                CreateIconButton(cardGo.transform, "PlayAgainButton", "Chơi lại", playPlate,
                    LoadSprite("Assets/Art/Interface/Icons/IconRestart.png"), font, 21, TextDark, Color.white,
                    new Vector2(-142f, -220f), new Vector2(264f, 56f), endScreen.PlayAgain, 34f);

                CreateIconButton(cardGo.transform, "MenuButton", "Về menu chính", menuPlate,
                    LoadSprite("Assets/Art/Interface/Icons/IconHome.png"), font, 19, TextCream, Color.white,
                    new Vector2(142f, -220f), new Vector2(264f, 56f), endScreen.ReturnToMenu, 22f);

                // Lưu đúng đối tượng EndScreen cần điều khiển. root điều khiển cả màn, emblemImage là nơi
                // vẽ một trong hai sprite, các trường stat nhận Text chứa giá trị thay đổi sau mỗi ván.
                var so = new SerializedObject(endScreen);
                so.FindProperty("root").objectReferenceValue = rootPanel.gameObject;
                so.FindProperty("message").objectReferenceValue = msgTxt;
                so.FindProperty("subtitle").objectReferenceValue = subTxt;
                so.FindProperty("emblemImage").objectReferenceValue = emblemImg;
                so.FindProperty("winEmblem").objectReferenceValue = winEmblem;
                so.FindProperty("loseEmblem").objectReferenceValue = loseEmblem;
                so.FindProperty("headerAccent").objectReferenceValue = accentImg;
                so.FindProperty("newRecordBadge").objectReferenceValue = recordGo;
                so.FindProperty("statTime").objectReferenceValue = statTime;
                so.FindProperty("statKills").objectReferenceValue = statKills;
                so.FindProperty("statDust").objectReferenceValue = statDust;
                so.FindProperty("statLevel").objectReferenceValue = statLevel;
                so.FindProperty("statScore").objectReferenceValue = statScore;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Chỉnh trực tiếp MainMenuScreen.prefab.
        // Giữ các nút đang có và thay phần trang trí, hướng dẫn, bảng điểm.
        static void UpgradeMainMenu()
        {
            const string path = "Assets/Prefabs/UI/MainMenuScreen.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var menu = root.GetComponent<MainMenuScreen>();
                var font = LoadDefaultFont();

                var modalSprite = LoadSprite("Assets/Art/Interface/ModalFrame.png");
                var menuPlate = LoadSprite("Assets/Art/Interface/MenuPlate.png");
                var whiteSprite = LoadSprite("Assets/Art/Interface/WhiteSquare.png");

                // Phủ lớp màu mờ dần phía sau cột menu để chữ dễ đọc mà hình minh họa vẫn rõ.
                RemoveChildIfExists(root.transform, "LeftBackdrop");
                var scrimGo = new GameObject("LeftBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                scrimGo.transform.SetParent(root.transform, false);
                scrimGo.transform.SetSiblingIndex(1);  // Vẽ ngay trên ảnh nền.
                var sRt = (RectTransform)scrimGo.transform;
                sRt.anchorMin = new Vector2(0f, 0f);
                sRt.anchorMax = new Vector2(0.56f, 1f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;
                var sImg = scrimGo.GetComponent<UnityEngine.UI.Image>();
                sImg.sprite = LoadSprite("Assets/Art/Interface/LeftGradient.png");
                sImg.color = Color.white;
                sImg.raycastTarget = false;

                // Gắn viền chữ và thêm vạch nhấn dưới tiêu đề để chữ dễ đọc trên ảnh nền.
                var titleTf = root.transform.Find("Title") as RectTransform;
                if (titleTf != null)
                {
                    titleTf.anchoredPosition = new Vector2(-346f, 190f);
                    StyleText(titleTf.GetComponent<UnityEngine.UI.Text>(), 72, FontStyle.Bold, TextCream, true);
                }

                RemoveChildIfExists(root.transform, "TitleAccent");
                var accent = CreateDivider(root.transform, "TitleAccent", whiteSprite, new Vector2(0.5f, 0.5f), new Vector2(-462f, 94f), new Vector2(210f, 4f), TextMint);
                accent.transform.SetSiblingIndex(3);

                var premiseTf = root.transform.Find("Premise") as RectTransform;
                if (premiseTf != null)
                {
                    premiseTf.anchoredPosition = new Vector2(-346f, 64f);
                    premiseTf.sizeDelta = new Vector2(496f, 56f);
                    premiseTf.GetComponent<UnityEngine.UI.Text>().text = "Chủ vừa ngủ. Rác vừa thức.\nDọn cho xong trước 6 giờ sáng!";
                    StyleText(premiseTf.GetComponent<UnityEngine.UI.Text>(), 20, FontStyle.Bold, new Color(0.76f, 0.90f, 0.87f, 1f), true);
                }

                // Gắn biểu tượng và phản hồi khi bấm cho bốn nút chính.
                DecorateMenuButton(root.transform.Find("PlayButton"), LoadSprite("Assets/Art/Interface/Icons/IconPlay.png"), 26, TextDark, new Vector2(-373f, -12f), new Vector2(392f, 64f), 38f);
                DecorateMenuButton(root.transform.Find("InstructionsButton"), LoadSprite("Assets/Art/Interface/Icons/IconHelp.png"), 20, TextCream, new Vector2(-373f, -88f), new Vector2(392f, 52f), 28f);
                DecorateMenuButton(root.transform.Find("HighScoresButton"), LoadSprite("Assets/Art/Interface/Icons/IconTrophy.png"), 20, TextCream, new Vector2(-373f, -150f), new Vector2(392f, 52f), 28f);
                DecorateMenuButton(root.transform.Find("QuitButton"), LoadSprite("Assets/Art/Interface/Icons/IconQuit.png"), 20, TextCream, new Vector2(-373f, -212f), new Vector2(392f, 52f), 28f);

                var kbHelp = root.transform.Find("Keyboard Help") as RectTransform;
                if (kbHelp != null)
                {
                    kbHelp.anchoredPosition = new Vector2(-304f, -276f);
                    kbHelp.sizeDelta = new Vector2(526f, 28f);
                    var kbTxt = kbHelp.GetComponent<UnityEngine.UI.Text>();
                    kbTxt.text = "WASD: Di chuyển  ·  SPACE: Lướt  ·  E: Hút bụi  ·  ESC: Tạm dừng";
                    StyleText(kbTxt, 14, FontStyle.Bold, TextMuted, true);
                }

                // Bảng hướng dẫn và bảng điểm dùng chung kiểu khung cửa sổ.
                var instrPanel = root.transform.Find("InstructionsPanel");
                if (instrPanel != null)
                {
                    UpgradeMenuModal(instrPanel, "HƯỚNG DẪN CHƠI",
                        LoadSprite("Assets/Art/Interface/Icons/IconHelp.png"),
                        "•  WASD / Mũi tên: Điều khiển robot hút bụi di chuyển\n\n" +
                        "•  SPACE (Lướt): Lướt để né rác và đòn đánh của boss\n\n" +
                        "•  E (Hút bụi tăng cường): Hút bụi từ xa\n\n" +
                        "•  Gom bụi để nâng 6 trang bị tự động. Hạ boss để qua phòng.\n\n" +
                        "•  Pin yếu thì chạy về ụ sạc. Cạn pin là thua!\n\n" +
                        "•  ESC: Tạm dừng và điều chỉnh âm lượng",
                        modalSprite, menuPlate, whiteSprite, font, menu.CloseInstructions);
                }

                var hsPanel = root.transform.Find("HighScoresPanel");
                if (hsPanel != null)
                {
                    var scoreText = UpgradeMenuModal(hsPanel, "BẢNG ĐIỂM CAO",
                        LoadSprite("Assets/Art/Interface/Icons/IconTrophy.png"),
                        "Chưa có điểm nào.\nChơi một ván thử xem!",
                        modalSprite, menuPlate, whiteSprite, font, menu.CloseHighScores);

                    // Bảng điểm vừa được tạo lại nên phải nối highScoreText
                    // với Text mới để menu cập nhật dữ liệu khi mở.
                    var so = new SerializedObject(menu);
                    so.FindProperty("highScoreText").objectReferenceValue = scoreText;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // btnTf trỏ tới nút có sẵn. pos và size đặt bố cục nút,
        // iconX là khoảng cách từ mép trái đến biểu tượng.
        // Giữ lại Button và sự kiện bấm đã gắn trên nút.
        static void DecorateMenuButton(Transform btnTf, Sprite iconSprite, int fontSize, Color textColor, Vector2 pos, Vector2 size, float iconX = 28f)
        {
            if (btnTf == null) return;
            var rt = (RectTransform)btnTf;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            if (btnTf.GetComponent<UIButtonFeedback>() == null)
                btnTf.gameObject.AddComponent<UIButtonFeedback>();

            RemoveChildIfExists(btnTf, "Icon");
            CreateIcon(btnTf, "Icon", iconSprite,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(iconX, 0f), new Vector2(28f, 28f));

            var labelTf = btnTf.Find("Label") as RectTransform;
            if (labelTf != null)
            {
                labelTf.offsetMin = new Vector2(24f, 0f);
                labelTf.offsetMax = Vector2.zero;
                var txt = labelTf.GetComponent<UnityEngine.UI.Text>();
                if (txt != null)
                {
                    txt.fontSize = fontSize;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = textColor;
                }
            }
        }

        // Dựng lại nội dung trong panel. onClose xác định hàm đóng tương ứng của menu.
        // Trả về phần chữ bên trong để bên gọi cập nhật nội dung động như danh sách điểm cao.
        static UnityEngine.UI.Text UpgradeMenuModal(
            Transform panel, string titleText, Sprite headerIcon, string bodyText,
            Sprite modalSprite, Sprite menuPlate, Sprite whiteSprite, Font font, UnityEngine.Events.UnityAction onClose)
        {
            for (int i = panel.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(panel.GetChild(i).gameObject);

            var scrim = panel.GetComponent<UnityEngine.UI.Image>();
            if (scrim != null) scrim.color = ScrimBg;

            var cardGo = new GameObject("ModalCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            cardGo.transform.SetParent(panel, false);
            var cardRt = (RectTransform)cardGo.transform;
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(720f, 470f);

            var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
            cardImg.sprite = modalSprite;
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 2.0f;
            cardImg.color = Color.white;

            CreateIcon(cardGo.transform, "HeaderIcon", headerIcon,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-154f, -34f), new Vector2(36f, 36f));

            var title = CreateText(cardGo.transform, "Title", titleText, font, 28, FontStyle.Bold, TextMint, TextAnchor.MiddleCenter, true);
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0.5f, 1f); tRt.anchorMax = new Vector2(0.5f, 1f); tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(18f, -34f); tRt.sizeDelta = new Vector2(320f, 40f);

            CreateDivider(cardGo.transform, "Divider", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(610f, 2f), new Color(0.59f, 0.98f, 0.83f, 0.30f));

            var bodyBox = CreateBox(cardGo.transform, "BodyBox", whiteSprite, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(616f, 266f), InsetBg);
            var contentTxt = CreateText(bodyBox.transform, "Content", bodyText, font, 19, FontStyle.Normal, TextCream, TextAnchor.MiddleLeft, false);
            contentTxt.lineSpacing = 1.15f;
            Stretch(contentTxt.rectTransform, new Vector2(26f, 16f), new Vector2(-26f, -16f));

            CreateIconButton(cardGo.transform, "CloseButton", "Đóng", menuPlate,
                LoadSprite("Assets/Art/Interface/Icons/IconHome.png"), font, 20, TextCream, Color.white,
                new Vector2(0f, -182f), new Vector2(220f, 52f), onClose);

            return contentTxt;
        }

        // caption là nhãn cố định, value là nội dung mẫu.
        // Trả về Text của giá trị để EndScreen đổi số liệu mà vẫn giữ nguyên nhãn.
        static UnityEngine.UI.Text CreateStatCard(
            Transform parent, string name, string caption, string value, Sprite icon, Sprite whiteSprite, Font font, Vector2 pos)
        {
            var box = CreateBox(parent, name, whiteSprite, new Vector2(0.5f, 1f), pos, new Vector2(268f, 60f), InsetBg);

            CreateIcon(box.transform, "Icon", icon,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(34f, 34f));

            var cap = CreateText(box.transform, "Caption", caption, font, 11, FontStyle.Bold, TextMuted, TextAnchor.MiddleLeft, false);
            var capRt = cap.rectTransform;
            capRt.anchorMin = new Vector2(0f, 1f); capRt.anchorMax = new Vector2(1f, 1f); capRt.pivot = new Vector2(0f, 1f);
            capRt.offsetMin = new Vector2(58f, -24f); capRt.offsetMax = new Vector2(-10f, -6f);

            var val = CreateText(box.transform, "Value", value, font, 22, FontStyle.Bold, TextCream, TextAnchor.MiddleLeft, true);
            var valRt = val.rectTransform;
            valRt.anchorMin = new Vector2(0f, 0f); valRt.anchorMax = new Vector2(1f, 0f); valRt.pivot = new Vector2(0f, 0f);
            valRt.offsetMin = new Vector2(58f, 6f); valRt.offsetMax = new Vector2(-10f, 34f);

            return val;
        }

        // Tạo nút có biểu tượng và nhãn. Các trạng thái rê chuột, nhấn và chọn có màu riêng.
        static UnityEngine.UI.Button CreateIconButton(
            Transform parent, string name, string label, Sprite bgSprite, Sprite iconSprite, Font font,
            int fontSize, Color textColor, Color bgTint, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, float iconX = 22f)
        {
            // bgSprite và bgTint tạo nền nút. iconSprite là ảnh con.
            // onClick nhận hàm cần gọi khi bấm, iconX canh khoảng cách từ biểu tượng tới cạnh trái.
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UIButtonFeedback));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = bgSprite;
            bg.color = bgTint;
            bg.raycastTarget = true;

            var btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            // ColorBlock là kiểu giá trị.
            // Sửa các màu trên bản sao rồi gán lại cho btn.colors để nút nhận thay đổi.
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.selectedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            btn.colors = colors;
            // Lưu sự kiện On Click trên prefab để giữ được hành động cả khi đóng rồi mở lại scene.
            if (onClick != null) UnityEventTools.AddVoidPersistentListener(btn.onClick, onClick);

            CreateIcon(go.transform, "Icon", iconSprite,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(iconX, 0f), new Vector2(26f, 26f));

            var txt = CreateText(go.transform, "Label", label, font, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter, false);
            Stretch(txt.rectTransform, new Vector2(24f, 0f), new Vector2(-8f, 0f));

            return btn;
        }

        // Tách thanh âm lượng thành nền cố định, phần đã tô và tay kéo.
        // pos tính từ neo bên trái, size quy định kích thước vùng điều khiển.
        static UnityEngine.UI.Slider CreateStyledSlider(Transform parent, Sprite whiteSprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Volume slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size.x, 22f);

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bgGo.transform.SetParent(go.transform, false);
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = new Vector2(0f, 0.5f); bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 8f);
            var bgImg = bgGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = whiteSprite;
            bgImg.color = new Color(0.16f, 0.28f, 0.31f, 1f);
            bgImg.raycastTarget = false;

            // Fill Area quy định vùng có thể tô.
            // Slider sẽ thay đổi độ rộng của Fill nằm bên trong theo giá trị.
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = new Vector2(0f, 0.5f); faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.sizeDelta = new Vector2(-12f, 8f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            Stretch((RectTransform)fillGo.transform, Vector2.zero, Vector2.zero);
            var fillImg = fillGo.GetComponent<UnityEngine.UI.Image>();
            fillImg.sprite = whiteSprite;
            fillImg.color = TextMint;
            fillImg.raycastTarget = false;

            // Handle Slide Area giới hạn hành trình của tay kéo.
            // hRt giữ vị trí, hImg nhận hiệu ứng khi thao tác.
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            Stretch((RectTransform)handleArea.transform, new Vector2(7f, 0f), new Vector2(-7f, 0f));

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            var hRt = (RectTransform)handleGo.transform;
            hRt.sizeDelta = new Vector2(14f, 0f);
            var hImg = handleGo.GetComponent<UnityEngine.UI.Image>();
            hImg.sprite = whiteSprite;
            hImg.color = TextCream;
            var hOut = handleGo.AddComponent<Outline>();
            hOut.effectColor = OutlineDark;
            hOut.effectDistance = new Vector2(1.5f, -1.5f);

            // Gán hai RectTransform để Slider tự dịch tay kéo và cập nhật vùng tô.
            // Giá trị 1 là âm lượng tối đa trước khi GameplayOverlay nạp mức đã lưu.
            var slider = go.GetComponent<UnityEngine.UI.Slider>();
            slider.fillRect = (RectTransform)fillGo.transform;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        // Hàm dùng chung để đặt khung nền theo neo, vị trí tương đối và kích thước trong Canvas.
        static GameObject CreateBox(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            // Lấy mép trên làm mốc dọc. Khi tăng chiều cao, hộp mở rộng xuống dưới từ vị trí pos.
            rt.pivot = new Vector2(anchor.x, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        // Vạch màu chỉ để trang trí.
        // Trả về Image để bên gọi có thể đổi màu, ví dụ theo kết quả thắng hoặc thua.
        static UnityEngine.UI.Image CreateDivider(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        // anchorMin và anchorMax là hai điểm neo trong khung cha, pivot là điểm mốc trên chính hình.
        // pos cho độ lệch từ neo đến mốc đó. size là kích thước khi hai neo trùng nhau.
        static UnityEngine.UI.Image CreateIcon(
            Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            // Giữ đúng tỉ lệ ảnh và để đối tượng cha nhận thao tác, tránh icon che vùng bấm của Button.
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        // Tạo nhãn uGUI. align canh chữ trong khung, outline bật viền.
        // Hàm gọi tự đặt vị trí trên rectTransform.
        static UnityEngine.UI.Text CreateText(
            Transform parent, string name, string text, Font font, int size, FontStyle style, Color color, TextAnchor align, bool outline)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<UnityEngine.UI.Text>();
            txt.font = font;
            txt.text = text;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            // Chữ dài được phép xuống dòng và vẽ vượt chiều cao, nên cần chừa đủ khoảng trống dưới nhãn.
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            if (outline) AddOutline(go);
            return txt;
        }

        // Định dạng nhãn đã có và chỉ thêm Outline khi còn thiếu để chạy lệnh nhiều lần không chồng viền.
        static void StyleText(UnityEngine.UI.Text txt, int size, FontStyle style, Color color, bool outline)
        {
            if (txt == null) return;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            if (outline && txt.GetComponent<Outline>() == null) AddOutline(txt.gameObject);
        }

        // effectDistance là độ lệch dùng để tạo viền theo hai trục. Màu sẫm giúp chữ sáng nổi trên nền.
        static void AddOutline(GameObject go)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = OutlineDark;
            o.effectDistance = new Vector2(1.4f, -1.4f);
        }

        // Kéo neo từ góc dưới trái tới góc trên phải của cha. offsetMin chỉnh mép trái và dưới,
        // offsetMax chỉnh mép phải và trên. Ví dụ offsetMax.x = -8 chừa 8 đơn vị ở bên phải.
        static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        // Tìm con theo tên và xóa ngay trên bản prefab đang chỉnh trong Editor trước khi tạo phần thay thế.
        static void RemoveChildIfExists(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
        }

        // Nạp Sprite theo đường dẫn.
        // Nếu thiếu hoặc nhập sai kiểu, báo lỗi kèm đường dẫn để xác định đúng file.
        static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new InvalidOperationException("Missing sprite: " + path);
            return s;
        }

        // Dùng font có sẵn của Unity cho các nhãn UnityEngine.UI.Text.
        static Font LoadDefaultFont()
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
#endif

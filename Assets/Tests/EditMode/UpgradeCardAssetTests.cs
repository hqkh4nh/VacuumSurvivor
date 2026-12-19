using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VacuumSurvivor;

// Kiểm tra những lỗi nhìn thấy trực tiếp trên thẻ nâng cấp bằng dữ liệu ảnh và bố cục của prefab.
public class UpgradeCardAssetTests
{
    // Đọc điểm ảnh trong nền thẻ để bắt lỗi phần giữa bị trong suốt hoặc tối.
    [TestCase("CardFrame")]
    public void Card_PNG_has_an_opaque_light_center(string name)
    {
        // Kích thước 2 × 2 chỉ dùng khi tạo texture tạm.
        // LoadImage đổi sang kích thước thật khi đọc byte của PNG.
        var texture = new Texture2D(2, 2);
        try
        {
            Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes("Assets/Art/Interface/UpgradePanel/" + name + ".png")), Is.True);
            // Hai chỉ số từ 5 đến 15 chia cho 20 tạo lưới 11 × 11 điểm ở vùng 25% đến 75% mỗi chiều.
            // Bỏ qua mép bo tròn. Mỗi điểm mẫu phải đục ít nhất 98% và có độ sáng lớn hơn 0,6.
            for (int y = 5; y <= 15; y++)
            for (int x = 5; x <= 15; x++)
            {
                Color pixel = texture.GetPixel(texture.width * x / 20, texture.height * y / 20);
                Assert.That(pixel.a, Is.GreaterThanOrEqualTo(0.98f), name + " contains a transparent interior pixel");
                Assert.That(pixel.grayscale, Is.GreaterThan(0.6f), name + " contains a dark interior stain");
            }
        }
        finally { Object.DestroyImmediate(texture); }
    }

    // Kiểm tra khoảng cách giữa thẻ và lớp nền vì ảnh đúng vẫn có thể bị UI khác che.
    [Test]
    public void Upgrade_cards_have_a_small_gap_and_no_concealing_background_layers()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelUpPanel.prefab");
        var buttons = new SerializedObject(prefab.GetComponent<LevelUpPanel>()).FindProperty("buttons");
        // previous lưu khung thẻ ngay trước đó.
        // Thẻ đầu chưa có hàng xóm bên trái nên bỏ qua phép tính khoảng hở.
        RectTransform previous = null;
        for (int i = 0; i < 3; i++)
        {
            var card = (Component)buttons.GetArrayElementAtIndex(i).objectReferenceValue;
            var rect = card.GetComponent<RectTransform>();
            if (previous != null)
            {
                // Khoảng hở bằng khoảng cách hai tâm trừ tổng hai nửa chiều rộng.
                // Từ 0 đến 10 đơn vị Canvas nghĩa là không chồng thẻ và không cách quá xa.
                float gap = rect.anchoredPosition.x - previous.anchoredPosition.x - (previous.sizeDelta.x + rect.sizeDelta.x) * 0.5f;
                Assert.That(gap, Is.InRange(0f, 10f));
            }
            // Tìm theo tên để phát hiện hai lớp nền cũ có thể che phần giữa của ảnh thẻ.
            Assert.That(card.transform.Find("Visual/Opaque backing"), Is.Null);
            Assert.That(card.transform.Find("Visual/Card fill"), Is.Null);
            previous = rect;
        }
    }
    // Rê chuột phải làm hiện viền vàng quanh thẻ và giữ nguyên phần nền bên trong.
    [Test]
    public void Hover_uses_an_authored_gold_border_around_the_same_filled_card()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelUpPanel.prefab");
        var buttons = new SerializedObject(prefab.GetComponent<LevelUpPanel>()).FindProperty("buttons");
        for (int i = 0; i < 3; i++)
        {
            var card = (Component)buttons.GetArrayElementAtIndex(i).objectReferenceValue;
            // Lần theo highlightBorder từ component xử lý tương tác đến đối tượng viền thật.
            // Viền phải ẩn trước khi rê chuột.
            var feedback = card.GetComponent<UpgradeCardFeedback>();
            var property = new SerializedObject(feedback).FindProperty("highlightBorder");
            Assert.That(property, Is.Not.Null);
            var border = property.objectReferenceValue as GameObject;
            Assert.That(border, Is.Not.Null);
            Assert.That(border.activeSelf, Is.False);
            // Kiểm tra cấu hình tài nguyên cho hiệu ứng.
            // Tránh Mask cắt cứng theo stencil vì dễ lộ các điểm mờ ở mép PNG.
            Assert.That(border.GetComponent("Mask"), Is.Null, "A hard stencil exposes PNG alpha specks");
            var fill = border.transform.Find("Gold").GetComponent("Image");
            // Material quyết định shader xử lý alpha của viền.
            // ShaderUtil kiểm tra Unity có báo lỗi biên dịch hay không.
            var material = new SerializedObject(fill).FindProperty("m_Material").objectReferenceValue as Material;
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo("VacuumSurvivor/UIAlphaTint"));
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
            // Màu vàng do Image cung cấp. Kiểm tra kênh đỏ và lục cao,
            // lam thấp để phát hiện trường hợp mất màu khi đổi ảnh.
            Color color = new SerializedObject(fill).FindProperty("m_Color").colorValue;
            Assert.That(color.r, Is.GreaterThanOrEqualTo(0.95f));
            Assert.That(color.g, Is.GreaterThanOrEqualTo(0.7f));
            Assert.That(color.b, Is.LessThanOrEqualTo(0.25f));
        }
    }

}

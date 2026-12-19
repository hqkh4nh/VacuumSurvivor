// Tô màu theo hình dạng PNG của giao diện. Độ trong suốt của ảnh xác định vùng hiện màu.
Shader "VacuumSurvivor/UIAlphaTint"
{
    // HoverGold.mat dùng shader này cho viền thẻ.
    // Sprite cung cấp hình dáng, màu của Image và _Color quyết định sắc viền.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}  // Canvas gán texture của sprite cho từng lần vẽ.
        _Color ("Tint", Color) = (1,1,1,1)  // Trắng giữ nguyên màu đỉnh do Image gửi xuống.
        // Mask của uGUI dùng bộ đệm stencil để giới hạn vùng vẽ. _StencilComp chọn phép so sánh với _Stencil,
        // _StencilOp quy định thao tác khi đạt. Hai mặt nạ 255 cho phép đọc hoặc ghi đủ 8 bit stencil.
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15  // Giá trị 15 bật ghi cả bốn kênh đỏ, lục, lam và alpha.
        // Bật biến thể loại hẳn các điểm ảnh có độ đục gần bằng 0.
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        // Vẽ cả hai mặt, bỏ chiếu sáng và không ghi độ sâu. Canvas quyết định cách kiểm tra độ sâu qua ZTest.
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        // Trộn màu viền theo alpha. Phần nền có trọng số 1 − alpha nên lỗ trong suốt vẫn thấy được nền.
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // Unity chọn biến thể phù hợp nếu UI cần cắt theo hình chữ nhật,
            // loại pixel trong suốt hoặc cả hai.
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            // Input nhận tọa độ đỉnh, màu Image và tọa độ lấy mẫu ảnh (UV).
            // Output chuyển các giá trị sang frag.
            // SV_POSITION phục vụ vẽ lên màn hình. position giữ tọa độ gốc để so với _ClipRect.
            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 position : TEXCOORD1; };
            sampler2D _MainTex;  // Ảnh dùng để lấy độ đục của hình viền.
            fixed4 _Color, _TextureSampleAdd;  // _TextureSampleAdd là phần bù Unity cộng vào mẫu texture.
            float4 _ClipRect;  // Hai góc của vùng cắt, theo thứ tự xMin, yMin, xMax, yMax.
            // vert xử lý từng đỉnh. UnityObjectToClipPos chuyển vị trí đỉnh sang hệ tọa độ dùng để chiếu hình.
            Output vert(Input v)
            {
                Output o; o.position = v.vertex; o.vertex = UnityObjectToClipPos(v.vertex);
                // Nhân màu của Image với màu material, gồm cả alpha. GPU nội suy màu và UV giữa các đỉnh.
                o.uv = v.uv; o.color = v.color * _Color; return o;
            }
            // frag chạy cho từng điểm ảnh cần vẽ. Chỉ đọc kênh alpha của ảnh, giữ RGB từ màu đã tính ở vert.
            fixed4 frag(Output i) : SV_Target
            {
                fixed alpha = (tex2D(_MainTex, i.uv) + _TextureSampleAdd).a;
                // smoothstep trả 0 khi alpha ≤ 0,3 và 1 khi alpha ≥ 0,7. Trong khoảng giữa,
                // độ đục tăng dần để làm mềm mép viền. Ví dụ alpha 0,5 sẽ giữ một nửa độ đục của màu đầu vào.
                fixed4 color = fixed4(i.color.rgb, i.color.a * smoothstep(0.3, 0.7, alpha));
                // Khi bật cắt theo hình chữ nhật, giảm alpha bên ngoài vùng mà Canvas cho phép hiển thị.
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.position.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                // clip loại điểm ảnh nếu đối số âm, ở đây tương đương alpha cuối cùng nhỏ hơn 0,001.
                clip(color.a - 0.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}

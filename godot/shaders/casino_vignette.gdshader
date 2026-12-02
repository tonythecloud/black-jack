shader_type canvas_item;

uniform float vignette_intensity : hint_range(0.0, 1.0) = 0.58;
uniform float vignette_softness : hint_range(0.1, 1.0) = 0.62;
uniform vec4 warm_lamp_tint : source_color = vec4(1.0, 0.92, 0.72, 0.08);
uniform vec2 lamp_center = vec2(0.5, 0.30);
uniform float base_dim : hint_range(0.0, 0.9) = 0.0;

void fragment() {
    vec2 uv = UV;
    float dist = distance(uv, lamp_center);
    float vignette = smoothstep(0.32, 0.32 + vignette_softness, dist);

    vec3 lamp = warm_lamp_tint.rgb * (1.0 - smoothstep(0.0, 0.55, dist));
    float dark_alpha = clamp(base_dim + vignette * vignette_intensity, 0.0, 0.92);

    COLOR = vec4(lamp * (1.0 - vignette), dark_alpha + warm_lamp_tint.a * (1.0 - vignette));
}

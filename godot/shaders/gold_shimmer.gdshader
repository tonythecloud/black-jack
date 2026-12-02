shader_type canvas_item;

uniform float speed : hint_range(0.05, 3.0) = 0.45;
uniform float band_width : hint_range(0.02, 0.4) = 0.12;
uniform vec4 shine_color : source_color = vec4(1.0, 0.98, 0.86, 1.0);
uniform float shine_strength : hint_range(0.0, 1.0) = 0.65;

void fragment() {
    vec4 tex = texture(TEXTURE, UV) * COLOR;
    float sweep = fract(TIME * speed) * 2.6 - 0.8;
    float diag = UV.x + UV.y * 0.35;
    float shine = smoothstep(sweep - band_width, sweep, diag)
                - smoothstep(sweep, sweep + band_width, diag);
    tex.rgb = mix(tex.rgb, shine_color.rgb, shine * shine_strength);
    COLOR = tex;
}

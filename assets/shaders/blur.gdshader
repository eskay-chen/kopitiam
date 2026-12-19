// Heavy box blur for a "mystery reward" icon. Amount is in UV units of the texture.
shader_type canvas_item;

uniform float amount = 0.12;
uniform vec4 tint : source_color = vec4(1.0);

void fragment() {
	vec4 sum = vec4(0.0);
	float step_size = amount / 3.0;
	for (int x = -3; x <= 3; x++) {
		for (int y = -3; y <= 3; y++) {
			sum += texture(TEXTURE, UV + vec2(float(x), float(y)) * step_size);
		}
	}
	COLOR = sum / 49.0 * tint;
}

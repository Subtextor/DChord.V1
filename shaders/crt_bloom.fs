#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;
uniform float time;

out vec4 finalColor;

vec2 curveUV(vec2 uv) {
    uv = uv * 2.0 - 1.0;
    vec2 offset = abs(uv.yx) / vec2(6.0, 4.0);
    uv = uv + uv * offset * offset;
    uv = uv * 0.5 + 0.5;
    return uv;
}

void main() {
    vec2 uv = curveUV(fragTexCoord);

    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) {
        finalColor = vec4(0.0);
        return;
    }

    vec4 baseColor = texture(texture0, uv);

    // --- МЯГКИЙ BLOOM (только яркие пиксели) ---
    vec4 bloom = vec4(0.0);
    vec2 texel = 1.0 / resolution;

    for (int x = -2; x <= 2; x += 2) {
        for (int y = -2; y <= 2; y += 2) {
            vec2 off = vec2(float(x), float(y)) * texel * 3.0;
            vec4 s = texture(texture0, uv + off);
            float b = dot(s.rgb, vec3(0.2126, 0.7152, 0.0722));
            if (b > 0.45) bloom += s;
        }
    }
    for (int x = -2; x <= 2; x += 2) {
        for (int y = -2; y <= 2; y += 2) {
            vec2 off = vec2(float(x), float(y)) * texel * 8.0;
            vec4 s = texture(texture0, uv + off);
            float b = dot(s.rgb, vec3(0.2126, 0.7152, 0.0722));
            if (b > 0.45) bloom += s;
        }
    }

    bloom /= 18.0;
    float bloomIntensity = 1.25;

    vec3 color = baseColor.rgb + bloom.rgb * bloomIntensity;
    float alpha = clamp(baseColor.a + bloom.a * bloomIntensity * 0.7, 0.0, 1.0);

    // --- CRT СКАНЛАЙНЫ (0.5 цикла на пиксель = без радуги) ---
    float scanline = sin(uv.y * resolution.y * 0.5 - time * 5.0) * 0.5 + 0.5;
    scanline = mix(0.82, 1.0, scanline);
    color *= mix(1.0, scanline, alpha);

    // Лёгкое мерцание
    float flicker = 0.99 + 0.01 * sin(time * 30.0);
    color *= flicker;

    finalColor = vec4(color, alpha) * fragColor;
}


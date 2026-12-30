#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform float time;

out vec4 finalColor;

void main() {
    vec2 uv = fragTexCoord;
    
    // Легкий сдвиг цветов (хроматическая аберрация)
    float shift = 0.002 * sin(time * 2.0);
    float r = texture(texture0, uv + vec2(shift, 0.0)).r;
    float g = texture(texture0, uv).g;
    float b = texture(texture0, uv - vec2(shift, 0.0)).b;
    float a = texture(texture0, uv).a; // Сохраняем прозрачность окна!

    vec3 color = vec3(r, g, b);

    // Легкое затемнение по краям (виньетка)
    vec2 dist = uv - 0.5;
    float vignette = 1.0 - dot(dist, dist) * 0.5;
    color *= vignette;

    finalColor = vec4(color, a) * fragColor;
}

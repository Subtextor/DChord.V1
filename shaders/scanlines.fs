#version 330

in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
uniform vec2 resolution;
uniform float time;

out vec4 finalColor;

void main() {
    vec4 t = texture(texture0, fragTexCoord);

    float scan = sin(fragTexCoord.y * resolution.y * 1.5) * 0.5 + 0.5;
    scan = mix(0.72, 1.0, scan);

    // лёгкое мерцание кинескопа
    float flicker = 0.985 + 0.015 * sin(time * 30.0);

    vec3 c = t.rgb * scan * flicker;
    finalColor = vec4(c, t.a) * fragColor;
}
#version 330

in vec2 fragTexCoord;
in vec4 fragColor;
uniform sampler2D texture0;
uniform vec2 resolution;
uniform float time;

out vec4 finalColor;

void main() {
    vec2 dir = fragTexCoord - vec2(0.5);
    float offset = 0.004;

    float r = texture(texture0, fragTexCoord + dir * offset).r;
    float g = texture(texture0, fragTexCoord).g;
    float b = texture(texture0, fragTexCoord - dir * offset).b;
    float a = texture(texture0, fragTexCoord).a;

    finalColor = vec4(r, g, b, a) * fragColor;
}
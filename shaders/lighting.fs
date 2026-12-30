#version 330

in vec3 fragNormal;
in vec4 fragColor;
in vec3 fragWorldPos;
in vec2 fragTexCoord;

uniform sampler2D texture0;
uniform vec4 colDiffuse;
uniform vec3 uEmissive;
uniform vec3 uViewPos;

// Точечные источники: 0 = яблоко, 1 = нота
uniform vec3  uLightPos0;
uniform vec3  uLightColor0;
uniform float uLightRadius0;

uniform vec3  uLightPos1;
uniform vec3  uLightColor1;
uniform float uLightRadius1;

// Пол / глянец
uniform float uFloorMode;
uniform float uFloorGloss;
uniform float uReflectStrength;
uniform vec2  uGridSize;
uniform float uBeatPulse;
uniform mat4  uReflectVP;

out vec4 finalColor;

vec3 safeNormalize(vec3 v, vec3 fallback) {
    float l = length(v);
    return (l > 1e-5) ? (v / l) : fallback;
}

vec3 pointLightDiffuse(vec3 worldPos, vec3 N, vec3 lightPos, vec3 lightColor, float radius, out float outAtten) {
    vec3 L = lightPos - worldPos;
    float d = length(L);
    float atten = max(0.0, 1.0 - d / max(radius, 0.0001));
    atten = atten * atten;
    outAtten = atten;
    if (atten <= 0.0 || d < 1e-5) return vec3(0.0);
    float ndl = max(dot(N, safeNormalize(L, N)), 0.0);
    return lightColor * atten * (0.25 + 0.75 * ndl);
}

vec3 pointLightSpecular(vec3 worldPos, vec3 N, vec3 V, vec3 lightPos, vec3 lightColor, float radius, float gloss) {
    vec3 L = lightPos - worldPos;
    float d = length(L);
    float atten = max(0.0, 1.0 - d / max(radius, 0.0001));
    atten = atten * atten;
    if (atten <= 0.0 || d < 1e-5) return vec3(0.0);

    vec3 H = safeNormalize(safeNormalize(L, N) + V, N);
    float ndh = max(dot(N, H), 0.0);

    float sharpPow = mix(80.0, 320.0, gloss);
    float softPow  = mix(16.0, 48.0, gloss);

    float sharp = pow(ndh, sharpPow) * mix(1.5, 4.5, gloss);
    float soft  = pow(ndh, softPow) * 0.45;

    return lightColor * atten * (sharp + soft);
}

void main() {
    vec3 N = safeNormalize(fragNormal, vec3(0.0, 1.0, 0.0));
    vec3 V = safeNormalize(uViewPos - fragWorldPos, N);

    // ============================================================
    //  ГЛЯНЦЕВЫЙ ПОЛ
    // ============================================================
    if (uFloorMode > 0.5) {
        vec3 baseCol = vec3(0.008, 0.011, 0.018);

        float atten0 = 0.0, atten1 = 0.0;
        vec3 pointDiff = vec3(0.0);
        pointDiff += pointLightDiffuse(fragWorldPos, N, uLightPos0, uLightColor0, uLightRadius0, atten0);
        pointDiff += pointLightDiffuse(fragWorldPos, N, uLightPos1, uLightColor1, uLightRadius1, atten1);

        vec3 spec = vec3(0.0);
        spec += pointLightSpecular(fragWorldPos, N, V, uLightPos0, uLightColor0, uLightRadius0, uFloorGloss);
        spec += pointLightSpecular(fragWorldPos, N, V, uLightPos1, uLightColor1, uLightRadius1, uFloorGloss);

        // Верхний тёплый блик
        vec3 Ldir = normalize(vec3(0.25, 1.0, 0.35));
        vec3 Hdir = safeNormalize(Ldir + V, N);
        float ndhDir = max(dot(N, Hdir), 0.0);
        spec += vec3(1.0, 0.88, 0.72) * pow(ndhDir, 180.0) * 1.15;

        // --- Планарное отражение из texture0 ---
        vec4 clip = uReflectVP * vec4(fragWorldPos, 1.0);
        float validW = step(0.0001, clip.w);
        vec2 refUV = (clip.xy / max(clip.w, 0.0001)) * 0.5 + 0.5;

        float inBounds = step(0.0, refUV.x) * step(refUV.x, 1.0)
                       * step(0.0, refUV.y) * step(refUV.y, 1.0)
                       * validW;
        refUV = clamp(refUV, 0.001, 0.999);

        vec2 px = vec2(0.0018);
        vec3 refl = texture(texture0, refUV).rgb * 0.40;
        refl += texture(texture0, refUV + vec2( px.x,  px.y)).rgb * 0.15;
        refl += texture(texture0, refUV + vec2(-px.x,  px.y)).rgb * 0.15;
        refl += texture(texture0, refUV + vec2( px.x, -px.y)).rgb * 0.15;
        refl += texture(texture0, refUV + vec2(-px.x, -px.y)).rgb * 0.15;
        refl *= inBounds;

        // Френель (clamp защищает от NaN при NdotV > 1.0)
        float NdotV = clamp(dot(N, V), 0.0, 1.0);
        float fresnel = 0.10 + 0.90 * pow(1.0 - NdotV, 4.2);
        float reflFactor = mix(0.30, 1.0, fresnel) * uReflectStrength;

        // Процедурное студийное окружение
        vec3 R = reflect(-V, N);
        float horizon = smoothstep(-0.15, 0.75, R.y);
        vec3 envCol = mix(vec3(0.015, 0.020, 0.035), vec3(0.18, 0.26, 0.40), horizon);

        float a1 = (R.x - 0.35) * 4.5;
        float b1 = (R.z + 0.20) * 3.0;
        float stripA = exp(-a1 * a1) * exp(-b1 * b1);

        float a2 = (R.x + 0.45) * 5.0;
        float b2 = (R.z - 0.15) * 2.5;
        float stripB = exp(-a2 * a2) * exp(-b2 * b2);

        envCol += vec3(0.75, 0.86, 1.0) * (stripA * 0.55 + stripB * 0.42);

        // Процедурная сетка
        vec2 g = fragTexCoord * uGridSize;
        vec2 fw = fwidth(g);
        vec2 gridDist = abs(fract(g - 0.5) - 0.5) / max(fw, vec2(0.0001));
        float line = clamp(1.25 - min(gridDist.x, gridDist.y), 0.0, 1.0);

        float pulse = 0.65 + 0.35 * uBeatPulse;
        vec3 gridCol = vec3(0.18, 0.46, 0.76) * pulse * line;
        gridCol += (pointDiff * 1.2 + vec3(0.10, 0.14, 0.20)) * line;

        vec3 color = baseCol;
        color += pointDiff * 0.28;
        color += gridCol * 0.58;
        color += envCol * reflFactor * 0.65;
        color += refl * reflFactor * 1.20;
        color += spec;

        finalColor = vec4(color, 1.0);
        return;
    }

    // ============================================================
    //  ОБЫЧНЫЕ ОБЪЕКТЫ
    // ============================================================
    vec4 baseColor = fragColor * colDiffuse;

    vec3 lightDir = normalize(vec3(0.25, 1.0, 0.35));
    vec3 warmLightColor = vec3(1.5, 1.15, 0.75);
    vec3 ambientColor = vec3(0.18, 0.16, 0.24);

    float diff = max(dot(N, lightDir), 0.0);
    vec3 lighting = ambientColor + warmLightColor * diff;

    float dummy0 = 0.0, dummy1 = 0.0;
    vec3 pointLights = vec3(0.0);
    pointLights += pointLightDiffuse(fragWorldPos, N, uLightPos0, uLightColor0, uLightRadius0, dummy0);
    pointLights += pointLightDiffuse(fragWorldPos, N, uLightPos1, uLightColor1, uLightRadius1, dummy1);

    vec3 objSpec = vec3(0.0);
    objSpec += pointLightSpecular(fragWorldPos, N, V, uLightPos0, uLightColor0, uLightRadius0, 0.4) * 0.35;
    objSpec += pointLightSpecular(fragWorldPos, N, V, uLightPos1, uLightColor1, uLightRadius1, 0.4) * 0.35;

    vec3 rgb = baseColor.rgb * lighting + pointLights + objSpec + uEmissive;
    finalColor = vec4(rgb, baseColor.a);
}
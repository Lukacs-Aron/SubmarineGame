#version 330 core

uniform vec3 uLightColor;
uniform vec3 uLightPosition;
uniform vec3 uViewPos;
uniform float uShininess;

uniform sampler2D uTexture;
uniform int isSkybox;
uniform int hasTexture;

uniform vec3 uFogColor;
uniform float uFogDensity;

in vec4 outCol;
in vec3 outNormal;
in vec3 outWorldPosition;
in vec2 outTexCoord;

out vec4 FragColor;

void main()
{
    if (isSkybox == 1)
    {
        FragColor = texture(uTexture, outTexCoord);
        return;
    }

    vec4 baseColor = (hasTexture == 1) ? texture(uTexture, outTexCoord) : outCol;

    float ambientStrength = 0.25;
    vec3 ambient = ambientStrength * uLightColor;

    vec3 norm = normalize(outNormal);
    vec3 lightDir = normalize(uLightPosition - outWorldPosition);
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = diff * uLightColor;

    float specularStrength = 0.4;
    vec3 viewDir = normalize(uViewPos - outWorldPosition);
    vec3 reflectDir = reflect(-lightDir, norm);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), max(uShininess, 1.0));
    vec3 specular = specularStrength * spec * uLightColor;

    vec3 litColor = (ambient + diffuse + specular) * baseColor.rgb;

    if (uFogDensity > 0.0)
    {
        float dist = length(uViewPos - outWorldPosition);
        float fogFactor = exp(-pow(dist * uFogDensity, 2.0));
        fogFactor = clamp(fogFactor, 0.0, 1.0);
        litColor = mix(uFogColor, litColor, fogFactor);
    }

    FragColor = vec4(litColor, baseColor.a);
}
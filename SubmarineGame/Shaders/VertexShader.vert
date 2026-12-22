#version 330 core

layout (location = 0) in vec3 vPos;
layout (location = 1) in vec4 vCol;
layout (location = 2) in vec3 vNorm;
layout (location = 3) in vec2 vTexCoord;

uniform mat4 uModel;
uniform mat3 uNormal;
uniform mat4 uView;
uniform mat4 uProjection;
uniform int isSkybox;

out vec4 outCol;
out vec3 outNormal;
out vec3 outWorldPosition;
out vec2 outTexCoord;

void main()
{
    outCol = vCol;
    outTexCoord = vTexCoord;

    vec4 worldPos = uModel * vec4(vPos, 1.0);
    outWorldPosition = worldPos.xyz;
    outNormal = uNormal * vNorm;

    vec4 pos = uProjection * uView * worldPos;

    if (isSkybox == 1)
    {
        gl_Position = pos.xyww;
    }
    else
    {
        gl_Position = pos;
    }
}
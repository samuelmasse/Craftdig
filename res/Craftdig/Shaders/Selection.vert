#version 330 core

uniform mat4 clipFromBlock;
uniform vec2 viewportSize;

const ivec2 edges[12] = ivec2[](
    ivec2(0, 1), ivec2(2, 3), ivec2(4, 5), ivec2(6, 7),
    ivec2(0, 2), ivec2(1, 3), ivec2(4, 6), ivec2(5, 7),
    ivec2(0, 4), ivec2(1, 5), ivec2(2, 6), ivec2(3, 7)
);
const vec2 quad[6] = vec2[](vec2(0, -1), vec2(1, -1), vec2(0, 1), vec2(0, 1), vec2(1, -1), vec2(1, 1));

vec4 corner(int index)
{
    vec3 p = vec3(index & 1, (index >> 1) & 1, index >> 2);
    return clipFromBlock * vec4(mix(vec3(-0.002), vec3(1.002), p), 1.0);
}

void main()
{
    ivec2 edge = edges[gl_VertexID / 6];
    vec4 a = corner(edge.x);
    vec4 b = corner(edge.y);
    vec2 axis = (b.xy * a.w - a.xy * b.w) * viewportSize;
    vec2 normal = vec2(-axis.y, axis.x) / max(length(axis), 1e-8);
    vec2 vertex = quad[gl_VertexID % 6];
    gl_Position = mix(a, b, vertex.x);
    // One framebuffer pixel on either side of the edge, at every viewing distance.
    gl_Position.xy += vertex.y * normal * (2.0 / viewportSize) * gl_Position.w;
}

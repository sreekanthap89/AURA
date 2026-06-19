uniform vec3 uColor;
uniform vec3 uColorAlt;
uniform float uTime;

varying float vAlpha;
varying float vRandom;

void main() {
    // Circular point with soft edge
    float dist = length(gl_PointCoord - vec2(0.5));
    if (dist > 0.5) discard;
    
    // Soft glow falloff
    float strength = 1.0 - (dist * 2.0);
    strength = pow(strength, 2.0);
    
    // Color blend based on per-particle random
    vec3 color = mix(uColor, uColorAlt, vRandom);
    
    gl_FragColor = vec4(color * strength * 1.5, strength * vAlpha);
}
